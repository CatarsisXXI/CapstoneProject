using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Comun;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Reglas;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Consultas;

/// <summary>Producto sin stock o bajo mínimo (R02). El costo de referencia es el del último lote registrado.</summary>
public sealed record FilaBajoMinimo(
    int IdProducto,
    string Codigo,
    string Nombre,
    string Categoria,
    string? Proveedor,
    string Unidad,
    decimal Disponible,
    decimal Minimo,
    EstadoStock Estado,
    decimal? CostoReferencia)
{
    public decimal Faltante => ReglasStock.FaltanteParaMinimo(Disponible, Minimo);

    /// <summary>Cobertura del mínimo: 0,25 = el stock disponible cubre la cuarta parte del mínimo.</summary>
    public decimal Cobertura => Criticidad.Cobertura(Disponible, Minimo);

    public decimal ValorReposicion => Faltante * (CostoReferencia ?? 0);
}

public sealed record ResumenBajoMinimo(int SinStock, int BajoMinimo, decimal UnidadesFaltantes, decimal ValorReposicion);

/// <summary>Lote con stock vencido o por vencer dentro del horizonte (R03), con los almacenes donde está.</summary>
public sealed record FilaVencimiento(
    int IdLote,
    int IdProducto,
    string Codigo,
    string Nombre,
    string Categoria,
    string NumeroLote,
    DateOnly FechaVencimiento,
    int DiasRestantes,
    EstadoVencimiento Estado,
    decimal Cantidad,
    decimal Valor,
    IReadOnlyList<string> Almacenes);

public sealed record ReporteVencimientos(IReadOnlyList<FilaVencimiento> Filas, int LotesSinFecha);

public sealed record CantidadAlmacen(string Almacen, decimal Cantidad);

/// <summary>Disponibilidad de un producto (R04): sin lotes vencidos ni anulados ni almacenes que no cuentan (DD26, DD31).</summary>
public sealed record FilaDisponibilidad(
    int IdProducto,
    string Codigo,
    string Nombre,
    string? Presentacion,
    string Unidad,
    decimal Disponible,
    decimal StockTotal,
    IReadOnlyList<CantidadAlmacen> PorAlmacen,
    string? LoteProximo,
    DateOnly? VenceProximo);

public sealed record ReporteDisponibilidad(IReadOnlyList<FilaDisponibilidad> Filas, int Coincidencias);

/// <summary>Consultas de los reportes operativos del Sprint 2: R02 (HU02), R03 (HU03) y R04 (HU07).</summary>
public sealed class ReportesOperativosServicio(SbiDbContext db, StockConsultaServicio stock)
{
    public const int MaximoDisponibilidad = 100;

    private static readonly string SinStock = CodigoBd.Codigo(EstadoStock.SinStock);
    private static readonly string BajoMinimo = CodigoBd.Codigo(EstadoStock.BajoMinimo);

    // ------------------------------------------------------------------ R02 y alertas del panel

    /// <summary>Productos sin stock o bajo mínimo, del más crítico al menos crítico (REQUISITOS §7.3).</summary>
    public async Task<IReadOnlyList<FilaBajoMinimo>> BajoMinimoAsync(FiltroStock f, CancellationToken ct = default)
    {
        var estado = f.Estado == SinStock || f.Estado == BajoMinimo ? f.Estado : null;
        var filas = await stock.Consulta(f with { Estado = null })
            .Where(p => estado == null ? p.Estado == SinStock || p.Estado == BajoMinimo : p.Estado == estado)
            .Select(p => new { p.IdProducto, p.Codigo, p.Nombre, p.Categoria, p.Proveedor, p.UnidadMedida, p.StockDisponible, p.StockMinimo, p.Estado })
            .ToListAsync(ct);
        var costos = await AnalisisInventarioServicio.CostosReferenciaAsync(db, filas.Select(p => p.IdProducto).ToList(), ct);
        var lista = filas.Select(p => new FilaBajoMinimo(p.IdProducto, p.Codigo, p.Nombre, p.Categoria, p.Proveedor, p.UnidadMedida, p.StockDisponible,
            p.StockMinimo, CodigoBd.Desde<EstadoStock>(p.Estado), costos.TryGetValue(p.IdProducto, out var c) ? c : null));
        return Criticidad.Ordenar(lista, x => x.Estado, x => x.Disponible, x => x.Minimo, x => x.Nombre);
    }

    public static ResumenBajoMinimo Resumir(IReadOnlyList<FilaBajoMinimo> filas) => new(
        filas.Count(f => f.Estado == EstadoStock.SinStock),
        filas.Count(f => f.Estado == EstadoStock.BajoMinimo),
        filas.Sum(f => f.Faltante),
        filas.Sum(f => f.ValorReposicion));

