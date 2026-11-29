using Microsoft.AspNetCore.Mvc;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Administracion;
using SBI.Web.Seguridad;

namespace SBI.Web.Areas.Admin.Controllers;

/// <summary>Administración › Perfiles y permisos: matriz editable (HU20).</summary>
[Area("Admin")]
[RequierePermiso(Permisos.PerfilesGestionar)]
public sealed class PerfilesController(MatrizPermisosServicio servicio) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await servicio.ObtenerAsync(ct));

    /// <summary>El formulario envía permisos[idPerfil] = códigos marcados.</summary>
    [HttpPost]
    public async Task<IActionResult> Guardar(Dictionary<int, List<string>>? permisos, CancellationToken ct)
    {
        var seleccion = (permisos ?? []).ToDictionary(p => p.Key, p => (IReadOnlyCollection<string>)p.Value);
        var resultado = await servicio.GuardarAsync(seleccion, ct);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Resumen;
        return RedirectToAction(nameof(Index));
    }
}
