using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Administracion;
using SBI.Infraestructura.Consultas;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Mantenimiento;

public sealed record DatosProducto(
    string? Codigo,
    string? Nombre,
    int? IdCategoria,
    int? IdLaboratorio,
    int? IdUnidadMedida,
    int? IdProveedor,
    string? Presentacion,
    string? Concentracion,
    string? RegistroSanitario,
    string? PrincipioActivo,
    decimal? StockMinimo,
    decimal? StockMaximo,
    bool Activo = true,
    byte[]? Version = null);

public sealed record FiltroProductos(string? Texto = null, int? IdCategoria = null, int? IdLaboratorio = null, string? Estado = "activos");

public sealed record FilaProducto(int Id, string Codigo, string Nombre, string Categoria, string? Laboratorio, string Unidad, decimal StockTotal,
    decimal StockMinimo, decimal? StockMaximo, bool Activo, OrigenDato Origen, bool ModificadoEnSbi);

public sealed record MovimientoFila(DateTime FechaHora, string NumeroLote, string Almacen, TipoMovimiento Tipo, decimal Cantidad, decimal? StockAnterior,
    decimal? StockNuevo, string? Motivo, string? Documento, OrigenDato Origen);

/// <summary>
/// Mantenimiento de productos (HU17, DD17, DD18): código único y mínimo ≤ máximo (CA2), desactivación si
/// tiene lotes o movimientos (CA3), auditoría automática (CA4) y concurrencia optimista con rowversion.
/// Si cambian datos que vienen de latgroup, el producto se marca modificado_en_sbi y la sincronización
/// ya no los sobrescribe.
/// </summary>
public sealed class ProductoServicio(SbiDbContext db)
{
    public const string MensajeConcurrencia = "Otro usuario modificó este registro mientras lo editabas. Recarga la página para ver los datos actuales.";

    public async Task<PaginaResultado<FilaProducto>> ListarAsync(FiltroProductos f, int pagina, int tamano, CancellationToken ct = default)
    {
        var consulta = db.Productos.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(f.Texto))
        {
            var t = f.Texto.Trim();
            consulta = consulta.Where(p => p.Codigo.Contains(t) || p.Nombre.Contains(t) || (p.PrincipioActivo != null && p.PrincipioActivo.Contains(t)));
        }

        if (f.IdCategoria is { } categoria)
        {
            consulta = consulta.Where(p => p.IdCategoria == categoria);
        }

        if (f.IdLaboratorio is { } laboratorio)
        {
            consulta = consulta.Where(p => p.IdLaboratorio == laboratorio);
        }

        consulta = f.Estado switch
        {
            "inactivos" => consulta.Where(p => !p.Activo),
            "todos" => consulta,
            _ => consulta.Where(p => p.Activo)
        };

