using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SBI.Web.Controllers;

/// <summary>Páginas de error propias, sin detalles técnicos.</summary>
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public sealed class ErrorController : Controller
{
    public sealed record ErrorModelo(int Codigo, string Titulo, string Detalle);

    [Route("Error/{codigo:int}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Index(int codigo)
    {
        var (titulo, detalle) = codigo switch
        {
            400 => ("Solicitud no válida", "La solicitud no se pudo procesar. Si enviaste un formulario, recarga la página e inténtalo de nuevo."),
            403 => ("Acceso denegado", "Tu perfil no tiene permiso para ver esta página."),
            404 => ("Página no encontrada", "La dirección que escribiste no existe o el registro ya no está disponible."),
            413 => ("Archivo demasiado grande", "El archivo supera el tamaño máximo permitido."),
            429 => ("Demasiados intentos", "Hiciste demasiadas solicitudes seguidas. Espera un minuto e inténtalo de nuevo."),
            _ => ("Ocurrió un error", "Algo salió mal al procesar la solicitud. Inténtalo de nuevo; si continúa, avisa al área de TI.")
        };
        Response.StatusCode = codigo;
        return View(new ErrorModelo(codigo, titulo, detalle));
    }
}
