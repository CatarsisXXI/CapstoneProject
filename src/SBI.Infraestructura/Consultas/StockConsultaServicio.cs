using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Comun;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Reglas;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Consultas;

/// <summary>Filtros de las pantallas de stock (HU11): viajan en la cadena de consulta.</summary>
public sealed record FiltroStock(
    int? IdCategoria = null,
    int? IdProveedor = null,
    int? IdLaboratorio = null,
    int? IdAlmacen = null,
    string? Estado = null,
    string? Texto = null)
{
    public bool HayFiltros => IdCategoria is not null || IdProveedor is not null || IdLaboratorio is not null
                              || IdAlmacen is not null || !string.IsNullOrWhiteSpace(Estado) || !string.IsNullOrWhiteSpace(Texto);
}

/// <summary>Totales para la franja de indicadores.</summary>
public sealed record ResumenStock(
    int Productos,
    decimal UnidadesTotales,
    decimal UnidadesDisponibles,
    decimal Valor,
    int SinStock,
    int BajoMinimo,
    int Normal,
    int Sobreinventario);

public sealed record ValorCategoria(string Categoria, decimal Unidades, decimal Valor);

public sealed record LotesPorMes(int Anio, int Mes, int Lotes);

public sealed record SituacionVencimiento(int LotesVencidos, decimal UnidadesVencidas, decimal ValorVencido, int LotesPorVencer);

public sealed record PaginaResultado<T>(IReadOnlyList<T> Filas, int Total, int Pagina, int TamanoPagina)
{
    public int Paginas => TamanoPagina <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(Total / (double)TamanoPagina));
}

/// <summary>Un corte del esquema estrella disponible para consultar el stock a una fecha (HU11, DD22).</summary>
public sealed record CorteDisponible(int IdCorte, DateTime FechaHora);

/// <summary>Consultas de stock sobre inv.vw_stock_producto, inv.fn_stock_producto e inv.vw_stock_lote.</summary>
public sealed class StockConsultaServicio(SbiDbContext db)
{
    /// <summary>Columnas por las que se puede ordenar (lista blanca).</summary>
    public static readonly IReadOnlyList<string> Ordenes = ["criticidad", "nombre", "codigo", "categoria", "stock", "disponible", "valor", "vence"];

    public IQueryable<StockProductoFila> Consulta(FiltroStock f)
    {
        var consulta = f.IdAlmacen is { } almacen ? db.StockProductosDeAlmacen(almacen) : db.StockProductos;
        if (f.IdCategoria is { } categoria)
        {
            consulta = consulta.Where(p => p.IdCategoria == categoria);
        }

        if (f.IdProveedor is { } proveedor)
        {
            consulta = consulta.Where(p => p.IdProveedor == proveedor);
        }

        if (f.IdLaboratorio is { } laboratorio)
        {
            consulta = consulta.Where(p => p.IdLaboratorio == laboratorio);
        }

        if (!string.IsNullOrWhiteSpace(f.Estado))
        {
            consulta = consulta.Where(p => p.Estado == f.Estado);
        }

        if (!string.IsNullOrWhiteSpace(f.Texto))
        {
            // La collation Modern_Spanish_CI_AI no distingue mayúsculas ni tildes.
            var texto = f.Texto.Trim();
            consulta = consulta.Where(p => p.Codigo.Contains(texto) || p.Nombre.Contains(texto)
                                           || (p.PrincipioActivo != null && p.PrincipioActivo.Contains(texto)));
        }

        return consulta;
    }

    public async Task<ResumenStock> ResumenAsync(FiltroStock f, CancellationToken ct = default)
    {
        var grupos = await Consulta(f)
            .GroupBy(_ => 1)
            .Select(g => new ResumenStock(
                g.Count(),
                g.Sum(p => p.StockTotal),
                g.Sum(p => p.StockDisponible),
                g.Sum(p => p.ValorTotal),
                g.Count(p => p.Estado == "Sin stock"),
                g.Count(p => p.Estado == "Bajo mínimo"),
                g.Count(p => p.Estado == "Normal"),
                g.Count(p => p.Estado == "Sobreinventario")))
            .ToListAsync(ct);
        return grupos.SingleOrDefault() ?? new ResumenStock(0, 0, 0, 0, 0, 0, 0, 0);
    }

