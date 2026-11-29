using Microsoft.AspNetCore.Mvc;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Administracion;
using SBI.Infraestructura.Conteos;
using SBI.Infraestructura.Mantenimiento;
using SBI.Web.Modelos;
using SBI.Web.Seguridad;

namespace SBI.Web.Controllers;

/// <summary>Conteo físico (HU14, DD27): abrir, registrar a ciegas con guardado parcial, cerrar o descartar.</summary>
[RequierePermiso(Permisos.ConteosVer)]
public sealed class ConteosController(ConteoServicio servicio, CatalogoServicio catalogos, PermisosUsuario permisos) : Controller
{
    public async Task<IActionResult> Index(int? almacen, EstadoConteo? estado, CancellationToken ct) =>
        View(new ConteosModelo(await servicio.ListarAsync(almacen, estado, ct), await catalogos.OpcionesAsync(TipoCatalogo.Almacenes, almacen, ct), almacen, estado));

    [HttpPost]
    [RequierePermiso(Permisos.ConteosRegistrar)]
    public async Task<IActionResult> Abrir(int? idAlmacen, DateOnly? fechaConteo, string? observacion, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisa el almacén y la fecha del conteo.";
            return RedirectToAction(nameof(Index));
        }

        var resultado = await servicio.AbrirAsync(idAlmacen, fechaConteo, observacion, User.Id()!.Value, ct);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Resumen;
        return resultado.Exito ? RedirectToAction(nameof(Registrar), new { id = resultado.Id }) : RedirectToAction(nameof(Index));
    }

    /// <summary>Formulario ciego: muestra los lotes pero no el stock del sistema.</summary>
    [RequierePermiso(Permisos.ConteosRegistrar)]
    public async Task<IActionResult> Registrar(int id, CancellationToken ct)
    {
        var conteo = await servicio.ObtenerAsync(id, ct);
        if (conteo is null)
        {
            return NotFound();
        }

        if (conteo.Estado == EstadoConteo.Cerrado)
        {
            return await permisos.TieneAsync(Permisos.VerReporte("R05"))
                ? RedirectToAction("Conteos", "Reportes", new { conteo = id })
                : RedirectToAction(nameof(Index));
        }

        return View(new RegistroConteoModelo(conteo, await servicio.LineasAsync(id, ct)));
    }

    [HttpPost]
    [RequierePermiso(Permisos.ConteosRegistrar)]
    public async Task<IActionResult> Registrar(int id, [FromForm(Name = "cantidad")] Dictionary<int, decimal?> cantidad,
        [FromForm(Name = "observacion")] Dictionary<int, string?> observacion, bool cerrar, CancellationToken ct)
    {
        var conteo = await servicio.ObtenerAsync(id, ct);
        if (conteo is null)
        {
            return NotFound();
        }

        if (cerrar && !await permisos.TieneAsync(Permisos.ConteosCerrar))
        {
            return Forbid();
        }

        if (conteo.Estado == EstadoConteo.Cerrado)
        {
            TempData["Error"] = "El conteo está cerrado: ya no se puede modificar.";
            return RedirectToAction(nameof(Registrar), new { id });
        }

        if (ModelState.IsValid)
        {
            var resultado = await servicio.GuardarAsync(id, cantidad, observacion, ct);
            if (resultado.Exito && cerrar)
            {
                resultado = await servicio.CerrarAsync(id, User.Id()!.Value, ct);
                if (resultado.Exito)
                {
                    TempData["Exito"] = resultado.Mensaje;
                    return RedirectToAction(nameof(Registrar), new { id });
                }
            }

            if (resultado.Exito)
            {
                TempData["Exito"] = resultado.Mensaje;
                return RedirectToAction(nameof(Registrar), new { id });
            }

            foreach (var (campo, mensajes) in resultado.Errores)
            {
                mensajes.ForEach(m => ModelState.AddModelError(campo, m));
            }
        }

        // Se vuelve a mostrar lo que se escribió, con los errores junto a cada lote.
        return View(new RegistroConteoModelo(conteo, await servicio.LineasAsync(id, ct)));
    }

    [HttpPost]
    [RequierePermiso(Permisos.ConteosRegistrar)]
    public async Task<IActionResult> Descartar(int id, CancellationToken ct)
    {
        var resultado = await servicio.DescartarAsync(id, ct);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Resumen;
        return RedirectToAction(nameof(Index));
    }
}