    // ------------------------------------------------------------------ R03

    /// <summary>
    /// Lotes con stock vencidos o por vencer en los próximos <paramref name="horizonte"/> días (REQUISITOS §7.4).
    /// El horizonte del filtro no cambia el parámetro global DiasAlertaVencimiento (HU03 CA3).
    /// </summary>
    public async Task<ReporteVencimientos> VencimientosAsync(FiltroStock f, int horizonte, EstadoVencimiento? estado, CancellationToken ct = default)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var limite = hoy.AddDays(horizonte);
        var lotes = db.StockLotes.Where(l => l.Cantidad > 0 && l.ProductoActivo);
        if (f.IdCategoria is { } categoria)
        {
            lotes = lotes.Where(l => l.IdCategoria == categoria);
        }

        if (f.IdAlmacen is { } almacen)
        {
            lotes = lotes.Where(l => l.IdAlmacen == almacen);
        }

        if (f.IdProveedor is { } proveedor)
        {
            lotes = lotes.Where(l => l.IdProveedor == proveedor);
        }

        if (!string.IsNullOrWhiteSpace(f.Texto))
        {
            var texto = f.Texto.Trim();
            lotes = lotes.Where(l => l.CodigoProducto.Contains(texto) || l.NombreProducto.Contains(texto) || l.NumeroLote.Contains(texto));
        }

        var sinFecha = await lotes.Where(l => l.FechaVencimiento == null).Select(l => l.IdLote).Distinct().CountAsync(ct);
        var filas = await lotes.Where(l => l.FechaVencimiento != null && l.FechaVencimiento <= limite)
            .Select(l => new { l.IdLote, l.IdProducto, l.CodigoProducto, l.NombreProducto, l.Categoria, l.NumeroLote, l.FechaVencimiento, l.Almacen, l.Cantidad, l.Valor })
            .ToListAsync(ct);
        var porLote = filas.GroupBy(l => l.IdLote).Select(g =>
            {
                var l = g.First();
                var vence = l.FechaVencimiento!.Value;
                return new FilaVencimiento(l.IdLote, l.IdProducto, l.CodigoProducto, l.NombreProducto, l.Categoria, l.NumeroLote, vence,
                    ReglasVencimiento.DiasRestantes(vence, hoy), ReglasVencimiento.Estado(vence, hoy, horizonte), g.Sum(x => x.Cantidad), g.Sum(x => x.Valor),
                    g.OrderByDescending(x => x.Cantidad).Select(x => x.Almacen).ToList());
            })
            .Where(l => estado is null || l.Estado == estado)
            .OrderBy(l => l.FechaVencimiento).ThenBy(l => l.Nombre).ThenBy(l => l.NumeroLote)
            .ToList();
        return new ReporteVencimientos(porLote, sinFecha);
    }

    // ------------------------------------------------------------------ R04

    /// <summary>Búsqueda parcial por código, nombre o principio activo, sin distinguir mayúsculas ni tildes (HU07).</summary>
    public async Task<ReporteDisponibilidad> DisponibilidadAsync(string? texto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return new ReporteDisponibilidad([], 0);
        }

        var consulta = stock.Consulta(new FiltroStock(Texto: texto));
        var coincidencias = await consulta.CountAsync(ct);
        var productos = await consulta.OrderBy(p => p.Nombre).Take(MaximoDisponibilidad).ToListAsync(ct);
        var ids = productos.Select(p => p.IdProducto).ToList();
        var lotes = await db.StockLotes.Where(l => ids.Contains(l.IdProducto) && l.CantidadDisponible > 0)
            .Select(l => new { l.IdProducto, l.Almacen, l.NumeroLote, l.FechaVencimiento, l.CantidadDisponible })
            .ToListAsync(ct);
        var filas = productos.Select(p =>
        {
            var propios = lotes.Where(l => l.IdProducto == p.IdProducto).ToList();
            var proximo = propios.Where(l => l.FechaVencimiento is not null).MinBy(l => l.FechaVencimiento);
            return new FilaDisponibilidad(p.IdProducto, p.Codigo, p.Nombre, p.Presentacion, p.UnidadMedida, p.StockDisponible, p.StockTotal,
                propios.GroupBy(l => l.Almacen).Select(g => new CantidadAlmacen(g.Key, g.Sum(l => l.CantidadDisponible)))
                    .OrderByDescending(a => a.Cantidad).ThenBy(a => a.Almacen).ToList(),
                proximo?.NumeroLote, proximo?.FechaVencimiento);
        }).ToList();
        return new ReporteDisponibilidad(filas, coincidencias);
    }
}
