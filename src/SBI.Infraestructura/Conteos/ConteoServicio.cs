using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Reglas;
using SBI.Infraestructura.Administracion;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Conteos;

public sealed record FilaConteo(int Id, DateOnly FechaConteo, int IdAlmacen, string Almacen, EstadoConteo Estado, string Responsable, int Lotes, int Contados,
    DateTime FechaApertura, DateTime? FechaCierre, string? Observacion);

/// <summary>Línea del conteo para registrar: sin el stock del sistema (conteo ciego, DD27).</summary>
public sealed record LineaRegistro(int IdDetalle, string CodigoProducto, string NombreProducto, string NumeroLote, DateOnly? FechaVencimiento, string Unidad,
    decimal? CantidadContada, string? Observacion);

/// <summary>Resultado de un lote en un conteo cerrado (R05).</summary>
public sealed record LineaResultado(int IdProducto, string CodigoProducto, string NombreProducto, string NumeroLote, decimal StockSistema, decimal CantidadContada,
    string? Observacion)
{
    public decimal Diferencia => CantidadContada - StockSistema;
}

public sealed record ResultadoConteo(FilaConteo Conteo, IReadOnlyList<LineaResultado> Lineas)
{
    public decimal? Exactitud => Dominio.Reglas.Exactitud.Calcular(Lineas.Select(l => new LineaConteo(l.StockSistema, l.CantidadContada)));
    public int ConDiferencia => Lineas.Count(l => l.Diferencia != 0);
    public decimal DiferenciaAbsoluta => Lineas.Sum(l => Math.Abs(l.Diferencia));
}

/// <summary>
/// Conteo físico (HU14, DD27): al abrirlo se fija el stock del sistema de cada lote con stock en el almacén;
/// quien cuenta no lo ve; se guarda por partes; al cerrarlo queda inmutable (también por disparador) y pasa
/// al esquema estrella con dw.usp_registrar_conteo. El conteo no modifica el stock.
/// </summary>
public sealed class ConteoServicio(SbiDbContext db)
{
    public static readonly DateOnly FechaMinima = new(2024, 1, 1);

