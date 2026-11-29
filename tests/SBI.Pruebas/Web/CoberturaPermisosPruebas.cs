using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SBI.Dominio.Reportes;
using SBI.Dominio.Seguridad;
using SBI.Pruebas.Infraestructura;
using SBI.Web.Seguridad;

namespace SBI.Pruebas.Web;

/// <summary>
/// Pruebas guiadas por datos sobre toda la aplicación (Fase 5): cada acción protegida devuelve 403 a un perfil
/// sin el permiso, aunque escriba la dirección (HU17 CA5, HU20), y cada reporte activo muestra los
/// indicadores arriba con cada perfil que tiene acceso (RNF11).
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Seguridad)]
public class CoberturaPermisosPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    public Task InitializeAsync() => UsuariosPrueba.AsegurarAsync(bd);

    public Task DisposeAsync() => Task.CompletedTask;

    private sealed record AccionProtegida(string Nombre, string Metodo, string Ruta, IReadOnlyList<string> Permisos);

    /// <summary>Permisos vigentes de cada perfil según la matriz guardada en la base.</summary>
    private async Task<Dictionary<string, HashSet<string>>> PermisosPorPerfilAsync()
    {
        await using var db = bd.CrearContexto();
        var filas = await db.RoleClaims.Where(c => c.ClaimType == Permisos.TipoClaim)
            .Join(db.Roles, c => c.RoleId, r => r.Id, (c, r) => new { Perfil = r.Name!, Permiso = c.ClaimValue! })
            .ToListAsync();
        return UsuariosPrueba.PorPerfil.Keys.ToDictionary(p => p, p => filas.Where(f => f.Perfil == p).Select(f => f.Permiso).ToHashSet());
    }

    /// <summary>Todas las acciones con [RequierePermiso] de la aplicación, con su ruta y su método HTTP.</summary>
    private List<AccionProtegida> AccionesProtegidas()
    {
        // Crear un cliente arranca la aplicación de pruebas si todavía no estaba en marcha.
        using var arranque = new Navegador(bd);
        var fuente = bd.Fabrica.Services.GetRequiredService<EndpointDataSource>();
        var enlaces = bd.Fabrica.Services.GetRequiredService<LinkGenerator>();
        var acciones = new List<AccionProtegida>();
        foreach (var endpoint in fuente.Endpoints.OfType<RouteEndpoint>())
        {
            var descriptor = endpoint.Metadata.GetMetadata<ControllerActionDescriptor>();
            var permisos = endpoint.Metadata.OfType<RequierePermisoAttribute>().Select(a => a.Permiso).Distinct().ToList();
            if (descriptor is null || permisos.Count == 0)
            {
                continue;
            }

            var valores = new RouteValueDictionary(descriptor.RouteValues.Where(v => v.Value is not null).ToDictionary(v => v.Key, v => (object?)v.Value))
            {
                ["id"] = 1
            };
            var ruta = enlaces.GetPathByRouteValues(routeName: null, values: valores)
                       ?? throw new InvalidOperationException($"No se pudo armar la ruta de {descriptor.DisplayName}.");
            var metodo = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.FirstOrDefault() ?? HttpMethods.Get;
            var nombre = $"{metodo} {descriptor.ControllerName}.{descriptor.ActionName}";
            if (acciones.All(a => a.Nombre != nombre))
            {
                acciones.Add(new AccionProtegida(nombre, metodo, ruta, permisos));
            }
        }

        return acciones;
    }

    [Fact]
    public async Task CadaAccionProtegidaDevuelve403AUnPerfilSinPermisoAunqueEscribaLaDireccion()
    {
        var permisosPorPerfil = await PermisosPorPerfilAsync();
        var acciones = AccionesProtegidas();
        var navegadores = new Dictionary<string, Navegador>();
        var fallas = new List<string>();
        var probadas = 0;
        try
        {
            foreach (var accion in acciones)
            {
                // El perfil con menos permisos al que le falte al menos uno de los que exige la acción.
                var perfil = permisosPorPerfil.Where(p => accion.Permisos.Any(x => !p.Value.Contains(x))).OrderBy(p => p.Value.Count).Select(p => p.Key).FirstOrDefault();
                if (perfil is null)
                {
                    continue;
                }

                var usuario = UsuariosPrueba.PorPerfil[perfil];
                if (!navegadores.TryGetValue(usuario, out var navegador))
                {
                    navegador = await Navegador.ConSesionAsync(bd, usuario);
                    navegadores[usuario] = navegador;
                }

                var respuesta = accion.Metodo == HttpMethods.Get
                    ? await navegador.GetAsync(accion.Ruta)
                    : await navegador.EnviarAsync("/Cuenta/CambiarClave", accion.Ruta, new Dictionary<string, string> { ["id"] = "1" });
                probadas++;
                if (respuesta.StatusCode != HttpStatusCode.Forbidden)
                {
                    fallas.Add($"{accion.Nombre} ({accion.Ruta}) con {perfil}: {(int)respuesta.StatusCode}");
                }
            }
        }
        finally
        {
            foreach (var n in navegadores.Values)
            {
                n.Dispose();
            }
        }

        Assert.True(probadas >= 60, $"Solo se probaron {probadas} acciones protegidas.");
        Assert.True(fallas.Count == 0, "Acciones sin 403:\n" + string.Join("\n", fallas));
    }

    [Fact]
    public void TodasLasAccionesDeLosControladoresDeDatosExigenUnPermiso()
    {
        var fuente = bd.Fabrica.Services.GetRequiredService<EndpointDataSource>();
        var libres = fuente.Endpoints.OfType<RouteEndpoint>()
            .Select(e => (Endpoint: e, Descriptor: e.Metadata.GetMetadata<ControllerActionDescriptor>()))
            .Where(x => x.Descriptor is not null && x.Descriptor.ControllerName is not ("Cuenta" or "Error"))
            .Where(x => !x.Endpoint.Metadata.OfType<RequierePermisoAttribute>().Any())
            .Select(x => $"{x.Descriptor!.ControllerName}.{x.Descriptor.ActionName}")
            .Distinct()
            .ToList();

        // El centro de reportes filtra por permisos, pero cualquier usuario autenticado puede abrirlo.
        Assert.Equal(["Reportes.Index"], libres);
    }

    [Fact]
    public async Task RNF11_ElPanelYCadaReporteActivoMuestranLosIndicadoresArribaConCadaPerfilQueTieneAcceso()
    {
        var permisosPorPerfil = await PermisosPorPerfilAsync();
        var fallas = new List<string>();
        var probadas = 0;
        foreach (var (perfil, permisos) in permisosPorPerfil)
        {
            using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.PorPerfil[perfil]);
            var pantallas = CatalogoReportes.Todos.Where(r => r.Activo && permisos.Contains(r.Permiso)).Select(r => (r.Codigo, r.Ruta)).ToList();
            if (permisos.Contains(Permisos.PanelVer))
            {
                pantallas.Insert(0, (CatalogoReportes.CodigoPanel, "/"));
            }

            foreach (var reporte in pantallas)
            {
                var (respuesta, documento) = await navegador.PaginaAsync(reporte.Ruta);
                probadas++;
                try
                {
                    Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
                    Navegador.VerificarOrdenIndicadores(documento);
                    Assert.NotEmpty(documento.QuerySelectorAll("#indicadores [data-indicador]"));
                }
                catch (Exception ex) when (ex is Xunit.Sdk.XunitException)
                {
                    fallas.Add($"{reporte.Codigo} con {perfil}: {ex.Message}");
                }
            }
        }

        // 12 reportes activos (Administrador 12, Jefe 10, Compras 7, Ventas 3, Gerencia 11 y Consulta 2) más el panel en los 6 perfiles.
        Assert.Equal(51, probadas);
        Assert.True(fallas.Count == 0, string.Join("\n", fallas));
    }
}