    public async Task<PaginaResultado<StockProductoFila>> PaginaAsync(FiltroStock f, string? orden, bool descendente, int pagina, int tamano,
        CancellationToken ct = default)
    {
        var consulta = Ordenar(Consulta(f), orden, descendente);
        var total = await consulta.CountAsync(ct);
        pagina = Math.Clamp(pagina, 1, Math.Max(1, (int)Math.Ceiling(total / (double)tamano)));
        var filas = await consulta.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(ct);
        return new PaginaResultado<StockProductoFila>(filas, total, pagina, tamano);
    }

    /// <summary>Todas las filas filtradas y ordenadas, sin paginar (exportación a Excel, HU12).</summary>
    public Task<List<StockProductoFila>> TodosAsync(FiltroStock f, string? orden, bool descendente, CancellationToken ct = default) =>
        Ordenar(Consulta(f), orden, descendente).ToListAsync(ct);

    public static IQueryable<StockProductoFila> Ordenar(IQueryable<StockProductoFila> consulta, string? orden, bool desc) =>
        (orden?.ToLowerInvariant()) switch
        {
            "nombre" => desc ? consulta.OrderByDescending(p => p.Nombre) : consulta.OrderBy(p => p.Nombre),
            "codigo" => desc ? consulta.OrderByDescending(p => p.Codigo) : consulta.OrderBy(p => p.Codigo),
            "categoria" => desc ? consulta.OrderByDescending(p => p.Categoria).ThenBy(p => p.Nombre) : consulta.OrderBy(p => p.Categoria).ThenBy(p => p.Nombre),
            "stock" => desc ? consulta.OrderByDescending(p => p.StockTotal).ThenBy(p => p.Nombre) : consulta.OrderBy(p => p.StockTotal).ThenBy(p => p.Nombre),
            "disponible" => desc ? consulta.OrderByDescending(p => p.StockDisponible).ThenBy(p => p.Nombre) : consulta.OrderBy(p => p.StockDisponible).ThenBy(p => p.Nombre),
            "valor" => desc ? consulta.OrderByDescending(p => p.ValorTotal).ThenBy(p => p.Nombre) : consulta.OrderBy(p => p.ValorTotal).ThenBy(p => p.Nombre),
            "vence" => desc ? consulta.OrderByDescending(p => p.VencePrimero).ThenBy(p => p.Nombre)
                            : consulta.OrderBy(p => p.VencePrimero == null).ThenBy(p => p.VencePrimero).ThenBy(p => p.Nombre),
            // Criticidad (REQUISITOS §7.3): sin stock, bajo mínimo por cobertura, luego el resto por nombre.
            _ => consulta.OrderBy(p => p.Estado == "Sin stock" ? 0 : p.Estado == "Bajo mínimo" ? 1 : 2)
                .ThenBy(p => p.Estado == "Bajo mínimo" && p.StockMinimo > 0 ? p.StockDisponible / p.StockMinimo : 0)
                .ThenBy(p => p.Nombre)
        };

    public Task<StockProductoFila?> ProductoAsync(int idProducto, CancellationToken ct = default) =>
        db.StockProductos.SingleOrDefaultAsync(p => p.IdProducto == idProducto, ct);

    public Task<List<StockLoteFila>> LotesDeProductoAsync(int idProducto, CancellationToken ct = default) =>
        db.StockLotes.Where(l => l.IdProducto == idProducto)
            .OrderBy(l => l.FechaVencimiento == null).ThenBy(l => l.FechaVencimiento).ThenBy(l => l.Almacen)
            .ToListAsync(ct);

