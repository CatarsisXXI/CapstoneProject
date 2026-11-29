using Microsoft.AspNetCore.Mvc;
using SBI.Web.Modelos;

namespace SBI.Web.ViewComponents;

/// <summary>
/// Franja de indicadores reutilizable (DD21, RNF11). La dibuja _LayoutReporte siempre después del
/// encabezado y antes de los filtros y del contenido.
/// </summary>
public sealed class IndicadoresViewComponent : ViewComponent
{
    public const string ClaveViewData = "Indicadores";

    public IViewComponentResult Invoke(IReadOnlyList<Indicador>? indicadores) => View(indicadores ?? []);
}
