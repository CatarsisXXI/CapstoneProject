using Microsoft.AspNetCore.Mvc;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Administracion;
using SBI.Web.Seguridad;

namespace SBI.Web.Areas.Admin.Controllers;

/// <summary>Administración › Parámetros del sistema (REQUISITOS §7.8).</summary>
[Area("Admin")]
[RequierePermiso(Permisos.ParametrosGestionar)]
public sealed class ParametrosController(ParametroAdminServicio servicio) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await servicio.ListarAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Guardar(Dictionary<string, string?>? valores, CancellationToken ct)
    {
        var resultado = await servicio.GuardarAsync(valores ?? [], User.Identity?.Name ?? "administrador", ct);
        if (!resultado.Exito)
        {
            foreach (var (campo, mensajes) in resultado.Errores)
            {
                ModelState.AddModelError(campo, string.Join(" ", mensajes));
            }

            ViewData["Valores"] = valores;
            return View(nameof(Index), await servicio.ListarAsync(ct));
        }

        TempData["Exito"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }
}
