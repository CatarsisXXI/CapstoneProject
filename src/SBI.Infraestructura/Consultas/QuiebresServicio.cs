using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Reglas;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Consultas;

/// <summary>Producto que se quedó sin stock disponible al menos una vez en el periodo.</summary>
public sealed record QuiebreProducto(int IdProducto, string Codigo, string Nombre, string Categoria, int Quiebres, int DiasSinStock, DateOnly UltimoQuiebre);

/// <summary>Quiebres y productos afectados de un mes del periodo.</summary>
public sealed record QuiebresMes(int Anio, int Mes, int Quiebres, int ProductosAfectados);

/// <summary>Quiebres de stock del periodo (HU08) y disponibilidad de los productos que tuvieron stock.</summary>
public sealed record ReporteQuiebres(
    int Quiebres,
    int ProductosAfectados,
    int ProductosEvaluados,
    int DiasSinStock,
    decimal? Disponibilidad,
    IReadOnlyList<QuiebresMes> PorMes,
    IReadOnlyList<QuiebreProducto> Productos,
    DateOnly? PrimerMovimiento);

/// <summary>
/// Reconstruye el stock disponible diario de cada producto a partir del stock vigente y de los movimientos, hacia atrás
/// (DD50): el stock al cierre de un día es el vigente menos el efecto de los movimientos posteriores. Solo cuentan los
/// lotes activos y no vencidos en los almacenes que cuentan como disponibles, igual que el stock disponible (DD26, DD31).
/// </summary>
public sealed class QuiebresServicio(SbiDbContext db, StockConsultaServicio stock)
{
    public async Task<ReporteQuiebres> AnalizarAsync(FiltroStock f, PeriodoAnalisis periodo, CancellationToken ct = default)
    {
        var productos = await stock.Consulta(f with { Estado = null })
            .Select(p => new { p.IdProducto, p.Codigo, p.Nombre, p.Categoria })
            .ToListAsync(ct);
        var idsProductos = productos.Select(p => p.IdProducto).ToList();
        var almacenes = db.Almacenes.AsNoTracking().Where(a => a.CuentaDisponible);
        if (f.IdAlmacen is { } idAlmacen)
        {
            almacenes = almacenes.Where(a => a.Id == idAlmacen);
        }

        var idsAlmacenes = await almacenes.Select(a => a.Id).ToListAsync(ct);
        var lotes = await db.Lotes.AsNoTracking()
            .Where(l => idsProductos.Contains(l.IdProducto) && l.Estado == EstadoLote.Activo)
            .Select(l => new { l.Id, l.IdProducto, l.FechaVencimiento })
            .ToDictionaryAsync(l => l.Id, ct);
        var idsLotes = lotes.Keys.ToList();

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var inicio = periodo.Desde.AddDays(-1);
        var vigente = await db.Stocks.AsNoTracking()
            .Where(s => idsLotes.Contains(s.IdLote) && idsAlmacenes.Contains(s.IdAlmacen))
            .Select(s => new { s.IdLote, s.IdAlmacen, s.Cantidad })
            .ToListAsync(ct);
        var desde = periodo.Desde.ToDateTime(TimeOnly.MinValue);
        var movimientos = await db.Movimientos.AsNoTracking()
            .Where(m => idsLotes.Contains(m.IdLote) && idsAlmacenes.Contains(m.IdAlmacen) && m.FechaHora >= desde
                        && m.Tipo != TipoMovimiento.Sincronizacion)
            .Select(m => new { m.IdLote, m.IdAlmacen, m.FechaHora, m.Tipo, m.Cantidad })
            .ToListAsync(ct);
        var primerMovimiento = await db.Movimientos.AsNoTracking().Where(m => m.Tipo != TipoMovimiento.Sincronizacion)
            .OrderBy(m => m.FechaHora).Select(m => (DateTime?)m.FechaHora).FirstOrDefaultAsync(ct);

        // Efecto neto de los movimientos por lote, almacén y día.
        var efectos = movimientos
            .GroupBy(m => (m.IdLote, m.IdAlmacen))
            .ToDictionary(g => g.Key, g => g.GroupBy(m => DateOnly.FromDateTime(m.FechaHora))
                .ToDictionary(d => d.Key, d => d.Sum(m => ReglasQuiebres.Efecto(m.Tipo, m.Cantidad))));
        var combinaciones = vigente.Select(v => (v.IdLote, v.IdAlmacen)).Union(efectos.Keys).ToList();
        var actual = vigente.GroupBy(v => (v.IdLote, v.IdAlmacen)).ToDictionary(g => g.Key, g => g.Sum(v => v.Cantidad));

        // Stock disponible por producto en cada día, desde el día anterior al periodo hasta el último día.
        var diasSerie = periodo.Hasta.DayNumber - inicio.DayNumber + 1;
        var series = idsProductos.ToDictionary(id => id, _ => new decimal[diasSerie]);
        foreach (var clave in combinaciones)
        {
            var lote = lotes[clave.IdLote];
            var saldo = actual.GetValueOrDefault(clave);
            var porDia = efectos.GetValueOrDefault(clave);
            var serie = series[lote.IdProducto];
            // Se recorre desde hoy hacia atrás: el saldo al cierre de d es el de d + 1 menos lo que movió d + 1.
            for (var dia = hoy; dia >= inicio; dia = dia.AddDays(-1))
            {
                if (dia <= periodo.Hasta && (lote.FechaVencimiento is not { } vence || vence >= dia))
                {
                    serie[dia.DayNumber - inicio.DayNumber] += Math.Max(0, saldo);
                }

                if (porDia is not null && porDia.TryGetValue(dia, out var efecto))
                {
                    saldo -= efecto;
                }
            }
        }

        var analisis = productos.Select(p => (Producto: p, Resultado: ReglasQuiebres.Analizar(series[p.IdProducto]))).ToList();
        var evaluados = analisis.Where(a => a.Resultado.TuvoStock).ToList();
        var conQuiebre = evaluados.Where(a => a.Resultado.Quiebres > 0).ToList();
        var porMes = conQuiebre
            .SelectMany(a => a.Resultado.DiasDeQuiebre.Select(i => (a.Producto.IdProducto, Fecha: inicio.AddDays(i))))
            .GroupBy(q => (q.Fecha.Year, q.Fecha.Month))
            .Select(g => new QuiebresMes(g.Key.Year, g.Key.Month, g.Count(), g.Select(q => q.IdProducto).Distinct().Count()))
            .ToDictionary(m => (m.Anio, m.Mes));
        var meses = new List<QuiebresMes>();
        for (var mes = new DateOnly(periodo.Desde.Year, periodo.Desde.Month, 1); mes <= periodo.Hasta; mes = mes.AddMonths(1))
        {
            meses.Add(porMes.GetValueOrDefault((mes.Year, mes.Month)) ?? new QuiebresMes(mes.Year, mes.Month, 0, 0));
        }

        var diasSinStock = evaluados.Sum(a => a.Resultado.DiasSinStock);
        return new ReporteQuiebres(
            conQuiebre.Sum(a => a.Resultado.Quiebres),
            conQuiebre.Count,
            evaluados.Count,
            diasSinStock,
            ReglasQuiebres.Disponibilidad(diasSinStock, evaluados.Count, periodo.Dias),
            meses,
            conQuiebre
                .Select(a => new QuiebreProducto(a.Producto.IdProducto, a.Producto.Codigo, a.Producto.Nombre, a.Producto.Categoria, a.Resultado.Quiebres,
                    a.Resultado.DiasSinStock, inicio.AddDays(a.Resultado.DiasDeQuiebre[^1])))
                .OrderByDescending(q => q.Quiebres).ThenByDescending(q => q.DiasSinStock).ThenBy(q => q.Nombre)
                .ToList(),
            primerMovimiento is { } primero ? DateOnly.FromDateTime(primero) : null);
    }
}
