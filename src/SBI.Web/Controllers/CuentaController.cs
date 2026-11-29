using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Administracion;
using SBI.Infraestructura.Identidad;
using SBI.Infraestructura.Trazabilidad;
using SBI.Web.Modelos;
using SBI.Web.Seguridad;

namespace SBI.Web.Controllers;

/// <summary>Inicio y cierre de sesión, cambio de contraseña y páginas de acceso (Fase 4, paso 3).</summary>
public sealed class CuentaController(
    SignInManager<Usuario> sesiones,
    UserManager<Usuario> usuarios,
    UsuarioServicio usuarioServicio,
    AuditoriaServicio auditoria) : Controller
{
    /// <summary>Mensaje genérico: no revela si el usuario existe ni si la cuenta está bloqueada.</summary>
    public const string ErrorGenerico =
        "Usuario o contraseña incorrectos. Después de 5 intentos fallidos la cuenta se bloquea durante 15 minutos.";

    [AllowAnonymous]
    [HttpGet]
    public IActionResult IniciarSesion(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Inicio");
        }

        return View(new InicioSesionModelo { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [EnableRateLimiting(Limites.InicioSesion)]
    public async Task<IActionResult> IniciarSesion(InicioSesionModelo modelo)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var nombre = modelo.Usuario.Trim();
        var usuario = await usuarios.FindByNameAsync(nombre) ?? (nombre.Contains('@') ? await usuarios.FindByEmailAsync(nombre) : null);
        if (usuario is null)
        {
            await auditoria.RegistrarAsync(AccionAuditoria.IntentoFallido, "usuario", null, nuevos: new { Usuario = nombre, Motivo = "Usuario inexistente" },
                nombreUsuario: nombre);
            return ErrorInicio(modelo);
        }

        // Pendiente, rechazado o inactivo: con la contraseña correcta se le indica que la cuenta no está habilitada (HU16 CA2).
        if (usuario.Estado != EstadoUsuario.Activo)
        {
            var claveCorrecta = await usuarios.CheckPasswordAsync(usuario, modelo.Clave);
            await auditoria.RegistrarAsync(AccionAuditoria.IntentoFallido, "usuario", usuario.Id.ToString(),
                nuevos: new { Motivo = claveCorrecta ? $"Cuenta no habilitada ({usuario.Estado})" : "Contraseña incorrecta" },
                idUsuario: usuario.Id, nombreUsuario: usuario.UserName);
            return claveCorrecta ? RedirectToAction(nameof(NoHabilitada)) : ErrorInicio(modelo);
        }

        var resultado = await sesiones.PasswordSignInAsync(usuario, modelo.Clave, isPersistent: false, lockoutOnFailure: true);
        if (resultado.Succeeded)
        {
            usuario.UltimoAcceso = DateTime.Now;
            await usuarios.UpdateAsync(usuario);
            await auditoria.RegistrarAsync(AccionAuditoria.InicioSesion, "usuario", usuario.Id.ToString(), idUsuario: usuario.Id, nombreUsuario: usuario.UserName);
            if (usuario.DebeCambiarClave)
            {
                return RedirectToAction(nameof(CambiarClave));
            }

            return Url.IsLocalUrl(modelo.ReturnUrl) ? LocalRedirect(modelo.ReturnUrl!) : RedirectToAction("Index", "Inicio");
        }

        if (resultado.IsNotAllowed)
        {
            return RedirectToAction(nameof(NoHabilitada));
        }

        await auditoria.RegistrarAsync(resultado.IsLockedOut ? AccionAuditoria.Bloqueo : AccionAuditoria.IntentoFallido, "usuario", usuario.Id.ToString(),
            nuevos: new { Motivo = resultado.IsLockedOut ? "Cuenta bloqueada 15 minutos" : "Contraseña incorrecta" },
            idUsuario: usuario.Id, nombreUsuario: usuario.UserName);
        return ErrorInicio(modelo);
    }

    private ViewResult ErrorInicio(InicioSesionModelo modelo)
    {
        ModelState.AddModelError(string.Empty, ErrorGenerico);
        modelo.Clave = string.Empty;
        return View(nameof(IniciarSesion), modelo);
    }

    [HttpPost]
    public async Task<IActionResult> CerrarSesion()
    {
        await sesiones.SignOutAsync();
        return RedirectToAction(nameof(IniciarSesion));
    }

    [HttpGet]
    public IActionResult CambiarClave() => View(new CambiarClaveModelo());

    [HttpPost]
    public async Task<IActionResult> CambiarClave(CambiarClaveModelo modelo)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var usuario = await usuarios.GetUserAsync(User);
        if (usuario is null)
        {
            return RedirectToAction(nameof(IniciarSesion));
        }

        var resultado = await usuarios.ChangePasswordAsync(usuario, modelo.ClaveActual, modelo.ClaveNueva);
        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(error.Code == "PasswordMismatch" ? nameof(modelo.ClaveActual) : nameof(modelo.ClaveNueva), error.Description);
            }

            return View(modelo);
        }

        usuario.DebeCambiarClave = false;
        await usuarios.UpdateAsync(usuario);
        await sesiones.RefreshSignInAsync(usuario);
        TempData["Exito"] = "Tu contraseña se cambió correctamente.";
        return RedirectToAction("Index", "Inicio");
    }

    /// <summary>Solicitud pública de cuenta (HU16 CA1): queda pendiente hasta que el administrador la apruebe.</summary>
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Registrarse() => View(new RegistroModelo());

    [AllowAnonymous]
    [HttpPost]
    [EnableRateLimiting(Limites.InicioSesion)]
    public async Task<IActionResult> Registrarse(RegistroModelo modelo, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var resultado = await usuarioServicio.RegistrarSolicitudAsync(
                new DatosUsuario(modelo.Usuario, modelo.NombreCompleto, modelo.Correo, modelo.Area, modelo.Cargo, Motivo: modelo.Motivo, Clave: modelo.Clave), ct);
            if (resultado.Exito)
            {
                TempData["Exito"] = resultado.Mensaje;
                return RedirectToAction(nameof(SolicitudEnviada));
            }

            foreach (var (campo, mensajes) in resultado.Errores)
            {
                foreach (var mensaje in mensajes)
                {
                    ModelState.AddModelError(campo, mensaje);
                }
            }
        }

        modelo.Clave = string.Empty;
        modelo.Confirmacion = string.Empty;
        return View(modelo);
    }

    [AllowAnonymous]
    public IActionResult SolicitudEnviada() => View();

    [AllowAnonymous]
    public IActionResult AccesoDenegado()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [AllowAnonymous]
    public IActionResult NoHabilitada() => View();
}