        var total = await consulta.CountAsync(ct);
        pagina = Math.Clamp(pagina, 1, Math.Max(1, (int)Math.Ceiling(total / (double)tamano)));
        var filas = await consulta.OrderBy(p => p.Nombre).Skip((pagina - 1) * tamano).Take(tamano)
            .Select(p => new FilaProducto(p.Id, p.Codigo, p.Nombre, p.Categoria!.Nombre, p.Laboratorio != null ? p.Laboratorio.Nombre : null,
                p.UnidadMedida!.Codigo,
                p.Lotes.Where(l => l.Estado == EstadoLote.Activo).SelectMany(l => l.Stocks).Sum(s => (decimal?)s.Cantidad) ?? 0,
                p.StockMinimo, p.StockMaximo, p.Activo, p.Origen, p.ModificadoEnSbi))
            .ToListAsync(ct);
        return new PaginaResultado<FilaProducto>(filas, total, pagina, tamano);
    }

    public Task<Producto?> ObtenerAsync(int id, CancellationToken ct = default) =>
        db.Productos.AsNoTracking().Include(p => p.Categoria).Include(p => p.Laboratorio).Include(p => p.UnidadMedida).Include(p => p.Proveedor)
            .SingleOrDefaultAsync(p => p.Id == id, ct);

    public Task<List<Lote>> LotesAsync(int idProducto, CancellationToken ct = default) =>
        db.Lotes.AsNoTracking().Include(l => l.Stocks).ThenInclude(s => s.Almacen).Include(l => l.Proveedor)
            .Where(l => l.IdProducto == idProducto).OrderBy(l => l.Estado).ThenBy(l => l.FechaVencimiento == null).ThenBy(l => l.FechaVencimiento)
            .ToListAsync(ct);

    public Task<List<MovimientoFila>> MovimientosAsync(int? idProducto, int? idLote, int maximo = 100, CancellationToken ct = default) =>
        db.Movimientos.AsNoTracking()
            .Where(m => (idProducto == null || m.Lote!.IdProducto == idProducto) && (idLote == null || m.IdLote == idLote))
            .OrderByDescending(m => m.FechaHora).ThenByDescending(m => m.Id).Take(maximo)
            .Select(m => new MovimientoFila(m.FechaHora, m.Lote!.NumeroLote, m.Almacen!.Nombre, m.Tipo, m.Cantidad, m.StockAnterior, m.StockNuevo, m.Motivo,
                m.DocumentoReferencia, m.Origen))
            .ToListAsync(ct);

    public Task<List<Auditoria>> AuditoriaAsync(string entidad, int id, CancellationToken ct = default) =>
        db.Auditorias.AsNoTracking().Where(a => a.Entidad == entidad && a.IdRegistro == id.ToString())
            .OrderByDescending(a => a.Id).Take(50).ToListAsync(ct);

    public async Task<Resultado> CrearAsync(DatosProducto d, CancellationToken ct = default)
    {
        var validacion = await ValidarAsync(null, d, null, ct);
        if (!validacion.Exito)
        {
            return validacion;
        }

        var producto = new Producto { Origen = OrigenDato.Sbi, FechaCreacion = DateTime.Now };
        Copiar(producto, d);
        producto.StockMinimo = d.StockMinimo!.Value;
        producto.StockMaximo = d.StockMaximo;
        db.Productos.Add(producto);
        await db.SaveChangesAsync(ct);
        return Resultado.Correcto($"Se registró el producto {producto.Codigo} · {producto.Nombre}.", producto.Id);
    }

    public async Task<Resultado> EditarAsync(int id, DatosProducto d, CancellationToken ct = default)
    {
        var producto = await db.Productos.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (producto is null)
        {
            return Resultado.Error("El producto no existe.");
        }

        var validacion = await ValidarAsync(id, d, producto, ct);
        if (!validacion.Exito)
        {
            return validacion;
        }

        if (d.Version is { Length: > 0 } version)
        {
            db.Entry(producto).Property(p => p.Version).OriginalValue = version;
        }

        var antes = (producto.Codigo, producto.Nombre, producto.IdCategoria, producto.IdLaboratorio, producto.IdUnidadMedida, producto.IdProveedor,
            producto.Presentacion, producto.Concentracion, producto.RegistroSanitario, producto.PrincipioActivo, producto.Activo);
        Copiar(producto, d);
        producto.StockMinimo = d.StockMinimo!.Value;
        producto.StockMaximo = d.StockMaximo;
        var despues = (producto.Codigo, producto.Nombre, producto.IdCategoria, producto.IdLaboratorio, producto.IdUnidadMedida, producto.IdProveedor,
            producto.Presentacion, producto.Concentracion, producto.RegistroSanitario, producto.PrincipioActivo, producto.Activo);
        if (producto.Origen == OrigenDato.Latgroup && antes != despues)
        {
            producto.ModificadoEnSbi = true;
        }

        producto.FechaModificacion = DateTime.Now;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Resultado.Error(MensajeConcurrencia);
        }

        return Resultado.Correcto($"Se guardaron los cambios del producto {producto.Codigo}." +
                                  (producto.ModificadoEnSbi ? " La sincronización con latgroup ya no sobrescribirá sus datos: las diferencias se informarán." : string.Empty), id);
    }

    /// <summary>HU17 CA3: con lotes o movimientos el producto se desactiva en lugar de borrarse, y se explica el motivo.</summary>
    public async Task<Resultado> EliminarAsync(int id, CancellationToken ct = default)
    {
        var producto = await db.Productos.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (producto is null)
        {
            return Resultado.Error("El producto no existe.");
        }

        var lotes = await db.Lotes.CountAsync(l => l.IdProducto == id, ct);
        var movimientos = await db.Movimientos.CountAsync(m => m.Lote!.IdProducto == id, ct);
        if (lotes == 0 && movimientos == 0)
        {
            db.Productos.Remove(producto);
            await db.SaveChangesAsync(ct);
            return Resultado.Correcto($"Se eliminó el producto {producto.Codigo}.");
        }

        if (!producto.Activo)
        {
            return Resultado.Correcto($"El producto {producto.Codigo} ya estaba inactivo.");
        }

        producto.Activo = false;
        if (producto.Origen == OrigenDato.Latgroup)
        {
            producto.ModificadoEnSbi = true;
        }

        producto.FechaModificacion = DateTime.Now;
        await db.SaveChangesAsync(ct);
        return Resultado.Correcto($"El producto {producto.Codigo} tiene {lotes} lote(s) y {movimientos} movimiento(s): se desactivó en lugar de eliminarse " +
                                  "para conservar su historial. Puedes reactivarlo cuando lo necesites.", id);
    }

    public async Task<Resultado> ReactivarAsync(int id, CancellationToken ct = default)
    {
        var producto = await db.Productos.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (producto is null)
        {
            return Resultado.Error("El producto no existe.");
        }

        producto.Activo = true;
        producto.FechaModificacion = DateTime.Now;
        await db.SaveChangesAsync(ct);
        return Resultado.Correcto($"Se reactivó el producto {producto.Codigo}.", id);
    }

    private async Task<Resultado> ValidarAsync(int? id, DatosProducto d, Producto? actual, CancellationToken ct)
    {
        var r = new Resultado();
        var codigo = d.Codigo?.Trim();
        if (string.IsNullOrWhiteSpace(codigo))
        {
            r.Agregar("Codigo", "Escribe el código del producto.");
        }
        else if (codigo.Length > 50)
        {
            r.Agregar("Codigo", "El código no puede superar los 50 caracteres.");
        }
        else if (await db.Productos.AnyAsync(p => p.Codigo == codigo && p.Id != id, ct))
        {
            r.Agregar("Codigo", $"Ya existe un producto con el código «{codigo}».");
        }

        if (string.IsNullOrWhiteSpace(d.Nombre))
        {
            r.Agregar("Nombre", "Escribe el nombre del producto.");
        }
        else if (d.Nombre.Trim().Length > 200)
        {
            r.Agregar("Nombre", "El nombre no puede superar los 200 caracteres.");
        }

        // Un catálogo inactivo no se ofrece en registros nuevos, pero el valor actual se conserva (HU19 CA3).
        int? categoriaActual = actual?.IdCategoria, unidadActual = actual?.IdUnidadMedida, laboratorioActual = actual?.IdLaboratorio,
            proveedorActual = actual?.IdProveedor;
        if (d.IdCategoria is not { } categoria || !await db.Categorias.AnyAsync(c => c.Id == categoria && (c.Activo || c.Id == categoriaActual), ct))
        {
            r.Agregar("IdCategoria", "Selecciona una categoría activa.");
        }

        if (d.IdUnidadMedida is not { } unidad || !await db.UnidadesMedida.AnyAsync(u => u.Id == unidad && (u.Activo || u.Id == unidadActual), ct))
        {
            r.Agregar("IdUnidadMedida", "Selecciona una unidad de medida activa.");
        }

        if (d.IdLaboratorio is { } laboratorio && !await db.Laboratorios.AnyAsync(l => l.Id == laboratorio && (l.Activo || l.Id == laboratorioActual), ct))
        {
            r.Agregar("IdLaboratorio", "Selecciona un laboratorio activo.");
        }

        if (d.IdProveedor is { } proveedor && !await db.Proveedores.AnyAsync(p => p.Id == proveedor && (p.Activo || p.Id == proveedorActual), ct))
        {
            r.Agregar("IdProveedor", "Selecciona un proveedor activo.");
        }

        if (d.StockMinimo is not { } minimo)
        {
            r.Agregar("StockMinimo", "Escribe el stock mínimo (puede ser 0).");
        }
        else if (minimo < 0)
        {
            r.Agregar("StockMinimo", "El stock mínimo no puede ser negativo.");
        }
        else if (d.StockMaximo is { } maximo && maximo < minimo)
        {
            r.Agregar("StockMaximo", "El stock máximo no puede ser menor que el mínimo.");
        }

        Largo(r, "Presentacion", d.Presentacion, 100);
        Largo(r, "Concentracion", d.Concentracion, 100);
        Largo(r, "RegistroSanitario", d.RegistroSanitario, 30);
        Largo(r, "PrincipioActivo", d.PrincipioActivo, 200);
        return r;
    }

    private static void Largo(Resultado r, string campo, string? valor, int maximo)
    {
        if (valor?.Trim().Length > maximo)
        {
            r.Agregar(campo, $"No puede superar los {maximo} caracteres.");
        }
    }

    private static void Copiar(Producto p, DatosProducto d)
    {
        p.Codigo = d.Codigo!.Trim();
        p.Nombre = d.Nombre!.Trim();
        p.IdCategoria = d.IdCategoria!.Value;
        p.IdLaboratorio = d.IdLaboratorio;
        p.IdUnidadMedida = d.IdUnidadMedida!.Value;
        p.IdProveedor = d.IdProveedor;
        p.Presentacion = Vacio(d.Presentacion);
        p.Concentracion = Vacio(d.Concentracion);
        p.RegistroSanitario = Vacio(d.RegistroSanitario);
        p.PrincipioActivo = Vacio(d.PrincipioActivo);
        p.Activo = d.Activo;
    }

    private static string? Vacio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
