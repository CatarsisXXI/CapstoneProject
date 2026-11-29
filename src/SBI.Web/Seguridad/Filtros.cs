using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SBI.Infraestructura.Consultas;

namespace SBI.Web.Seguridad;

/// <summary>Si la cuenta debe cambiar su contraseña (alta directa o restablecimiento), solo puede ir a cambiarla.</summary>
public sealed class ExigirCambioClaveFiltro : IAsyncActionFilter
{
    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var usuario = context.HttpContext.User;
        var controlador = context.RouteData.Values["controller"] as string;
        if (usuario.Identity?.IsAuthenticated == true
            && usuario.HasClaim(FabricaClaimsUsuario.DebeCambiarClave, "1")
            && controlador is not ("Cuenta" or "Error"))
        {
            context.Result = new RedirectToActionResult("CambiarClave", "Cuenta", null);
            return Task.CompletedTask;
        }

        return next();
    }
}

/// <summary>
/// Registra cada consulta de un reporte (o del panel, con el código «PAN») en rpt.consulta: usuario, filtros,
/// duración en milisegundos y filas (las indica la acción en HttpContext.Items). La duración va desde que
/// empieza la acción hasta que la vista termina de generarse: es el tiempo de generación del reporte (RNF05).
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RegistrarConsultaAttribute(string codigoReporte) : Attribute, IAsyncActionFilter, IAsyncResultFilter
{
    public const string ClaveFilas = "sbi:filas";
    private const string ClaveReloj = "sbi:reloj-consulta";

    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        context.HttpContext.Items[ClaveReloj] = Stopwatch.StartNew();
        return next();
    }

    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        var resultado = await next();
        if (context.HttpContext.Items[ClaveReloj] is not Stopwatch reloj
            || resultado.Exception is not null && !resultado.ExceptionHandled || resultado.Result is not (ViewResult or FileContentResult))
        {
            return;
        }

        reloj.Stop();
        var http = context.HttpContext;
        var servicio = http.RequestServices.GetRequiredService<ReporteServicio>();
        var filas = http.Items.TryGetValue(ClaveFilas, out var valor) && valor is int n ? n : 0;
        await servicio.RegistrarConsultaAsync(codigoReporte, http.User.Id(), http.Request.QueryString.Value?.TrimStart('?'),
            (int)reloj.ElapsedMilliseconds, filas);
    }
}

/// <summary>Cabeceras de seguridad: CSP sin scripts ni estilos en línea, sin marcos, sin rastreo de referencia.</summary>
public sealed class CabecerasSeguridadMiddleware(RequestDelegate siguiente)
{
    public const string Csp =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; connect-src 'self'; " +
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public Task InvokeAsync(HttpContext context)
    {
        var cabeceras = context.Response.Headers;
        cabeceras.ContentSecurityPolicy = Csp;
        cabeceras.XContentTypeOptions = "nosniff";
        cabeceras.XFrameOptions = "DENY";
        cabeceras["Referrer-Policy"] = "strict-origin-when-cross-origin";
        cabeceras["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        cabeceras["Cross-Origin-Opener-Policy"] = "same-origin";
        return siguiente(context);
    }
}
