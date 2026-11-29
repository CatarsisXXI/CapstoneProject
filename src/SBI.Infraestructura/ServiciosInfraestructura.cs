using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SBI.Infraestructura.Cargas;
using SBI.Infraestructura.Consultas;
using SBI.Infraestructura.Datos;
using SBI.Infraestructura.Identidad;
using SBI.Infraestructura.Seguridad;
using SBI.Infraestructura.Trazabilidad;

namespace SBI.Infraestructura;

/// <summary>Registro de los servicios de infraestructura en el contenedor de dependencias.</summary>
public static class ServiciosInfraestructura
{
    public const string NombreConexion = "Sbi";

    /// <summary>Registra el contexto; la cadena se lee al crear el contexto, con toda la configuración ya cargada.</summary>
    public static IServiceCollection AgregarDatosSbi(this IServiceCollection servicios)
    {
        servicios.TryAddScoped<IUsuarioActual, UsuarioSistema>();
        servicios.AddScoped<AuditoriaInterceptor>();
        servicios.AddDbContext<SbiDbContext>((proveedor, opciones) => opciones
            .UseSqlServer(CadenaConexion(proveedor.GetRequiredService<IConfiguration>()), sql => sql.CommandTimeout(300))
            .AddInterceptors(proveedor.GetRequiredService<AuditoriaInterceptor>()));
        servicios.AddScoped<InicializadorDatos>();
        servicios.AddScoped<AuditoriaServicio>();
        servicios.AddScoped<CargaServicio>();
        servicios.AddScoped<StockConsultaServicio>();
        servicios.AddScoped<ReportesOperativosServicio>();
        servicios.AddScoped<AnalisisInventarioServicio>();
        servicios.AddScoped<QuiebresServicio>();
        servicios.AddScoped<AuditoriaConsultaServicio>();
        servicios.AddScoped<Conteos.ConteoServicio>();
        servicios.AddScoped<CargaConsultaServicio>();
        servicios.AddScoped<ReporteServicio>();
        servicios.AddScoped<ParametroServicio>();
        servicios.AddScoped<OpcionesFiltroServicio>();
        servicios.AddScoped<Administracion.UsuarioServicio>();
        servicios.AddScoped<Administracion.MatrizPermisosServicio>();
        servicios.AddScoped<Administracion.ParametroAdminServicio>();
        servicios.AddScoped<Mantenimiento.CatalogoServicio>();
        servicios.AddScoped<Mantenimiento.ProductoServicio>();
        servicios.AddScoped<Mantenimiento.LoteServicio>();
        servicios.AddMemoryCache();
        servicios.TryAddSingleton<IPermisoServicio, PermisoServicio>();
        return servicios;
    }

    public static string CadenaConexion(IConfiguration configuracion) =>
        configuracion.GetConnectionString(NombreConexion) is { Length: > 0 } cadena
            ? cadena
            : throw new ConfiguracionFaltanteException(
                "Falta la cadena ConnectionStrings:Sbi. Configúrala en otra terminal con: " +
                "dotnet user-secrets set 'ConnectionStrings:Sbi' 'Server=...;Database=PharmaElite_SBI;Trusted_Connection=True;TrustServerCertificate=True' --project src/SBI.Web");

    /// <summary>Identity con la política de contraseñas y bloqueo de la aplicación (Fase 4 completa el inicio de sesión).</summary>
    public static IdentityBuilder AgregarIdentidadSbi(this IServiceCollection servicios) =>
        servicios.AddIdentityCore<Usuario>(opciones =>
            {
                opciones.Password.RequiredLength = 10;
                opciones.Password.RequireUppercase = true;
                opciones.Password.RequireLowercase = true;
                opciones.Password.RequireDigit = true;
                opciones.Password.RequireNonAlphanumeric = true;
                opciones.Lockout.MaxFailedAccessAttempts = 5;
                opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                opciones.Lockout.AllowedForNewUsers = true;
                opciones.User.RequireUniqueEmail = true;
            })
            .AddRoles<Rol>()
            .AddErrorDescriber<ErroresIdentidad>()
            .AddEntityFrameworkStores<SbiDbContext>()
            .AddDefaultTokenProviders();

    /// <summary>Aplica las migraciones pendientes (si se indica) y ejecuta el inicializador de datos.</summary>
    public static async Task InicializarBaseDatosAsync(this IServiceProvider proveedor, bool aplicarMigraciones, CancellationToken ct = default)
    {
        await using var alcance = proveedor.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<SbiDbContext>();
        if (aplicarMigraciones)
        {
            await db.Database.MigrateAsync(ct);
        }
        else if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
        {
            throw new ConfiguracionFaltanteException(
                "La base PharmaElite_SBI tiene migraciones pendientes. Ejecuta: dotnet ef database update -p src/SBI.Infraestructura -s src/SBI.Web");
        }

        await alcance.ServiceProvider.GetRequiredService<InicializadorDatos>().EjecutarAsync(ct);
    }
}
