using System.Net;
using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Seguridad;
using SBI.Pruebas.Infraestructura;
using SBI.Web.Controllers;
using SBI.Web.Seguridad;

namespace SBI.Pruebas.Web;

/// <summary>Inicio de sesión, bloqueo, cuentas no habilitadas, antifalsificación y cabeceras (Fase 4, pasos 1 a 4).</summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Seguridad)]
public class SeguridadPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    public Task InitializeAsync() => UsuariosPrueba.AsegurarAsync(bd);

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task InicioDeSesionCorrectoLlevaAlPanelYSeAudita()
    {
        using var navegador = new Navegador(bd);

        var respuesta = await navegador.IniciarSesionAsync(UsuariosPrueba.JefeAlmacen, UsuariosPrueba.Clave);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("/", respuesta.Ruta());
        var documento = await Navegador.DocumentoAsync(respuesta);
        Assert.Contains($"Usuario {UsuariosPrueba.JefeAlmacen}", documento.QuerySelector(".usuario-nombre")!.TextContent);
        await using var db = bd.CrearContexto();
        Assert.True(await db.Auditorias.AnyAsync(a => a.Accion == AccionAuditoria.InicioSesion && a.NombreUsuario == UsuariosPrueba.JefeAlmacen));
    }

    [Theory]
    [InlineData(UsuariosPrueba.JefeAlmacen, "ClaveIncorrecta-1!")]
    [InlineData("no.existe", "Cualquiera-123!")]
    public async Task UsuarioOClaveIncorrectosMuestranUnErrorGenerico(string usuario, string clave)
    {
        using var navegador = new Navegador(bd);

        var respuesta = await navegador.IniciarSesionAsync(usuario, clave);

        Assert.Equal("/Cuenta/IniciarSesion", respuesta.Ruta());
        Assert.Contains(CuentaController.ErrorGenerico, (await Navegador.DocumentoAsync(respuesta)).Body!.TextContent);
    }

    [Fact]
    public async Task LaCuentaSeBloqueaAlQuintoIntentoFallido()
    {
        var usuario = await UsuariosPrueba.CrearTemporalAsync(bd, Perfiles.Consulta);
        using var navegador = new Navegador(bd);

        for (var i = 1; i <= 5; i++)
        {
            await navegador.IniciarSesionAsync(usuario, $"Incorrecta-{i}aA!");
        }

        var conClaveCorrecta = await navegador.IniciarSesionAsync(usuario, UsuariosPrueba.Clave);

        Assert.Equal("/Cuenta/IniciarSesion", conClaveCorrecta.Ruta());
        Assert.Contains(CuentaController.ErrorGenerico, (await Navegador.DocumentoAsync(conClaveCorrecta)).Body!.TextContent);
        await using var db = bd.CrearContexto();
        var guardado = await db.Users.SingleAsync(u => u.UserName == usuario);
        Assert.True(guardado.LockoutEnd > DateTimeOffset.UtcNow.AddMinutes(14));
        Assert.True(await db.Auditorias.AnyAsync(a => a.Accion == AccionAuditoria.Bloqueo && a.NombreUsuario == usuario));
    }

    [Theory]
    [InlineData(UsuariosPrueba.Pendiente)]
    [InlineData(UsuariosPrueba.Inactivo)]
    public async Task HU16_CA2_CuentaPendienteOInactivaNoIngresaYSeLeIndica(string usuario)
    {
        using var navegador = new Navegador(bd);

        var respuesta = await navegador.IniciarSesionAsync(usuario, UsuariosPrueba.Clave);

        Assert.Equal("/Cuenta/NoHabilitada", respuesta.Ruta());
        Assert.Contains("no está habilitada", (await Navegador.DocumentoAsync(respuesta)).Body!.TextContent);
        var panel = await navegador.GetAsync("/");
        Assert.StartsWith("/Cuenta/IniciarSesion", panel.Ruta());
    }

    [Fact]
    public async Task HU15_CA2_UsuarioSinPerfilNoPuedeVerElPanel()
    {
        var usuario = await UsuariosPrueba.CrearTemporalAsync(bd, Perfiles.Consulta);
        await using (var db = bd.CrearContexto())
        {
            var id = await db.Users.Where(u => u.UserName == usuario).Select(u => u.Id).SingleAsync();
            await db.UserRoles.Where(r => r.UserId == id).ExecuteDeleteAsync();
        }

        using var navegador = await Navegador.ConSesionAsync(bd, usuario);
        var respuesta = await navegador.GetAsync("/");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("/Cuenta/AccesoDenegado", respuesta.Ruta());
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Reportes/Stock")]
    [InlineData("/Reportes/Cargas")]
    [InlineData("/Cargas")]
    public async Task UsuarioAnonimoEsRedirigidoAlInicioDeSesion(string url)
    {
        using var navegador = new Navegador(bd, seguirRedirecciones: false);

        var respuesta = await navegador.GetAsync(url);

        Assert.True(respuesta.EsRedireccionA("https://localhost/Cuenta/IniciarSesion") || respuesta.EsRedireccionA("/Cuenta/IniciarSesion"),
            $"{url} respondió {respuesta.StatusCode} hacia {respuesta.Headers.Location}");
    }

    [Fact]
    public async Task PostSinTokenAntifalsificacionDevuelve400()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await navegador.PostSinTokenAsync("/Cuenta/CerrarSesion");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task HU16_CA4_LaClaveTemporalDebeCambiarseAntesDeContinuar()
    {
        using var navegador = new Navegador(bd);

        var inicio = await navegador.IniciarSesionAsync(UsuariosPrueba.CambioClave, UsuariosPrueba.Clave);
        Assert.Equal("/Cuenta/CambiarClave", inicio.Ruta());
        Assert.Equal("/Cuenta/CambiarClave", (await navegador.GetAsync("/Reportes/Stock")).Ruta());

        var nueva = "Nueva-Clave-2026!";
        var cambio = await navegador.EnviarAsync("/Cuenta/CambiarClave", "/Cuenta/CambiarClave", new Dictionary<string, string>
        {
            ["ClaveActual"] = UsuariosPrueba.Clave, ["ClaveNueva"] = nueva, ["Confirmacion"] = nueva
        });

        Assert.Equal("/", cambio.Ruta());
        Assert.Equal(HttpStatusCode.OK, (await navegador.GetAsync("/Reportes/Stock")).StatusCode);
        await using var db = bd.CrearContexto();
        Assert.False((await db.Users.SingleAsync(u => u.UserName == UsuariosPrueba.CambioClave)).DebeCambiarClave);
        Assert.True(await db.Auditorias.AnyAsync(a => a.Entidad == "usuario" && a.Accion == AccionAuditoria.Modificar
                                                      && a.ValoresNuevos!.Contains("(cambiada)") && !a.ValoresNuevos.Contains("AQAAAA")));
    }

    [Fact]
    public async Task LaPoliticaDeContrasenasRechazaClavesDebiles()
    {
        var usuario = await UsuariosPrueba.CrearTemporalAsync(bd, Perfiles.Consulta);
        using var navegador = await Navegador.ConSesionAsync(bd, usuario);

        var respuesta = await navegador.EnviarAsync("/Cuenta/CambiarClave", "/Cuenta/CambiarClave", new Dictionary<string, string>
        {
            ["ClaveActual"] = UsuariosPrueba.Clave, ["ClaveNueva"] = "corta1", ["Confirmacion"] = "corta1"
        });

        var texto = (await Navegador.DocumentoAsync(respuesta)).Body!.TextContent;
        Assert.Contains("al menos 10 caracteres", texto);
        Assert.Contains("mayúscula", texto);
    }

    [Theory]
    [InlineData(UsuariosPrueba.Consulta, "/Cargas")]
    [InlineData(UsuariosPrueba.Consulta, "/Reportes/Cargas")]
    [InlineData(UsuariosPrueba.Ventas, "/Reportes/Cargas")]
    [InlineData(UsuariosPrueba.Compras, "/Cargas")]
    public async Task PerfilSinPermisoRecibe403AunqueEscribaLaDireccion(string usuario, string url)
    {
        using var navegador = await Navegador.ConSesionAsync(bd, usuario);

        var respuesta = await navegador.GetAsync(url);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task LasRespuestasIncluyenLasCabecerasDeSeguridad()
    {
        using var navegador = new Navegador(bd);

        var respuesta = await navegador.GetAsync("/Cuenta/IniciarSesion");

        Assert.Equal(CabecerasSeguridadMiddleware.Csp, respuesta.Headers.GetValues("Content-Security-Policy").Single());
        Assert.DoesNotContain("unsafe-inline", CabecerasSeguridadMiddleware.Csp);
        Assert.Contains("frame-ancestors 'none'", CabecerasSeguridadMiddleware.Csp);
        Assert.Equal("nosniff", respuesta.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True(respuesta.Headers.Contains("Referrer-Policy"));
        var cookie = respuesta.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("SBI.Antifalsificacion", StringComparison.Ordinal));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LasPaginasNoTienenScriptsNiEstilosEnLinea()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);

        foreach (var url in new[] { "/", "/Reportes", "/Reportes/Stock", "/Reportes/Cargas", "/Cargas", "/Cuenta/CambiarClave" })
        {
            var (_, documento) = await navegador.PaginaAsync(url);
            Assert.Empty(documento.QuerySelectorAll("[style]"));
            Assert.Empty(documento.QuerySelectorAll("style"));
            Assert.All(documento.QuerySelectorAll("script"), s => Assert.False(string.IsNullOrEmpty(s.GetAttribute("src")), $"Script en línea en {url}"));
        }
    }

    [Fact]
    public async Task LaCookieDeSesionEsHttpOnlySeguraYSameSiteLax()
    {
        using var navegador = new Navegador(bd, seguirRedirecciones: false);

        var respuesta = await navegador.IniciarSesionAsync(UsuariosPrueba.JefeAlmacen, UsuariosPrueba.Clave);

        var cookie = respuesta.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("SBI.Sesion", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PaginaInexistenteMuestraElError404Propio()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (respuesta, documento) = await navegador.PaginaAsync("/Reportes/Stock/Producto/999999");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Contains("Página no encontrada", documento.Body!.TextContent);
    }
}
