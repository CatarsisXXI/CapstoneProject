using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Reglas;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Consultas;

/// <summary>Periodo de análisis del consumo, con ambos extremos incluidos.</summary>
public sealed record PeriodoAnalisis(DateOnly Desde, DateOnly Hasta)
{
    public int Dias => Hasta.DayNumber - Desde.DayNumber + 1;
}

/// <summary>Periodo ya validado y, si se tuvo que corregir lo pedido, el motivo para mostrarlo al usuario.</summary>
public sealed record PeriodoResuelto(PeriodoAnalisis Periodo, bool PorDefecto, string? Aviso);

/// <summary>Umbrales de los parámetros del sistema que usan R09, R10 y R11 (REQUISITOS §7.8).</summary>
public sealed record UmbralesAnalisis(
    int DiasAlta = ReglasRotacion.DiasAltaPorDefecto,
    int DiasBaja = ReglasRotacion.DiasBajaPorDefecto,
    int DiasCoberturaExceso = ReglasSobreinventario.DiasCoberturaPorDefecto,
    int DiasCoberturaReposicion = ReglasReposicion.DiasCoberturaPorDefecto);

/// <summary>Consumo y rotación de un producto en el periodo (R09). El costo de referencia es el del último lote registrado.</summary>
public sealed record FilaAnalisis(
    int IdProducto,
    string Codigo,
    string Nombre,
    string Categoria,
    string? Proveedor,
    string Unidad,
    decimal Disponible,
    decimal Minimo,
    decimal? Maximo,
    decimal ValorDisponible,
    decimal? CostoReferencia,
    decimal Consumo,
    decimal ConsumoDiario,
    decimal? DiasInventario,
    decimal? Indice,
    ClaseRotacion Clase)
{
    /// <summary>Costo promedio del stock disponible; sin stock, el costo de referencia.</summary>
    public decimal CostoPromedio => Disponible > 0 ? ValorDisponible / Disponible : CostoReferencia ?? 0;
}

/// <summary>Producto en sobreinventario (R10) con las unidades que sobran y su valor.</summary>
public sealed record FilaSobreinventario(FilaAnalisis Producto, MotivoSobreinventario Motivo, decimal Exceso)
{
    public decimal ValorExceso => Exceso * Producto.CostoPromedio;
}

/// <summary>Producto a reponer (R11) con el stock objetivo y la cantidad sugerida.</summary>
public sealed record FilaReposicion(FilaAnalisis Producto, decimal StockObjetivo, decimal Sugerida)
{
    public decimal? CostoEstimado => Producto.CostoReferencia is { } costo ? Sugerida * costo : null;
}

/// <summary>
/// Análisis del inventario del Sprint 3: rotación R09 (HU04), sobreinventario R10 (HU05) y sugerencia de reposición
/// R11 (HU06). El consumo sale de inv.movimiento y el stock de inv.vw_stock_producto (o de la función por almacén),
/// con los mismos filtros de categoría, proveedor, almacén y texto que los demás reportes.
/// </summary>
public sealed class AnalisisInventarioServicio(SbiDbContext db, StockConsultaServicio stock, CargaConsultaServicio cargas)
{
    public const int MaximoDiasPeriodo = 730;

    /// <summary>
    /// Valida el periodo pedido. Por defecto termina en la fecha de la última carga completada (los datos de consumo
    /// llegan hasta ahí) y abarca <paramref name="diasPorDefecto"/> días; nunca termina después de hoy ni dura más de
    /// <see cref="MaximoDiasPeriodo"/> días.
    /// </summary>
    public async Task<PeriodoResuelto> ResolverPeriodoAsync(DateOnly? desde, DateOnly? hasta, int diasPorDefecto, CancellationToken ct = default)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var ultimaCarga = await cargas.UltimaActualizacionAsync(ct);
        var finPorDefecto = ultimaCarga is { } fecha ? Minimo(DateOnly.FromDateTime(fecha), hoy) : hoy;
        var dias = Math.Clamp(diasPorDefecto, 1, MaximoDiasPeriodo);
        string? aviso = null;

