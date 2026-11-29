using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Administracion;
using SBI.Infraestructura.Datos;
using SBI.Pruebas.Infraestructura;

namespace SBI.Pruebas.Web;

/// <summary>Registro y aprobación de usuarios (HU16), perfiles (HU15), matriz de permisos (HU20) y parámetros.</summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Funcional)]
public class AdministracionPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    public Task InitializeAsync() => UsuariosPrueba.AsegurarAsync(bd);

    public Task DisposeAsync() => Task.CompletedTask;

    private static string Nuevo() => $"n.{Guid.NewGuid():N}"[..12];

    private async Task<int> IdAsync(string usuario)
    {
        await using var db = bd.CrearContexto();
        return await db.Users.Where(u => u.UserName == usuario).Select(u => u.Id).SingleAsync();
    }

    private async Task<HttpResponseMessage> SolicitarCuentaAsync(Navegador navegador, string usuario, string? correo = null) =>
        await navegador.EnviarAsync("/Cuenta/Registrarse", "/Cuenta/Registrarse", new Dictionary<string, string>
        {
            ["Usuario"] = usuario, ["NombreCompleto"] = $"Colaborador {usuario}", ["Correo"] = correo ?? $"{usuario}@pruebas.local",
            ["Area"] = "Ventas", ["Cargo"] = "Asistente", ["Motivo"] = "Necesito consultar la disponibilidad",
            ["Clave"] = UsuariosPrueba.Clave, ["Confirmacion"] = UsuariosPrueba.Clave
        });

    // ------------------------------------------------------------------ HU16

    [Fact]
    public async Task HU16_CA1_LaSolicitudQuedaPendienteYSeLeInforma()
    {
        var usuario = Nuevo();
        using var anonimo = new Navegador(bd);

        var respuesta = await SolicitarCuentaAsync(anonimo, usuario);

        Assert.Equal("/Cuenta/SolicitudEnviada", respuesta.Ruta());
        Assert.Contains("pendiente", (await Navegador.DocumentoAsync(respuesta)).Body!.TextContent);
        await using var db = bd.CrearContexto();
        var guardado = await db.Users.SingleAsync(u => u.UserName == usuario);
        Assert.Equal(EstadoUsuario.Pendiente, guardado.Estado);
        Assert.False(await db.UserRoles.AnyAsync(r => r.UserId == guardado.Id));
        Assert.Equal("Necesito consultar la disponibilidad", guardado.MotivoSolicitud);
    }

    [Fact]
    public async Task HU16_CA2_UnaCuentaRechazadaNoPuedeIngresar()
    {
        var usuario = Nuevo();
        using var anonimo = new Navegador(bd);
        await SolicitarCuentaAsync(anonimo, usuario);
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);

        await admin.EnviarAsync("/Admin/Usuarios/Solicitudes", $"/Admin/Usuarios/Rechazar/{await IdAsync(usuario)}",
            new Dictionary<string, string> { ["motivo"] = "No pertenece al área" });
        var intento = await anonimo.IniciarSesionAsync(usuario, UsuariosPrueba.Clave);

        Assert.Equal("/Cuenta/NoHabilitada", intento.Ruta());
        await using var db = bd.CrearContexto();
        Assert.Equal(EstadoUsuario.Rechazado, (await db.Users.SingleAsync(u => u.UserName == usuario)).Estado);
    }

    [Fact]
    public async Task HU16_CA3_AlAprobarConUnPerfilElColaboradorIngresaConSusPermisos()
    {
        var usuario = Nuevo();
        using var anonimo = new Navegador(bd);
        await SolicitarCuentaAsync(anonimo, usuario);
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);
        var (_, solicitudes) = await admin.PaginaAsync("/Admin/Usuarios/Solicitudes");
        Assert.NotNull(solicitudes.QuerySelector($"[data-solicitud='{usuario}']"));

        var aprobacion = await admin.EnviarAsync("/Admin/Usuarios/Solicitudes", $"/Admin/Usuarios/Aprobar/{await IdAsync(usuario)}",
            new Dictionary<string, string> { ["perfil"] = Perfiles.ResponsableVentas });
        Assert.Contains("Se aprobó", (await Navegador.DocumentoAsync(aprobacion)).Body!.TextContent);

        using var colaborador = await Navegador.ConSesionAsync(bd, usuario);
        Assert.Equal(HttpStatusCode.OK, (await colaborador.GetAsync("/Reportes/Stock")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await colaborador.GetAsync("/Cargas")).StatusCode);
        await using var db = bd.CrearContexto();
        var guardado = await db.Users.SingleAsync(u => u.UserName == usuario);
        Assert.Equal(EstadoUsuario.Activo, guardado.Estado);
        Assert.Equal(await IdAsync(UsuariosPrueba.Administrador), guardado.IdAprobadoPor);
        Assert.True(await db.Auditorias.AnyAsync(a => a.Entidad == "usuario" && a.IdRegistro == guardado.Id.ToString() && a.Accion == AccionAuditoria.Aprobar));
    }

    [Fact]
    public async Task HU16_CA4_ElAltaDirectaQuedaActivaYExigeCambiarLaClaveTemporal()
    {
        var usuario = Nuevo();
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);

        var alta = await admin.EnviarAsync("/Admin/Usuarios/Crear", "/Admin/Usuarios/Crear", new Dictionary<string, string>
        {
            ["Usuario"] = usuario, ["NombreCompleto"] = "Alta directa", ["Correo"] = $"{usuario}@pruebas.local",
            ["Perfil"] = Perfiles.JefeAlmacen, ["Clave"] = UsuariosPrueba.Clave
        });

        Assert.Equal("/Admin/Usuarios", alta.Ruta());
        using var nuevo = new Navegador(bd);
        var ingreso = await nuevo.IniciarSesionAsync(usuario, UsuariosPrueba.Clave);
        Assert.Equal("/Cuenta/CambiarClave", ingreso.Ruta());
        await using var db = bd.CrearContexto();
        var guardado = await db.Users.SingleAsync(u => u.UserName == usuario);
        Assert.Equal(EstadoUsuario.Activo, guardado.Estado);
        Assert.True(guardado.DebeCambiarClave);
    }

    [Fact]
    public async Task HU16_CA5_UnUsuarioOCorreoRepetidoSeRechazaConUnMensajeClaro()
    {
        using var anonimo = new Navegador(bd);

        var mismoUsuario = await SolicitarCuentaAsync(anonimo, UsuariosPrueba.Consulta, $"{Nuevo()}@pruebas.local");
        var mismoCorreo = await SolicitarCuentaAsync(anonimo, Nuevo(), $"{UsuariosPrueba.Consulta}@pruebas.local");

        Assert.Equal("/Cuenta/Registrarse", mismoUsuario.Ruta());
        Assert.Contains($"El nombre de usuario «{UsuariosPrueba.Consulta}» ya está registrado.", (await Navegador.DocumentoAsync(mismoUsuario)).Body!.TextContent);
        Assert.Contains("ya está registrado", (await Navegador.DocumentoAsync(mismoCorreo)).QuerySelector("[data-valmsg-for='Correo']")!.TextContent);
    }

    // ------------------------------------------------------------------ HU15

    [Fact]
    public async Task HU15_CA1_ElPerfilConsultaVeLosTablerosPeroNoModifica()
    {
        using var consulta = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Consulta);

        Assert.Equal(HttpStatusCode.OK, (await consulta.GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await consulta.GetAsync("/Reportes/Stock")).StatusCode);
        var importar = await consulta.SubirArchivoAsync("/Reportes/Stock", "/Cargas/Importar", "x.csv", "a;b"u8.ToArray());
        Assert.Equal(HttpStatusCode.Forbidden, importar.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await consulta.GetAsync("/Admin/Usuarios")).StatusCode);
    }

    [Fact]
    public async Task HU15_CA3_LaConfiguracionMuestraLosUsuariosConAccesoYSuPerfil()
    {
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);

        var (_, reporte) = await admin.PaginaAsync("/Reportes/Usuarios?estado=Activo");
        var (_, listado) = await admin.PaginaAsync("/Admin/Usuarios");

        var fila = reporte.QuerySelector($"tr[data-usuario='{UsuariosPrueba.Gerencia}']")!;
        Assert.Contains(Perfiles.GerenteOperaciones, fila.TextContent);
        Assert.Null(reporte.QuerySelector($"tr[data-usuario='{UsuariosPrueba.Pendiente}']"));
        Assert.NotNull(listado.QuerySelector($"tr[data-usuario='{UsuariosPrueba.Pendiente}']"));
        Navegador.VerificarOrdenIndicadores(reporte);
    }

    [Fact]
    public async Task UnCambioDePerfilRenuevaElSelloDeSeguridad()
    {
        var usuario = await UsuariosPrueba.CrearTemporalAsync(bd, Perfiles.Consulta);
        var id = await IdAsync(usuario);
        await using var antes = bd.CrearContexto();
        var sello = (await antes.Users.SingleAsync(u => u.Id == id)).SecurityStamp;
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);

        await admin.EnviarAsync($"/Admin/Usuarios/Editar/{id}", $"/Admin/Usuarios/Editar/{id}", new Dictionary<string, string>
        {
            ["NombreCompleto"] = "Cambio de perfil", ["Correo"] = $"{usuario}@pruebas.local", ["Perfil"] = Perfiles.ResponsableCompras, ["Estado"] = "Activo"
        });

        await using var db = bd.CrearContexto();
        Assert.NotEqual(sello, (await db.Users.SingleAsync(u => u.Id == id)).SecurityStamp);
        var perfil = await (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ur.UserId == id select r.Name).SingleAsync();
        Assert.Equal(Perfiles.ResponsableCompras, perfil);
    }

    [Fact]
    public async Task ElAdministradorNoPuedeDesactivarseNiQuedarSinAdministradores()
    {
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);
        var idPropio = await IdAsync(UsuariosPrueba.Administrador);

        var propio = await admin.EnviarAsync($"/Admin/Usuarios/Editar/{idPropio}", $"/Admin/Usuarios/Editar/{idPropio}", new Dictionary<string, string>
        {
            ["NombreCompleto"] = "Administrador", ["Correo"] = $"{UsuariosPrueba.Administrador}@pruebas.local", ["Perfil"] = Perfiles.Administrador, ["Estado"] = "Inactivo"
        });
        Assert.Contains("No puedes desactivar tu propia cuenta.", (await Navegador.DocumentoAsync(propio)).Body!.TextContent);

        await using var alcance = bd.Fabrica.Services.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<SbiDbContext>();
        var servicio = alcance.ServiceProvider.GetRequiredService<UsuarioServicio>();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        await db.Users.Where(u => u.UserName == InicializadorDatos.UsuarioAdministrador).ExecuteUpdateAsync(s => s.SetProperty(u => u.Estado, EstadoUsuario.Inactivo));
        var ultimo = await servicio.EditarAsync(idPropio, new DatosUsuario(null, "Administrador", $"{UsuariosPrueba.Administrador}@pruebas.local", null, null,
            Perfiles.Consulta, EstadoUsuario.Activo), idAdministrador: -1);
        var eliminar = await servicio.EliminarAsync(idPropio, idAdministrador: -1);

        Assert.False(ultimo.Exito);
        Assert.Contains("al menos un administrador activo", ultimo.Resumen);
        Assert.Contains("último administrador", eliminar.Resumen);
    }

    [Fact]
    public async Task DD18_UnaSolicitudSinIngresosSeEliminaYUnaCuentaUsadaSeDesactiva()
    {
        var pendiente = Nuevo();
        using var anonimo = new Navegador(bd);
        await SolicitarCuentaAsync(anonimo, pendiente);
        var usada = await UsuariosPrueba.CrearTemporalAsync(bd, Perfiles.Consulta);
        (await Navegador.ConSesionAsync(bd, usada)).Dispose();
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);

        await admin.EnviarAsync("/Admin/Usuarios", $"/Admin/Usuarios/Eliminar/{await IdAsync(pendiente)}");
        var desactivacion = await admin.EnviarAsync("/Admin/Usuarios", $"/Admin/Usuarios/Eliminar/{await IdAsync(usada)}");

        Assert.Contains("se desactivó en lugar de eliminarse", (await Navegador.DocumentoAsync(desactivacion)).Body!.TextContent);
        await using var db = bd.CrearContexto();
        Assert.False(await db.Users.AnyAsync(u => u.UserName == pendiente));
        Assert.Equal(EstadoUsuario.Inactivo, (await db.Users.SingleAsync(u => u.UserName == usada)).Estado);
        using var intento = new Navegador(bd);
        Assert.Equal("/Cuenta/NoHabilitada", (await intento.IniciarSesionAsync(usada, UsuariosPrueba.Clave)).Ruta());
    }

    [Fact]
    public async Task AlRestablecerLaClaveElUsuarioDebeCambiarlaYSeDesbloquea()
    {
        var usuario = await UsuariosPrueba.CrearTemporalAsync(bd, Perfiles.Consulta);
        var id = await IdAsync(usuario);
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);
        var temporal = "Temporal-2026-xY!";

        await admin.EnviarAsync($"/Admin/Usuarios/Editar/{id}", $"/Admin/Usuarios/RestablecerClave/{id}", new Dictionary<string, string> { ["clave"] = temporal });

        using var nuevo = new Navegador(bd);
        Assert.Equal("/Cuenta/CambiarClave", (await nuevo.IniciarSesionAsync(usuario, temporal)).Ruta());
    }

    // ------------------------------------------------------------------ HU20

    private static List<KeyValuePair<string, string>> CasillasMarcadas(AngleSharp.Dom.IDocument matriz) =>
        matriz.QuerySelectorAll("#matriz-permisos input[name^='permisos']")
            .Where(e => e.GetAttribute("type") == "hidden" || e.HasAttribute("checked") && !e.HasAttribute("disabled"))
            .Select(e => new KeyValuePair<string, string>(e.GetAttribute("name")!, e.GetAttribute("value")!))
            .ToList();

    [Fact]
    public async Task HU20_CA2_y_CA3_QuitarUnReporteDeniegaElAccesoDesdeLaSiguienteSolicitudYSeAudita()
    {
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);
        using var consulta = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Consulta);
        Assert.Equal(HttpStatusCode.OK, (await consulta.GetAsync("/Reportes/Stock")).StatusCode);

        var (_, matriz) = await admin.PaginaAsync("/Admin/Perfiles");
        var original = CasillasMarcadas(matriz);
        await using var db = bd.CrearContexto();
        var idConsulta = await db.Roles.Where(r => r.Name == Perfiles.Consulta).Select(r => r.Id).SingleAsync();
        var sinR01 = original.Where(c => !(c.Key == $"permisos[{idConsulta}]" && c.Value == "Reportes.R01.Ver")).ToList();
        try
        {
            var guardado = await admin.EnviarListaAsync("/Admin/Perfiles", "/Admin/Perfiles/Guardar", sinR01);

            Assert.Contains("Se guardó la matriz", (await Navegador.DocumentoAsync(guardado)).Body!.TextContent);
            Assert.Equal(HttpStatusCode.Forbidden, (await consulta.GetAsync("/Reportes/Stock")).StatusCode);
            var (_, centro) = await consulta.PaginaAsync("/Reportes");
            Assert.Null(centro.QuerySelector("[data-reporte='R01']"));
            var auditoria = await db.Auditorias.Where(a => a.Accion == AccionAuditoria.CambiarPermisos && a.IdRegistro == idConsulta.ToString())
                .OrderByDescending(a => a.Id).FirstAsync();
            Assert.Contains("Reportes.R01.Ver", auditoria.ValoresAnteriores);
        }
        finally
        {
            await admin.EnviarListaAsync("/Admin/Perfiles", "/Admin/Perfiles/Guardar", original);
        }

        Assert.Equal(HttpStatusCode.OK, (await consulta.GetAsync("/Reportes/Stock")).StatusCode);
    }

    [Fact]
    public async Task HU20_CA3_OtorgarUnReporteSeAplicaEnLaSiguienteSolicitudSinVolverAIniciarSesionYSeAudita()
    {
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);
        using var consulta = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Consulta);
        Assert.Equal(HttpStatusCode.Forbidden, (await consulta.GetAsync("/Reportes/Vencimientos")).StatusCode);

        var (_, matriz) = await admin.PaginaAsync("/Admin/Perfiles");
        var original = CasillasMarcadas(matriz);
        await using var db = bd.CrearContexto();
        var idConsulta = await db.Roles.Where(r => r.Name == Perfiles.Consulta).Select(r => r.Id).SingleAsync();
        var conR03 = original.Append(new KeyValuePair<string, string>($"permisos[{idConsulta}]", "Reportes.R03.Ver")).ToList();
        try
        {
            await admin.EnviarListaAsync("/Admin/Perfiles", "/Admin/Perfiles/Guardar", conR03);

            // La misma sesión, sin volver a ingresar: el permiso rige desde la siguiente solicitud.
            Assert.Equal(HttpStatusCode.OK, (await consulta.GetAsync("/Reportes/Vencimientos")).StatusCode);
            var (_, centro) = await consulta.PaginaAsync("/Reportes");
            Assert.NotNull(centro.QuerySelector("[data-reporte='R03']"));
            var auditoria = await db.Auditorias.Where(a => a.Accion == AccionAuditoria.CambiarPermisos && a.IdRegistro == idConsulta.ToString())
                .OrderByDescending(a => a.Id).FirstAsync();
            Assert.Contains("Reportes.R03.Ver", auditoria.ValoresNuevos);
            Assert.DoesNotContain("Reportes.R03.Ver", auditoria.ValoresAnteriores);
            Assert.Equal(UsuariosPrueba.Administrador, auditoria.NombreUsuario);
        }
        finally
        {
            await admin.EnviarListaAsync("/Admin/Perfiles", "/Admin/Perfiles/Guardar", original);
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await consulta.GetAsync("/Reportes/Vencimientos")).StatusCode);
    }

    [Fact]
    public async Task HU20_ElAdministradorConservaSiempreLaGestionDeUsuariosYPerfiles()
    {
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);
        var (_, matriz) = await admin.PaginaAsync("/Admin/Perfiles");
        var original = CasillasMarcadas(matriz);
        await using var db = bd.CrearContexto();
        var idAdmin = await db.Roles.Where(r => r.Name == Perfiles.Administrador).Select(r => r.Id).SingleAsync();
        try
        {
            await admin.EnviarListaAsync("/Admin/Perfiles", "/Admin/Perfiles/Guardar", original.Where(c => c.Key != $"permisos[{idAdmin}]"));

            var permisos = await db.RoleClaims.Where(c => c.RoleId == idAdmin && c.ClaimType == Permisos.TipoClaim).Select(c => c.ClaimValue!).ToListAsync();
            Assert.Equal(Permisos.ProtegidosAdministrador.Order(), permisos.Order());
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/Admin/Perfiles")).StatusCode);
        }
        finally
        {
            await admin.EnviarListaAsync("/Admin/Perfiles", "/Admin/Perfiles/Guardar", original);
        }
    }

    [Fact]
    public async Task HU20_ConLosCuatroSprintsTerminadosLaMatrizYaNoMarcaReportesPendientes()
    {
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);

        var (_, matriz) = await admin.PaginaAsync("/Admin/Perfiles");

        Assert.DoesNotContain("Sprint 4", matriz.QuerySelector("tr[data-permiso='Reportes.R12.Ver']")!.TextContent);
        Assert.Empty(matriz.QuerySelectorAll("tr[data-permiso] .est-inactivo"));
        Assert.DoesNotContain("Sprint 3", matriz.QuerySelector("tr[data-permiso='Reportes.R09.Ver']")!.TextContent);
        Assert.Equal(6, matriz.QuerySelectorAll("#matriz-permisos thead th").Length - 1);
        Assert.Equal(Permisos.Todos.Count, matriz.QuerySelectorAll("tr[data-permiso]").Length);
    }

    // ------------------------------------------------------------------ parámetros

    [Fact]
    public async Task LosParametrosSeValidanYSeGuardan()
    {
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);
        try
        {
            var invalido = await admin.EnviarAsync("/Admin/Parametros", "/Admin/Parametros/Guardar",
                new Dictionary<string, string> { ["valores[DiasAlertaVencimiento]"] = "abc" });
            Assert.Contains("número entero", (await Navegador.DocumentoAsync(invalido)).Body!.TextContent);

            await admin.EnviarAsync("/Admin/Parametros", "/Admin/Parametros/Guardar", new Dictionary<string, string> { ["valores[DiasAlertaVencimiento]"] = "45" });

            await using var db = bd.CrearContexto();
            var parametro = await db.Parametros.SingleAsync(p => p.Clave == "DiasAlertaVencimiento");
            Assert.Equal("45", parametro.Valor);
            Assert.Equal(UsuariosPrueba.Administrador, parametro.ModificadoPor);
        }
        finally
        {
            await admin.EnviarAsync("/Admin/Parametros", "/Admin/Parametros/Guardar", new Dictionary<string, string> { ["valores[DiasAlertaVencimiento]"] = "90" });
        }

        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        Assert.Equal(HttpStatusCode.Forbidden, (await jefe.GetAsync("/Admin/Parametros")).StatusCode);
    }
}
