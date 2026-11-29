using Microsoft.AspNetCore.Mvc;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Administracion;
using SBI.Web.Modelos;
using SBI.Web.Seguridad;

namespace SBI.Web.Areas.Admin.Controllers;

/// <summary>Administración › Usuarios (HU15, HU16): solicitudes, alta directa, edición, clave y eliminación.</summary>
[Area("Admin")]
[RequierePermiso(Permisos.UsuariosVer)]
public sealed class UsuariosController(UsuarioServicio servicio) : Controller
{
    public async Task<IActionResult> Index(string? perfil, EstadoUsuario? estado, string? q, CancellationToken ct)
    {
        var lista = await servicio.ListarAsync(new FiltroUsuarios(perfil, estado, q), ct);
        return View(new UsuariosModelo(lista, await servicio.PerfilesAsync(ct), perfil, estado, q, await servicio.PendientesAsync(ct)));
    }

    [RequierePermiso(Permisos.UsuariosAprobar)]
    public async Task<IActionResult> Solicitudes(CancellationToken ct)
    {
        var pendientes = await servicio.ListarAsync(new FiltroUsuarios(Estado: EstadoUsuario.Pendiente), ct);
        return View(new SolicitudesModelo(pendientes, await servicio.PerfilesAsync(ct)));
    }

    [HttpPost]
    [RequierePermiso(Permisos.UsuariosAprobar)]
    public async Task<IActionResult> Aprobar(int id, string? perfil, CancellationToken ct) =>
        Volver(await servicio.AprobarAsync(id, perfil, User.Id()!.Value, ct), nameof(Solicitudes));

    [HttpPost]
    [RequierePermiso(Permisos.UsuariosAprobar)]
    public async Task<IActionResult> Rechazar(int id, string? motivo, CancellationToken ct) =>
        Volver(await servicio.RechazarAsync(id, motivo, ct), nameof(Solicitudes));

    [RequierePermiso(Permisos.UsuariosCrear)]
    public async Task<IActionResult> Crear(CancellationToken ct) =>
        View("Formulario", new UsuarioEdicionModelo(new UsuarioFormulario(), null, await servicio.PerfilesAsync(ct)));

    [HttpPost]
    [RequierePermiso(Permisos.UsuariosCrear)]
    public async Task<IActionResult> Crear(UsuarioFormulario formulario, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var resultado = await servicio.CrearAsync(formulario.ADatos(), User.Id()!.Value, ct);
            if (resultado.Exito)
            {
                TempData["Exito"] = resultado.Mensaje;
                return RedirectToAction(nameof(Index));
            }

            Copiar(resultado);
        }

        formulario.Clave = null;
        return View("Formulario", new UsuarioEdicionModelo(formulario, null, await servicio.PerfilesAsync(ct)));
    }

    [RequierePermiso(Permisos.UsuariosEditar)]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var usuario = await servicio.ObtenerAsync(id, ct);
        if (usuario is null)
        {
            return NotFound();
        }

        var formulario = new UsuarioFormulario
        {
            Id = usuario.Id, Usuario = usuario.Usuario, NombreCompleto = usuario.NombreCompleto, Correo = usuario.Correo ?? string.Empty,
            Area = usuario.Area, Cargo = usuario.Cargo, Perfil = usuario.Perfil, Estado = usuario.Estado
        };
        return View("Formulario", new UsuarioEdicionModelo(formulario, usuario, await servicio.PerfilesAsync(ct)));
    }

    [HttpPost]
    [RequierePermiso(Permisos.UsuariosEditar)]
    public async Task<IActionResult> Editar(int id, UsuarioFormulario formulario, CancellationToken ct)
    {
        ModelState.Remove(nameof(UsuarioFormulario.Clave));
        ModelState.Remove(nameof(UsuarioFormulario.Usuario));
        var usuario = await servicio.ObtenerAsync(id, ct);
        if (usuario is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var resultado = await servicio.EditarAsync(id, formulario.ADatos(), User.Id()!.Value, ct);
            if (resultado.Exito)
            {
                TempData["Exito"] = resultado.Mensaje;
                return RedirectToAction(nameof(Index));
            }

            Copiar(resultado);
        }

        formulario.Id = id;
        formulario.Usuario = usuario.Usuario;
        return View("Formulario", new UsuarioEdicionModelo(formulario, usuario, await servicio.PerfilesAsync(ct)));
    }

    [HttpPost]
    [RequierePermiso(Permisos.UsuariosEditar)]
    public async Task<IActionResult> RestablecerClave(int id, string? clave, CancellationToken ct) =>
        Volver(await servicio.RestablecerClaveAsync(id, clave, ct), nameof(Editar), id);

    [HttpPost]
    [RequierePermiso(Permisos.UsuariosEliminar)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct) =>
        Volver(await servicio.EliminarAsync(id, User.Id()!.Value, ct), nameof(Index));

    private RedirectToActionResult Volver(Resultado resultado, string accion, int? id = null)
    {
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Resumen;
        return RedirectToAction(accion, id is null ? null : new { id });
    }

    private void Copiar(Resultado resultado)
    {
        foreach (var (campo, mensajes) in resultado.Errores)
        {
            foreach (var mensaje in mensajes)
            {
                ModelState.AddModelError(campo, mensaje);
            }
        }
    }
}
