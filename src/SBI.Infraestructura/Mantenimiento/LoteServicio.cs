using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Administracion;
using SBI.Infraestructura.Datos;
using SBI.Infraestructura.Seguridad;

namespace SBI.Infraestructura.Mantenimiento;

public sealed record DatosLote(
    string? NumeroLote,
    DateOnly? FechaFabricacion,
    DateOnly? FechaVencimiento,
    int? IdProveedor,
    decimal? CostoUnitario,
    IReadOnlyDictionary<int, decimal?>? StockInicial = null,
    byte[]? Version = null);

public sealed record DatosAjuste(int IdAlmacen, decimal? CantidadNueva, string? Motivo, byte[]? Version = null);

/// <summary>
/// Mantenimiento de lotes y su stock (HU18, DD17, DD18). El stock de un lote de latgroup solo cambia
/// por sincronización (CA4); el de los lotes del SBI cambia con ajustes que exigen motivo y quedan
/// como movimiento (CA3). Anular conserva el lote y su historial, pero su stock deja de sumarse (CA5).
/// </summary>
public sealed class LoteServicio(SbiDbContext db, IUsuarioActual usuario)
{
    public const int MotivoMinimo = 10;

    public const string MensajeLatgroup = "Este lote proviene de latgroup: su stock se actualiza desde la fuente en cada sincronización. " +
                                          "Si encuentras diferencias con lo que hay en el almacén, regístralas mediante el conteo físico.";

    public Task<Lote?> ObtenerAsync(int id, CancellationToken ct = default) =>
        db.Lotes.AsNoTracking().Include(l => l.Producto).Include(l => l.Proveedor).Include(l => l.Stocks).ThenInclude(s => s.Almacen)
            .SingleOrDefaultAsync(l => l.Id == id, ct);

    /// <summary>Almacenes activos para el stock inicial y los ajustes.</summary>
    public Task<List<Almacen>> AlmacenesAsync(CancellationToken ct = default) =>
        db.Almacenes.AsNoTracking().Where(a => a.Activo).OrderBy(a => a.Nombre).ToListAsync(ct);

    public async Task<Resultado> CrearAsync(int idProducto, DatosLote d, CancellationToken ct = default)
    {
        var producto = await db.Productos.AsNoTracking().SingleOrDefaultAsync(p => p.Id == idProducto, ct);
        if (producto is null)
        {
            return Resultado.Error("El producto no existe.");
        }

        if (!producto.Activo)
        {
            return Resultado.Error("El producto está inactivo: reactívalo antes de registrarle lotes.");
        }

        var r = await ValidarAsync(idProducto, null, d, null, ct);
        var almacenes = await db.Almacenes.AsNoTracking().Where(a => a.Activo).Select(a => a.Id).ToListAsync(ct);
        foreach (var (idAlmacen, cantidad) in d.StockInicial ?? new Dictionary<int, decimal?>())
        {
            if (cantidad is null or 0)
            {
                continue;
            }

            if (!almacenes.Contains(idAlmacen))
            {
                r.Agregar(CampoStock(idAlmacen), "El almacén no existe o está inactivo.");
            }
            else if (cantidad < 0)
            {
                r.Agregar(CampoStock(idAlmacen), "El stock no puede ser negativo.");
            }
        }

        if (!r.Exito)
        {
            return r;
        }

        var ahora = DateTime.Now;
        var lote = new Lote { IdProducto = idProducto, Origen = OrigenDato.Sbi, FechaCreacion = ahora };
        Copiar(lote, d);
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        db.Lotes.Add(lote);
        await db.SaveChangesAsync(ct);
        foreach (var (idAlmacen, cantidad) in (d.StockInicial ?? new Dictionary<int, decimal?>()).Where(s => s.Value > 0))
        {
            db.Stocks.Add(new Stock { IdLote = lote.Id, IdAlmacen = idAlmacen, Cantidad = cantidad!.Value, FechaActualizacion = ahora, Origen = OrigenDato.Sbi });
            db.Movimientos.Add(new Movimiento
            {
                FechaHora = ahora, IdLote = lote.Id, IdAlmacen = idAlmacen, Tipo = TipoMovimiento.Ingreso, Cantidad = cantidad.Value,
                StockAnterior = 0, StockNuevo = cantidad.Value, Motivo = "Stock inicial del lote", IdUsuario = usuario.Id, Origen = OrigenDato.Sbi
            });
        }

        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return Resultado.Correcto($"Se registró el lote {lote.NumeroLote} de {producto.Codigo} · {producto.Nombre}.", lote.Id);
    }