    public async Task<List<ValorCategoria>> PorCategoriaAsync(FiltroStock f, CancellationToken ct = default)
    {
        var filas = await Consulta(f).GroupBy(p => p.Categoria)
            .Select(g => new { Categoria = g.Key, Unidades = g.Sum(p => p.StockDisponible), Valor = g.Sum(p => p.ValorTotal) })
            .OrderByDescending(c => c.Valor).ThenByDescending(c => c.Unidades)
            .ToListAsync(ct);
        return filas.Select(c => new ValorCategoria(c.Categoria, c.Unidades, c.Valor)).ToList();
    }

    private IQueryable<StockLoteFila> LotesFiltrados(FiltroStock f)
    {
        var productos = Consulta(f with { Estado = f.Estado }).Select(p => p.IdProducto);
        var lotes = db.StockLotes.Where(l => l.Cantidad > 0 && productos.Contains(l.IdProducto));
        return f.IdAlmacen is { } almacen ? lotes.Where(l => l.IdAlmacen == almacen) : lotes;
    }

    /// <summary>Lotes por vencer en los próximos 12 meses, por mes de vencimiento.</summary>
    public async Task<List<LotesPorMes>> VencimientosPorMesAsync(FiltroStock f, CancellationToken ct = default)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var limite = hoy.AddMonths(12);
        var filas = await LotesFiltrados(f)
            .Where(l => l.FechaVencimiento != null && l.FechaVencimiento >= hoy && l.FechaVencimiento < limite)
            .GroupBy(l => new { l.FechaVencimiento!.Value.Year, l.FechaVencimiento.Value.Month })
            .Select(g => new LotesPorMes(g.Key.Year, g.Key.Month, g.Select(l => l.IdLote).Distinct().Count()))
            .ToListAsync(ct);
        return Enumerable.Range(0, 12)
            .Select(i => new DateOnly(hoy.Year, hoy.Month, 1).AddMonths(i))
            .Select(m => filas.FirstOrDefault(x => x.Anio == m.Year && x.Mes == m.Month) ?? new LotesPorMes(m.Year, m.Month, 0))
            .ToList();
    }

    public async Task<SituacionVencimiento> VencimientosAsync(FiltroStock f, int horizonte, CancellationToken ct = default)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var limite = hoy.AddDays(horizonte);
        var lotes = LotesFiltrados(f);
        var vencidos = await lotes.Where(l => l.FechaVencimiento < hoy)
            .GroupBy(_ => 1)
            .Select(g => new { Lotes = g.Select(l => l.IdLote).Distinct().Count(), Unidades = g.Sum(l => l.Cantidad), Valor = g.Sum(l => l.Valor) })
            .ToListAsync(ct);
        var porVencer = await lotes.Where(l => l.FechaVencimiento >= hoy && l.FechaVencimiento <= limite)
            .Select(l => l.IdLote).Distinct().CountAsync(ct);
        var v = vencidos.SingleOrDefault();
        return new SituacionVencimiento(v?.Lotes ?? 0, v?.Unidades ?? 0, v?.Valor ?? 0, porVencer);
    }

    /// <summary>
    /// Exactitud del último conteo cerrado (REQUISITOS §7.7), el de fecha de conteo más reciente: un conteo de un
    /// periodo anterior registrado después no lo reemplaza (HU14 CA3). Null si no hay datos suficientes.
    /// </summary>
    public async Task<decimal?> ExactitudUltimoConteoAsync(CancellationToken ct = default)
    {
        var ultimo = await db.Conteos.Where(c => c.Estado == EstadoConteo.Cerrado)
            .OrderByDescending(c => c.FechaConteo).ThenByDescending(c => c.FechaCierre).ThenByDescending(c => c.Id).Select(c => (int?)c.Id).FirstOrDefaultAsync(ct);
        if (ultimo is null)
        {
            return null;
        }

        var lineas = await db.ConteoDetalles.Where(d => d.IdConteo == ultimo && d.CantidadContada != null)
            .Select(d => new LineaConteo(d.StockSistema, d.CantidadContada!.Value)).ToListAsync(ct);
        return Exactitud.Calcular(lineas);
    }

    // ------------------------------------------------------------------ cortes de dw

    /// <summary>Último corte de cada fecha, del más reciente al más antiguo.</summary>
    public async Task<List<CorteDisponible>> CortesDisponiblesAsync(CancellationToken ct = default)
    {
        var cortes = await db.Cortes.AsNoTracking().OrderByDescending(c => c.IdCorte).Select(c => new CorteDisponible(c.IdCorte, c.FechaHora)).ToListAsync(ct);
        return cortes.GroupBy(c => c.FechaHora.Date).Select(g => g.First()).ToList();
    }

    /// <summary>Stock por producto en un corte histórico, con los mismos filtros y reglas que el vigente.</summary>
    public async Task<List<StockProductoFila>> StockEnCorteAsync(int idCorte, FiltroStock f, CancellationToken ct = default)
    {
        var hechos = db.HechosInventario.AsNoTracking().Where(h => h.IdCorte == idCorte);
        if (f.IdAlmacen is { } almacen)
        {
            hechos = hechos.Where(h => h.IdAlmacen == almacen);
        }

        if (f.IdProveedor is { } proveedor)
        {
            hechos = hechos.Where(h => h.IdProveedor == proveedor);
        }

        var categoria = f.IdCategoria is { } c ? await db.Categorias.Where(x => x.Id == c).Select(x => x.Nombre).SingleOrDefaultAsync(ct) : null;
        var laboratorio = f.IdLaboratorio is { } l ? await db.Laboratorios.Where(x => x.Id == l).Select(x => x.Nombre).SingleOrDefaultAsync(ct) : null;

        var productos = db.DimProductos.AsNoTracking().Where(p => p.Activo);
        if (categoria is not null)
        {
            productos = productos.Where(p => p.Categoria == categoria);
        }

        if (laboratorio is not null)
        {
            productos = productos.Where(p => p.Laboratorio == laboratorio);
        }

        if (!string.IsNullOrWhiteSpace(f.Texto))
        {
            var texto = f.Texto.Trim();
            productos = productos.Where(p => p.Codigo.Contains(texto) || p.Nombre.Contains(texto));
        }

        var agregados = await hechos.GroupBy(h => h.IdProducto)
            .Select(g => new
            {
                IdProducto = g.Key,
                Total = g.Sum(h => h.Cantidad),
                Disponible = g.Sum(h => h.CantidadDisponible),
                Valor = g.Sum(h => h.Valor),
                Minimo = g.Max(h => h.StockMinimo),
                Maximo = g.Max(h => h.StockMaximo),
                Vence = g.Where(h => h.Cantidad > 0).Min(h => h.FechaVencimiento),
                Lotes = g.Count(h => h.Cantidad > 0)
            }).ToDictionaryAsync(a => a.IdProducto, ct);

        var dimensiones = await productos.ToListAsync(ct);
        var filas = dimensiones
            .Where(p => f.IdAlmacen is null && f.IdProveedor is null || agregados.ContainsKey(p.IdProducto))
            .Select(p =>
            {
                agregados.TryGetValue(p.IdProducto, out var a);
                var disponible = a?.Disponible ?? 0;
                var minimo = a?.Minimo ?? 0;
                return new StockProductoFila
                {
                    IdProducto = p.IdProducto,
                    Codigo = p.Codigo,
                    Nombre = p.Nombre,
                    Categoria = p.Categoria,
                    Laboratorio = p.Laboratorio,
                    UnidadMedida = p.UnidadMedida ?? string.Empty,
                    Presentacion = p.Presentacion,
                    StockMinimo = minimo,
                    StockMaximo = a?.Maximo,
                    StockTotal = a?.Total ?? 0,
                    StockDisponible = disponible,
                    ValorTotal = a?.Valor ?? 0,
                    VencePrimero = a?.Vence,
                    Lotes = a?.Lotes ?? 0,
                    Estado = CodigoBd.Codigo(ReglasStock.Estado(disponible, minimo, a?.Maximo))
                };
            })
            .Where(p => string.IsNullOrWhiteSpace(f.Estado) || p.Estado == f.Estado)
            .ToList();
        return filas;
    }
}