        var fin = hasta ?? finPorDefecto;
        if (fin > hoy)
        {
            fin = hoy;
            aviso = "La fecha final no puede ser posterior a hoy: se usó la fecha de hoy.";
        }

        var inicio = desde ?? fin.AddDays(1 - dias);
        if (inicio > fin)
        {
            fin = finPorDefecto;
            inicio = fin.AddDays(1 - dias);
            aviso = "La fecha inicial era posterior a la final: se usó el periodo por defecto.";
        }
        else if (fin.DayNumber - inicio.DayNumber + 1 > MaximoDiasPeriodo)
        {
            inicio = fin.AddDays(1 - MaximoDiasPeriodo);
            aviso = $"El periodo se limitó a {MaximoDiasPeriodo} días.";
        }

        return new PeriodoResuelto(new PeriodoAnalisis(inicio, fin), desde is null && hasta is null, aviso);
    }

    /// <summary>Consumo, días de inventario y clase de rotación de cada producto activo que cumple los filtros.</summary>
    public async Task<IReadOnlyList<FilaAnalisis>> AnalizarAsync(FiltroStock f, PeriodoAnalisis periodo, UmbralesAnalisis u,
        CancellationToken ct = default)
    {
        var productos = await stock.Consulta(f with { Estado = null })
            .Select(p => new
            {
                p.IdProducto, p.Codigo, p.Nombre, p.Categoria, p.Proveedor, p.UnidadMedida, p.StockDisponible, p.StockMinimo, p.StockMaximo,
                p.ValorDisponible
            })
            .ToListAsync(ct);
        var ids = productos.Select(p => p.IdProducto).ToList();
        var consumos = await ConsumosAsync(ids, periodo, f.IdAlmacen, ct);
        var costos = await CostosReferenciaAsync(db, ids, ct);
        return productos.Select(p =>
        {
            var consumo = consumos.GetValueOrDefault(p.IdProducto);
            var diario = ReglasRotacion.ConsumoPromedioDiario(consumo, periodo.Dias);
            var dias = ReglasRotacion.DiasInventario(p.StockDisponible, diario);
            return new FilaAnalisis(p.IdProducto, p.Codigo, p.Nombre, p.Categoria, p.Proveedor, p.UnidadMedida, p.StockDisponible, p.StockMinimo,
                p.StockMaximo, p.ValorDisponible, costos.TryGetValue(p.IdProducto, out var c) ? c : null, Math.Max(0, consumo), diario, dias,
                ReglasRotacion.Indice(consumo, p.StockDisponible), ReglasRotacion.Clasificar(diario, dias, u.DiasAlta, u.DiasBaja));
        }).ToList();
    }

    /// <summary>R09: de la rotación alta a la baja y luego sin movimiento; dentro de cada clase, por días de inventario.</summary>
    public static IReadOnlyList<FilaAnalisis> OrdenarRotacion(IEnumerable<FilaAnalisis> filas) =>
        filas.OrderBy(f => f.Clase)
            .ThenBy(f => f.DiasInventario ?? decimal.MaxValue)
            .ThenByDescending(f => f.Disponible)
            .ThenBy(f => f.Nombre, Comparador)
            .ToList();

    /// <summary>R10: productos en sobreinventario, por motivo y de mayor a menor exceso.</summary>
    public static IReadOnlyList<FilaSobreinventario> Sobreinventario(IEnumerable<FilaAnalisis> filas, UmbralesAnalisis u) =>
        filas.Select(f => (Fila: f, Evaluacion: ReglasSobreinventario.Evaluar(f.Disponible, f.Maximo, f.ConsumoDiario, u.DiasCoberturaExceso)))
            .Where(x => x.Evaluacion is not null)
            .Select(x => new FilaSobreinventario(x.Fila, x.Evaluacion!.Motivo, x.Evaluacion.Exceso))
            .OrderBy(x => x.Motivo)
            .ThenByDescending(x => x.Exceso)
            .ThenBy(x => x.Producto.Nombre, Comparador)
            .ToList();

    /// <summary>
    /// R11: productos con cantidad sugerida mayor que cero, del más urgente al menos urgente (HU06 CA3): primero sin
    /// stock disponible, luego por días de inventario ascendentes (los que no tienen consumo, al final) y por nombre.
    /// </summary>
    public static IReadOnlyList<FilaReposicion> Reposicion(IEnumerable<FilaAnalisis> filas, UmbralesAnalisis u) =>
        filas.Select(f => new FilaReposicion(f,
                ReglasReposicion.StockObjetivo(f.Minimo, f.Maximo, f.ConsumoDiario, u.DiasCoberturaReposicion),
                ReglasReposicion.CantidadSugerida(f.Disponible, f.Minimo, f.Maximo, f.ConsumoDiario, u.DiasCoberturaReposicion)))
            .Where(r => r.Sugerida > 0)
            .OrderBy(r => r.Producto.Disponible > 0 ? 1 : 0)
            .ThenBy(r => r.Producto.DiasInventario ?? decimal.MaxValue)
            .ThenBy(r => r.Producto.Nombre, Comparador)
            .ToList();

    /// <summary>
    /// Costo unitario del último lote activo registrado de cada producto: referencia para valorizar lo que se repone
    /// (R02 y R11).
    /// </summary>
    internal static Task<Dictionary<int, decimal>> CostosReferenciaAsync(SbiDbContext db, IReadOnlyCollection<int> ids, CancellationToken ct) =>
        db.Lotes.AsNoTracking().Where(l => ids.Contains(l.IdProducto) && l.Estado == EstadoLote.Activo)
            .GroupBy(l => l.IdProducto)
            .Select(g => new
            {
                IdProducto = g.Key,
                Costo = g.OrderByDescending(l => l.FechaCreacion).ThenByDescending(l => l.Id).Select(l => l.CostoUnitario).First()
            })
            .ToDictionaryAsync(c => c.IdProducto, c => c.Costo, ct);

    /// <summary>
    /// Consumo neto del periodo por producto. SQL solo filtra y agrupa las ventas y devoluciones; cuánto aporta cada
    /// tipo lo decide la regla del dominio <see cref="ReglasRotacion.AporteAlConsumo"/>.
    /// </summary>
    private async Task<Dictionary<int, decimal>> ConsumosAsync(IReadOnlyCollection<int> ids, PeriodoAnalisis periodo, int? idAlmacen,
        CancellationToken ct)
    {
        var desde = periodo.Desde.ToDateTime(TimeOnly.MinValue);
        var hasta = periodo.Hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var movimientos = db.Movimientos.AsNoTracking().Where(m => m.FechaHora >= desde && m.FechaHora < hasta
            && ((m.Tipo == TipoMovimiento.Salida && m.DocumentoReferencia == ReglasRotacion.CodigoVenta)
                || (m.Tipo == TipoMovimiento.Ingreso && m.DocumentoReferencia == ReglasRotacion.CodigoDevolucionCliente)));
        if (idAlmacen is { } almacen)
        {
            movimientos = movimientos.Where(m => m.IdAlmacen == almacen);
        }

        var grupos = await movimientos
            .Join(db.Lotes, m => m.IdLote, l => l.Id, (m, l) => new { l.IdProducto, m.Tipo, m.DocumentoReferencia, m.Cantidad })
            .Where(x => ids.Contains(x.IdProducto))
            .GroupBy(x => new { x.IdProducto, x.Tipo, x.DocumentoReferencia })
            .Select(g => new { g.Key.IdProducto, g.Key.Tipo, g.Key.DocumentoReferencia, Cantidad = g.Sum(x => x.Cantidad) })
            .ToListAsync(ct);
        return grupos.GroupBy(g => g.IdProducto)
            .ToDictionary(g => g.Key, g => g.Sum(x => ReglasRotacion.AporteAlConsumo(x.Tipo, x.DocumentoReferencia, x.Cantidad)));
    }

    private static DateOnly Minimo(DateOnly a, DateOnly b) => a < b ? a : b;

    private static readonly StringComparer Comparador = StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("es-PE"), true);
}