    public async Task<Resultado> EditarAsync(int id, DatosLote d, CancellationToken ct = default)
    {
        var lote = await db.Lotes.SingleOrDefaultAsync(l => l.Id == id, ct);
        if (lote is null)
        {
            return Resultado.Error("El lote no existe.");
        }

        var r = await ValidarAsync(lote.IdProducto, id, d, lote, ct);
        if (!r.Exito)
        {
            return r;
        }

        if (d.Version is { Length: > 0 } version)
        {
            db.Entry(lote).Property(l => l.Version).OriginalValue = version;
        }

        var antes = (lote.NumeroLote, lote.FechaFabricacion, lote.FechaVencimiento, lote.IdProveedor, lote.CostoUnitario);
        Copiar(lote, d);
        if (lote.Origen == OrigenDato.Latgroup && antes != (lote.NumeroLote, lote.FechaFabricacion, lote.FechaVencimiento, lote.IdProveedor, lote.CostoUnitario))
        {
            lote.ModificadoEnSbi = true;
        }

        lote.FechaModificacion = DateTime.Now;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Resultado.Error(ProductoServicio.MensajeConcurrencia);
        }

        return Resultado.Correcto($"Se guardaron los cambios del lote {lote.NumeroLote}." +
                                  (lote.ModificadoEnSbi ? " La sincronización con latgroup ya no sobrescribirá sus datos: las diferencias se informarán." : string.Empty), id);
    }

    /// <summary>HU18 CA3 y CA4: fija la cantidad contada en un almacén y registra la diferencia como ajuste.</summary>
    public async Task<Resultado> AjustarStockAsync(int idLote, DatosAjuste d, CancellationToken ct = default)
    {
        var lote = await db.Lotes.AsNoTracking().SingleOrDefaultAsync(l => l.Id == idLote, ct);
        if (lote is null)
        {
            return Resultado.Error("El lote no existe.");
        }

        if (lote.Origen == OrigenDato.Latgroup)
        {
            return Resultado.Error(MensajeLatgroup);
        }

        if (lote.Estado == EstadoLote.Anulado)
        {
            return Resultado.Error("El lote está anulado: su stock ya no se puede ajustar.");
        }

        var r = new Resultado();
        if (!await db.Almacenes.AnyAsync(a => a.Id == d.IdAlmacen && a.Activo, ct))
        {
            r.Agregar("IdAlmacen", "Selecciona un almacén activo.");
        }

        if (d.CantidadNueva is not { } nueva)
        {
            r.Agregar("CantidadNueva", "Escribe la cantidad que debe quedar en el almacén.");
        }
        else if (nueva < 0)
        {
            r.Agregar("CantidadNueva", "El stock no puede ser negativo.");
        }

        var motivo = d.Motivo?.Trim();
        if (string.IsNullOrEmpty(motivo) || motivo.Length < MotivoMinimo)
        {
            r.Agregar("Motivo", $"Explica el motivo del ajuste (al menos {MotivoMinimo} caracteres).");
        }
        else if (motivo.Length > 300)
        {
            r.Agregar("Motivo", "El motivo no puede superar los 300 caracteres.");
        }

        if (!r.Exito)
        {
            return r;
        }

        var stock = await db.Stocks.SingleOrDefaultAsync(s => s.IdLote == idLote && s.IdAlmacen == d.IdAlmacen, ct);
        var anterior = stock?.Cantidad ?? 0;
        if (anterior == d.CantidadNueva)
        {
            return Resultado.Error("La cantidad indicada es igual al stock actual: no hay nada que ajustar.", "CantidadNueva");
        }

        var ahora = DateTime.Now;
        if (stock is null)
        {
            stock = new Stock { IdLote = idLote, IdAlmacen = d.IdAlmacen, Origen = OrigenDato.Sbi };
            db.Stocks.Add(stock);
        }
        else if (d.Version is { Length: > 0 } version)
        {
            db.Entry(stock).Property(s => s.Version).OriginalValue = version;
        }

        stock.Cantidad = d.CantidadNueva!.Value;
        stock.FechaActualizacion = ahora;
        var diferencia = stock.Cantidad - anterior;
        db.Movimientos.Add(new Movimiento
        {
            FechaHora = ahora, IdLote = idLote, IdAlmacen = d.IdAlmacen,
            Tipo = diferencia > 0 ? TipoMovimiento.AjustePositivo : TipoMovimiento.AjusteNegativo,
            Cantidad = Math.Abs(diferencia), StockAnterior = anterior, StockNuevo = stock.Cantidad, Motivo = motivo,
            IdUsuario = usuario.Id, Origen = OrigenDato.Sbi
        });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException || ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Resultado.Error(ProductoServicio.MensajeConcurrencia);
        }

        return Resultado.Correcto($"Se ajustó el stock del lote {lote.NumeroLote}: {anterior:N2} → {stock.Cantidad:N2} " +
                                  $"({(diferencia > 0 ? "+" : "−")}{Math.Abs(diferencia):N2}).", idLote);
    }

    /// <summary>HU18 CA5: el lote se conserva en el historial y su stock deja de sumarse.</summary>
    public async Task<Resultado> AnularAsync(int id, string? motivo, CancellationToken ct = default)
    {
        motivo = motivo?.Trim();
        if (string.IsNullOrEmpty(motivo) || motivo.Length < MotivoMinimo)
        {
            return Resultado.Error($"Explica el motivo de la anulación (al menos {MotivoMinimo} caracteres).", "Motivo");
        }

        if (motivo.Length > 300)
        {
            return Resultado.Error("El motivo no puede superar los 300 caracteres.", "Motivo");
        }

        var lote = await db.Lotes.SingleOrDefaultAsync(l => l.Id == id, ct);
        if (lote is null)
        {
            return Resultado.Error("El lote no existe.");
        }

        if (lote.Estado == EstadoLote.Anulado)
        {
            return Resultado.Error("El lote ya estaba anulado.");
        }

        Anular(lote, motivo);
        await db.SaveChangesAsync(ct);
        return Resultado.Correcto($"Se anuló el lote {lote.NumeroLote}: su stock ya no se suma en los reportes y se conserva en el historial.", id);
    }

    /// <summary>DD18: sin movimientos ni conteos se borra; con historial se anula y se explica el motivo.</summary>
    public async Task<Resultado> EliminarAsync(int id, CancellationToken ct = default)
    {
        var lote = await db.Lotes.Include(l => l.Stocks).SingleOrDefaultAsync(l => l.Id == id, ct);
        if (lote is null)
        {
            return Resultado.Error("El lote no existe.");
        }

        var movimientos = await db.Movimientos.CountAsync(m => m.IdLote == id, ct);
        var conteos = await db.ConteoDetalles.CountAsync(c => c.IdLote == id, ct);
        if (movimientos == 0 && conteos == 0 && lote.Stocks.All(s => s.Cantidad == 0))
        {
            db.Stocks.RemoveRange(lote.Stocks);
            db.Lotes.Remove(lote);
            await db.SaveChangesAsync(ct);
            return Resultado.Correcto($"Se eliminó el lote {lote.NumeroLote}.");
        }

        if (lote.Estado == EstadoLote.Anulado)
        {
            return Resultado.Correcto($"El lote {lote.NumeroLote} tiene historial y ya estaba anulado.", id);
        }

        Anular(lote, $"Anulado al solicitar su eliminación: tiene {movimientos} movimiento(s) y {conteos} registro(s) de conteo.");
        await db.SaveChangesAsync(ct);
        return Resultado.Correcto($"El lote {lote.NumeroLote} tiene {movimientos} movimiento(s) y {conteos} registro(s) de conteo: se anuló en lugar " +
                                  "de eliminarse para conservar su historial.", id);
    }

    public static string CampoStock(int idAlmacen) => $"StockInicial[{idAlmacen}]";

    private void Anular(Lote lote, string motivo)
    {
        lote.Estado = EstadoLote.Anulado;
        lote.MotivoAnulacion = motivo;
        if (lote.Origen == OrigenDato.Latgroup)
        {
            lote.ModificadoEnSbi = true;
        }

        lote.FechaModificacion = DateTime.Now;
    }

    private async Task<Resultado> ValidarAsync(int idProducto, int? id, DatosLote d, Lote? actual, CancellationToken ct)
    {
        var r = new Resultado();
        var numero = d.NumeroLote?.Trim();
        if (string.IsNullOrEmpty(numero))
        {
            r.Agregar("NumeroLote", "Escribe el número de lote.");
        }
        else if (numero.Length > 50)
        {
            r.Agregar("NumeroLote", "El número de lote no puede superar los 50 caracteres.");
        }
        else if (await db.Lotes.AnyAsync(l => l.IdProducto == idProducto && l.NumeroLote == numero && l.Id != id, ct))
        {
            r.Agregar("NumeroLote", $"El producto ya tiene un lote con el número «{numero}».");
        }

        if (d.FechaFabricacion is { } fabricacion && fabricacion > DateOnly.FromDateTime(DateTime.Today))
        {
            r.Agregar("FechaFabricacion", "La fecha de fabricación no puede ser posterior a hoy.");
        }

        if (d.FechaFabricacion is { } desde && d.FechaVencimiento is { } hasta && hasta < desde)
        {
            r.Agregar("FechaVencimiento", "La fecha de vencimiento no puede ser anterior a la de fabricación.");
        }

        var proveedorActual = actual?.IdProveedor;
        if (d.IdProveedor is { } proveedor && !await db.Proveedores.AnyAsync(p => p.Id == proveedor && (p.Activo || p.Id == proveedorActual), ct))
        {
            r.Agregar("IdProveedor", "Selecciona un proveedor activo.");
        }

        if (d.CostoUnitario is not { } costo)
        {
            r.Agregar("CostoUnitario", "Escribe el costo unitario (puede ser 0).");
        }
        else if (costo < 0)
        {
            r.Agregar("CostoUnitario", "El costo unitario no puede ser negativo.");
        }

        return r;
    }

    private static void Copiar(Lote l, DatosLote d)
    {
        l.NumeroLote = d.NumeroLote!.Trim();
        l.FechaFabricacion = d.FechaFabricacion;
        l.FechaVencimiento = d.FechaVencimiento;
        l.IdProveedor = d.IdProveedor;
        l.CostoUnitario = d.CostoUnitario!.Value;
    }
}