    public async Task<List<FilaConteo>> ListarAsync(int? idAlmacen = null, EstadoConteo? estado = null, CancellationToken ct = default)
    {
        var consulta = db.Conteos.AsNoTracking();
        if (idAlmacen is { } almacen)
        {
            consulta = consulta.Where(c => c.IdAlmacen == almacen);
        }

        if (estado is { } e)
        {
            consulta = consulta.Where(c => c.Estado == e);
        }

        var filas = await consulta.OrderByDescending(c => c.FechaConteo).ThenByDescending(c => c.Id)
            .Select(c => new
            {
                c.Id, c.FechaConteo, c.IdAlmacen, Almacen = c.Almacen!.Nombre, c.Estado, c.IdUsuarioResponsable,
                Lotes = c.Detalles.Count, Contados = c.Detalles.Count(d => d.CantidadContada != null), c.FechaApertura, c.FechaCierre, c.Observacion
            })
            .ToListAsync(ct);
        var ids = filas.Select(f => f.IdUsuarioResponsable).Distinct().ToList();
        var nombres = await db.Users.Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.NombreCompleto, ct);
        return filas.Select(f => new FilaConteo(f.Id, f.FechaConteo, f.IdAlmacen, f.Almacen, f.Estado, nombres.GetValueOrDefault(f.IdUsuarioResponsable, "—"),
            f.Lotes, f.Contados, f.FechaApertura, f.FechaCierre, f.Observacion)).ToList();
    }

    public async Task<FilaConteo?> ObtenerAsync(int id, CancellationToken ct = default) =>
        (await ListarAsync(ct: ct)).SingleOrDefault(c => c.Id == id);

    /// <summary>Líneas para registrar, ordenadas como se recorre el almacén: por producto y lote.</summary>
    public Task<List<LineaRegistro>> LineasAsync(int id, CancellationToken ct = default) =>
        db.ConteoDetalles.AsNoTracking().Where(d => d.IdConteo == id)
            .OrderBy(d => d.Lote!.Producto!.Nombre).ThenBy(d => d.Lote!.NumeroLote)
            .Select(d => new LineaRegistro(d.Id, d.Lote!.Producto!.Codigo, d.Lote.Producto.Nombre, d.Lote.NumeroLote, d.Lote.FechaVencimiento,
                d.Lote.Producto.UnidadMedida!.Codigo, d.CantidadContada, d.Observacion))
            .ToListAsync(ct);

    public async Task<Resultado> AbrirAsync(int? idAlmacen, DateOnly? fecha, string? observacion, int idUsuario, CancellationToken ct = default)
    {
        var r = new Resultado();
        if (idAlmacen is not { } almacen || !await db.Almacenes.AnyAsync(a => a.Id == almacen && a.Activo, ct))
        {
            r.Agregar("IdAlmacen", "Selecciona un almacén activo.");
        }

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        if (fecha is not { } dia)
        {
            r.Agregar("FechaConteo", "Indica la fecha del conteo.");
        }
        else if (dia > hoy)
        {
            r.Agregar("FechaConteo", "La fecha del conteo no puede ser posterior a hoy.");
        }
        else if (dia < FechaMinima)
        {
            r.Agregar("FechaConteo", $"La fecha del conteo no puede ser anterior al {FechaMinima:dd/MM/yyyy}.");
        }

        if (observacion?.Trim().Length > 300)
        {
            r.Agregar("Observacion", "La observación no puede superar los 300 caracteres.");
        }

        if (!r.Exito)
        {
            return r;
        }

        // Stock del sistema al abrir: lotes activos con stock en el almacén (DD27).
        var stock = await db.Stocks.AsNoTracking()
            .Where(s => s.IdAlmacen == idAlmacen && s.Cantidad > 0 && s.Lote!.Estado == EstadoLote.Activo)
            .Select(s => new { s.IdLote, s.Cantidad })
            .ToListAsync(ct);
        if (stock.Count == 0)
        {
            return Resultado.Error("El almacén no tiene lotes con stock para contar.", "IdAlmacen");
        }

        var conteo = new Conteo
        {
            IdAlmacen = idAlmacen!.Value, FechaConteo = fecha!.Value, Estado = EstadoConteo.Abierto, IdUsuarioResponsable = idUsuario,
            FechaApertura = DateTime.Now, Observacion = string.IsNullOrWhiteSpace(observacion) ? null : observacion.Trim(),
            Detalles = stock.Select(s => new ConteoDetalle { IdLote = s.IdLote, StockSistema = s.Cantidad }).ToList()
        };
        db.Conteos.Add(conteo);
        await db.SaveChangesAsync(ct);
        return Resultado.Correcto($"Se abrió el conteo del {conteo.FechaConteo:dd/MM/yyyy} con {stock.Count} lote(s) por contar.", conteo.Id);
    }

    /// <summary>Guardado parcial: un valor vacío deja el lote sin contar todavía.</summary>
    public async Task<Resultado> GuardarAsync(int id, IReadOnlyDictionary<int, decimal?> cantidades, IReadOnlyDictionary<int, string?>? observaciones,
        CancellationToken ct = default)
    {
        var conteo = await db.Conteos.Include(c => c.Detalles).SingleOrDefaultAsync(c => c.Id == id, ct);
        if (conteo is null)
        {
            return Resultado.Error("El conteo no existe.");
        }

        if (conteo.Estado == EstadoConteo.Cerrado)
        {
            return Resultado.Error("El conteo está cerrado: ya no se puede modificar.");
        }

        var r = new Resultado();
        foreach (var (idDetalle, cantidad) in cantidades)
        {
            if (cantidad < 0)
            {
                r.Agregar(CampoCantidad(idDetalle), "La cantidad contada no puede ser negativa.");
            }
        }

        foreach (var (idDetalle, texto) in observaciones ?? new Dictionary<int, string?>())
        {
            if (texto?.Trim().Length > 200)
            {
                r.Agregar(CampoObservacion(idDetalle), "La observación no puede superar los 200 caracteres.");
            }
        }

        if (!r.Exito)
        {
            return r;
        }

        foreach (var detalle in conteo.Detalles)
        {
            if (cantidades.TryGetValue(detalle.Id, out var cantidad))
            {
                detalle.CantidadContada = cantidad;
            }

            if (observaciones?.TryGetValue(detalle.Id, out var texto) == true)
            {
                detalle.Observacion = string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
            }
        }

        await db.SaveChangesAsync(ct);
        var faltan = conteo.Detalles.Count(d => d.CantidadContada is null);
        return Resultado.Correcto(faltan == 0
            ? "Se guardó el conteo: todos los lotes están contados y ya puedes cerrarlo."
            : $"Se guardó el avance. Faltan {faltan} lote(s) por contar.", id);
    }

    /// <summary>Cierra el conteo: queda inmutable y se registra en dw.hecho_conteo.</summary>
    public async Task<Resultado> CerrarAsync(int id, int idUsuario, CancellationToken ct = default)
    {
        var conteo = await db.Conteos.Include(c => c.Detalles).SingleOrDefaultAsync(c => c.Id == id, ct);
        if (conteo is null)
        {
            return Resultado.Error("El conteo no existe.");
        }

        if (conteo.Estado == EstadoConteo.Cerrado)
        {
            return Resultado.Error("El conteo ya estaba cerrado.");
        }

        var faltan = conteo.Detalles.Count(d => d.CantidadContada is null);
        if (faltan > 0)
        {
            return Resultado.Error($"Faltan {faltan} lote(s) por contar. Si un lote no está en el almacén, registra 0 y guarda antes de cerrar.");
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        conteo.Estado = EstadoConteo.Cerrado;
        conteo.FechaCierre = DateTime.Now;
        conteo.IdUsuarioCierre = idUsuario;
        await db.SaveChangesAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"EXEC dw.usp_registrar_conteo @id_conteo = {id}", ct);
        await transaccion.CommitAsync(ct);

        var exactitud = Exactitud.Calcular(conteo.Detalles.Select(d => new LineaConteo(d.StockSistema, d.CantidadContada!.Value)));
        return Resultado.Correcto($"Se cerró el conteo. Exactitud: {(exactitud is { } e ? $"{e:N2} %" : "sin datos suficientes")}. Ya no se puede modificar.", id);
    }

    /// <summary>Solo un conteo abierto se puede descartar; uno cerrado se conserva siempre (REQUISITOS §7.7).</summary>
    public async Task<Resultado> DescartarAsync(int id, CancellationToken ct = default)
    {
        var conteo = await db.Conteos.Include(c => c.Detalles).SingleOrDefaultAsync(c => c.Id == id, ct);
        if (conteo is null)
        {
            return Resultado.Error("El conteo no existe.");
        }

        if (conteo.Estado == EstadoConteo.Cerrado)
        {
            return Resultado.Error("Un conteo cerrado no se puede eliminar.");
        }

        db.ConteoDetalles.RemoveRange(conteo.Detalles);
        db.Conteos.Remove(conteo);
        await db.SaveChangesAsync(ct);
        return Resultado.Correcto($"Se descartó el conteo abierto del {conteo.FechaConteo:dd/MM/yyyy}.");
    }

    // ------------------------------------------------------------------ R05

    public async Task<ResultadoConteo?> ResultadoAsync(int id, CancellationToken ct = default)
    {
        var conteo = await ObtenerAsync(id, ct);
        if (conteo is not { Estado: EstadoConteo.Cerrado })
        {
            return null;
        }

        var lineas = await db.ConteoDetalles.AsNoTracking().Where(d => d.IdConteo == id && d.CantidadContada != null)
            .Select(d => new LineaResultado(d.Lote!.IdProducto, d.Lote.Producto!.Codigo, d.Lote.Producto.Nombre, d.Lote.NumeroLote, d.StockSistema,
                d.CantidadContada!.Value, d.Observacion))
            .ToListAsync(ct);
        // Diferencias ordenadas por magnitud, de la mayor a la menor (R05).
        return new ResultadoConteo(conteo, lineas.OrderByDescending(l => Math.Abs(l.Diferencia)).ThenBy(l => l.NombreProducto).ToList());
    }

    public static string CampoCantidad(int idDetalle) => $"cantidad[{idDetalle}]";

    public static string CampoObservacion(int idDetalle) => $"observacion[{idDetalle}]";
}
