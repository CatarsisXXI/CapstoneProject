using Microsoft.AspNetCore.Mvc;
using SBI.Dominio.Reportes;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Consultas;
using SBI.Web.Modelos;
using SBI.Web.Seguridad;
using SBI.Web.Servicios;
using SBI.Web.ViewComponents;

namespace SBI.Web.Controllers;

/// <summary>Panel de inicio (HU01): indicadores I01 a I08 arriba, filtros (HU11), alertas de stock (HU02) y gráficos.</summary>
public sealed class InicioController(
    StockConsultaServicio stock,
    ReportesOperativosServicio operativos,
    IndicadorServicio indicadores,
    OpcionesFiltroServicio opciones,
    PermisosUsuario permisos) : Controller
{
    public const int MaximoAlertas = 8;

    [RequierePermiso(Permisos.PanelVer)]
    [RegistrarConsulta(CatalogoReportes.CodigoPanel)]
    public async Task<IActionResult> Index([FromQuery] FiltroStockModelo filtro, CancellationToken ct)
    {
        filtro.Corte = null;
        var dominio = filtro.ADominio();
        var verCostos = await permisos.TieneAsync(Permisos.StockVerCostos);

        // Las tarjetas solo enlazan a los reportes que el perfil puede abrir (HU20).
        var verR02 = await permisos.TieneAsync(Permisos.VerReporte("R02"));
        var verR03 = await permisos.TieneAsync(Permisos.VerReporte("R03"));
        var verR05 = await permisos.TieneAsync(Permisos.VerReporte("R05"));
        ViewData[IndicadoresViewComponent.ClaveViewData] = await indicadores.PanelAsync(dominio, verCostos,
            valores => Url.Action("Stock", "Reportes", Combinar(filtro, valores))!,
            verR02 ? estado => Url.Action("BajoMinimo", "Reportes", Combinar(filtro, new { estado }))! : null,
            verR03 ? Url.Action("Vencimientos", "Reportes", Combinar(filtro, new { })) : null,
            verR05 ? Url.Action("Conteos", "Reportes") : null, ct);

        // HU02: bloque de alertas con los productos más críticos (REQUISITOS §7.3).
        var alertas = await operativos.BajoMinimoAsync(dominio with { Estado = null }, ct);
        var modelo = new PanelModelo(filtro, await opciones.ObtenerAsync(ct), await stock.ResumenAsync(dominio, ct),
            await stock.PorCategoriaAsync(dominio, ct), await stock.VencimientosPorMesAsync(dominio, ct), verCostos,
            new AlertasPanelModelo(alertas.Take(MaximoAlertas).ToList(), alertas.Count,
                verR02 ? Url.Action("BajoMinimo", "Reportes", Combinar(filtro, new { })) : null));
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = modelo.Resumen.Productos;
        return View(modelo);
    }

    /// <summary>Los enlaces de las tarjetas llevan al reporte con los mismos filtros del panel.</summary>
    private static Dictionary<string, string?> Combinar(FiltroStockModelo filtro, object valores) =>
        new FiltroStockModelo
        {
            Categoria = filtro.Categoria, Proveedor = filtro.Proveedor, Laboratorio = filtro.Laboratorio, Almacen = filtro.Almacen, Q = filtro.Q
        }.Ruta(valores);
}
