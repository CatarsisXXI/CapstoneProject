using SBI.Dominio.Parametros;
using SBI.Infraestructura.Consultas;
using SBI.Web.Modelos;
using static SBI.Web.Modelos.Formatos;

namespace SBI.Web.Servicios;

/// <summary>
/// Arma la franja de indicadores de cada pantalla (REQUISITOS §7.1) sobre inv.vw_stock_producto, con
/// los mismos filtros que el contenido (HU11 CA1). Sin el permiso Stock.VerCostos no envía valores en
/// soles a la vista (HU20 CA4).
/// </summary>
public sealed class IndicadorServicio(StockConsultaServicio stock, ParametroServicio parametros)
{
    /// <param name="enlaceAlertas">Enlace a R02 con el estado indicado; nulo si el perfil no tiene R02 (se usa R01 filtrado).</param>
    /// <param name="enlaceVencimientos">Enlace a R03, o nulo si el perfil no puede abrirlo.</param>
    /// <param name="enlaceConteos">Enlace a R05, o nulo si el perfil no puede abrirlo.</param>
    public async Task<IReadOnlyList<Indicador>> PanelAsync(FiltroStock filtro, bool verCostos, Func<object, string> enlaceStock,
        Func<string, string>? enlaceAlertas, string? enlaceVencimientos, string? enlaceConteos, CancellationToken ct = default)
    {
        string Alertas(string estado) => enlaceAlertas?.Invoke(estado) ?? enlaceStock(new { estado });

        var resumen = await stock.ResumenAsync(filtro, ct);
        var horizonte = await parametros.EnteroAsync(ParametrosSistema.DiasAlertaVencimiento, 90, ct);
        var meta = await parametros.DecimalAsync(ParametrosSistema.MetaExactitud, 95, ct);
        var vencimientos = await stock.VencimientosAsync(filtro, horizonte, ct);
        var exactitud = await stock.ExactitudUltimoConteoAsync(ct);

        var lista = new List<Indicador>
        {
            new("I01", "Productos activos", Entero(resumen.Productos), Enlace: enlaceStock(new { }), Icono: "bi-box-seam"),
            new("I02", "Unidades disponibles", Cantidad(resumen.UnidadesDisponibles),
                Detalle: $"de {Cantidad(resumen.UnidadesTotales)} en stock", Enlace: enlaceStock(new { }), Icono: "bi-stack")
        };
        if (verCostos)
        {
            lista.Add(new("I03", "Valor del inventario", Soles(resumen.Valor), Enlace: enlaceStock(new { orden = "valor", desc = true }), Icono: "bi-cash-coin"));
        }

        lista.Add(new("I04", "Productos sin stock", Entero(resumen.SinStock), resumen.SinStock > 0 ? TonoIndicador.Critico : TonoIndicador.Neutro,
            "Stock disponible igual a cero", Alertas("Sin stock"), "bi-x-octagon"));
        lista.Add(new("I05", "Productos bajo mínimo", Entero(resumen.BajoMinimo), resumen.BajoMinimo > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro,
            "Por debajo del stock mínimo", Alertas("Bajo mínimo"), "bi-exclamation-triangle"));
        lista.Add(new("I06", "Productos en sobreinventario", Entero(resumen.Sobreinventario), resumen.Sobreinventario > 0 ? TonoIndicador.Sobre : TonoIndicador.Neutro,
            "Por encima del stock máximo", enlaceStock(new { estado = "Sobreinventario" }), "bi-arrow-up-circle"));
        lista.Add(new("I07", "Lotes por vencer y vencidos", $"{Entero(vencimientos.LotesPorVencer)} · {Entero(vencimientos.LotesVencidos)}",
            vencimientos.LotesVencidos > 0 ? TonoIndicador.Critico : vencimientos.LotesPorVencer > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro,
            $"Por vencer en {horizonte} días · vencidos con stock", enlaceVencimientos, "bi-calendar-x"));
        lista.Add(new("I08", "Exactitud del último conteo", exactitud is { } e ? Porcentaje(e) : "Sin datos",
            exactitud is null ? TonoIndicador.Neutro : exactitud >= meta ? TonoIndicador.Normal : TonoIndicador.Alerta,
            exactitud is null ? "Aún no hay conteos cerrados" : $"Meta: {Porcentaje(meta)}", enlaceConteos, "bi-clipboard-check"));
        return lista;
    }

    public async Task<IReadOnlyList<Indicador>> StockAsync(FiltroStock filtro, bool verCostos, Func<object, string> enlace, CancellationToken ct = default)
    {
        var r = await stock.ResumenAsync(filtro, ct);
        return StockDesdeResumen(r, verCostos, enlace);
    }

    public static IReadOnlyList<Indicador> StockDesdeResumen(ResumenStock r, bool verCostos, Func<object, string> enlace)
    {
        var lista = new List<Indicador>
        {
            new("R01-1", "Productos", Entero(r.Productos), Icono: "bi-box-seam"),
            new("R01-2", "Unidades disponibles", Cantidad(r.UnidadesDisponibles), Detalle: $"de {Cantidad(r.UnidadesTotales)} en stock", Icono: "bi-stack")
        };
        if (verCostos)
        {
            lista.Add(new("R01-3", "Valor del inventario", Soles(r.Valor), Icono: "bi-cash-coin"));
        }

        lista.Add(new("R01-4", "Sin stock", Entero(r.SinStock), r.SinStock > 0 ? TonoIndicador.Critico : TonoIndicador.Neutro,
            Enlace: enlace(new { estado = "Sin stock" }), Icono: "bi-x-octagon"));
        lista.Add(new("R01-5", "Bajo mínimo", Entero(r.BajoMinimo), r.BajoMinimo > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro,
            Enlace: enlace(new { estado = "Bajo mínimo" }), Icono: "bi-exclamation-triangle"));
        lista.Add(new("R01-6", "Sobreinventario", Entero(r.Sobreinventario), r.Sobreinventario > 0 ? TonoIndicador.Sobre : TonoIndicador.Neutro,
            Enlace: enlace(new { estado = "Sobreinventario" }), Icono: "bi-arrow-up-circle"));
        return lista;
    }

    public static IReadOnlyList<Indicador> Cargas(ResumenCargas r, decimal limiteRechazo) =>
    [
        new("R06-1", "Última carga completada", FechaHora(r.UltimaCompletada), Icono: "bi-clock-history"),
        new("R06-2", "Filas cargadas", Entero(r.FilasCargadas), TonoIndicador.Normal, $"de {Entero(r.FilasLeidas)} leídas", Icono: "bi-check2-circle"),
        new("R06-3", "Filas rechazadas", Entero(r.FilasRechazadas), r.FilasRechazadas > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro, Icono: "bi-x-circle"),
        new("R06-4", "Porcentaje de rechazo", Porcentaje(r.PorcentajeRechazo), r.PorcentajeRechazo > limiteRechazo ? TonoIndicador.Critico : TonoIndicador.Neutro,
            $"Límite por carga: {Porcentaje(limiteRechazo)}", Icono: "bi-percent")
    ];
}
