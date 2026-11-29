using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using SBI.Infraestructura;
using SBI.Infraestructura.Identidad;
using SBI.Infraestructura.Seguridad;
using SBI.Web.Seguridad;
using SBI.Web.Servicios;

var builder = WebApplication.CreateBuilder(args);
var servicios = builder.Services;

// ------------------------------------------------------------------ datos e identidad
servicios.AddHttpContextAccessor();
servicios.AddScoped<IUsuarioActual, UsuarioActualWeb>();
servicios.AgregarDatosSbi();
servicios.AgregarIdentidadSbi()
    .AddSignInManager()
    .AddClaimsPrincipalFactory<FabricaClaimsUsuario>();
servicios.Configure<IdentityOptions>(o => o.SignIn.RequireConfirmedAccount = true);
servicios.AddTransient<IUserConfirmation<Usuario>, ConfirmacionUsuarioActivo>();
servicios.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
// Cookies solo por HTTPS (por defecto). Seguridad:CookieSegura=false solo para pruebas locales por HTTP.
var politicaCookie = builder.Configuration.GetValue("Seguridad:CookieSegura", true) ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
servicios.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "SBI.Sesion";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = politicaCookie;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
    o.LoginPath = "/Cuenta/IniciarSesion";
    o.LogoutPath = "/Cuenta/CerrarSesion";
    o.AccessDeniedPath = "/Cuenta/AccesoDenegado";
});
// Un cambio de perfil o de estado renueva el sello de seguridad: las sesiones abiertas se cierran en un minuto.
servicios.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));
servicios.AddAntiforgery(o =>
{
    o.Cookie.Name = "SBI.Antifalsificacion";
    o.Cookie.SecurePolicy = politicaCookie;
});

// ------------------------------------------------------------------ autorización por permisos
servicios.AddSingleton<IAuthorizationPolicyProvider, ProveedorPoliticasPermiso>();
servicios.AddScoped<IAuthorizationHandler, ManejadorPermiso>();
servicios.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
servicios.AddScoped<PermisosUsuario>();
servicios.AddScoped<IndicadorServicio>();

// ------------------------------------------------------------------ MVC
servicios.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    o.Filters.Add<ExigirCambioClaveFiltro>();

    // Mensajes en español cuando un valor no se puede leer (por ejemplo, letras en un campo numérico).
    var mensajes = o.ModelBindingMessageProvider;
    mensajes.SetAttemptedValueIsInvalidAccessor((valor, _) => $"El valor «{valor}» no es válido.");
    mensajes.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"El valor «{valor}» no es válido.");
    mensajes.SetValueIsInvalidAccessor(valor => $"El valor «{valor}» no es válido.");
    mensajes.SetUnknownValueIsInvalidAccessor(_ => "El valor indicado no es válido.");
    mensajes.SetNonPropertyUnknownValueIsInvalidAccessor(() => "El valor indicado no es válido.");
    mensajes.SetValueMustBeANumberAccessor(_ => "Escribe un número.");
    mensajes.SetNonPropertyValueMustBeANumberAccessor(() => "Escribe un número.");
    mensajes.SetValueMustNotBeNullAccessor(_ => "Este dato es obligatorio.");
    mensajes.SetMissingBindRequiredValueAccessor(_ => "Este dato es obligatorio.");
    mensajes.SetMissingKeyOrValueAccessor(() => "Este dato es obligatorio.");
    mensajes.SetMissingRequestBodyRequiredValueAccessor(() => "La solicitud no tiene datos.");
});

// Limitación de solicitudes en inicio de sesión y registro (por dirección IP; Seguridad:InicioSesionPorMinuto).
servicios.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(Limites.InicioSesion, contexto => RateLimitPartition.GetFixedWindowLimiter(
        contexto.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = contexto.RequestServices.GetRequiredService<IConfiguration>().GetValue("Seguridad:InicioSesionPorMinuto", 10),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

var cultura = new CultureInfo("es-PE");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

var app = builder.Build();

// Migraciones (solo si la configuración lo permite, DD37) y datos iniciales idempotentes.
await app.Services.InicializarBaseDatosAsync(app.Configuration.GetValue<bool>("BaseDatos:AplicarMigracionesAlIniciar"));

// dotnet run --project src/SBI.Web -- --sembrar-demo: usuarios de demostración por perfil, solo en desarrollo.
if (args.Contains("--sembrar-demo"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.Error.WriteLine("Los usuarios de demostración solo se crean en el entorno de desarrollo.");
        return 2;
    }

    foreach (var creado in await SBI.Infraestructura.Datos.SembradorDemo.EjecutarAsync(app.Services))
    {
        Console.WriteLine($"Usuario de demostración listo: {creado}");
    }

    return 0;
}

// dotnet run --project src/SBI.Web -- --restablecer-admin: si se perdió la clave de «admin», le asigna como temporal
// la de Semilla:ClaveAdministrador (user-secrets), la reactiva y la desbloquea. Solo en desarrollo.
if (args.Contains("--restablecer-admin"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.Error.WriteLine("La cuenta admin solo se restablece desde la consola en el entorno de desarrollo.");
        return 2;
    }

    try
    {
        await using var alcance = app.Services.CreateAsyncScope();
        await alcance.ServiceProvider.GetRequiredService<SBI.Infraestructura.Datos.InicializadorDatos>().RestablecerAdministradorAsync();
    }
    catch (Exception ex) when (ex is SBI.Infraestructura.Datos.ConfiguracionFaltanteException or InvalidOperationException)
    {
        Console.Error.WriteLine(ex.Message);
        return 2;
    }

    Console.WriteLine("Cuenta «admin» restablecida: activa, desbloqueada y con la clave de Semilla:ClaveAdministrador, que deberá cambiar al ingresar.");
    return 0;
}

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error/500");
    app.UseHsts();
}

app.UseMiddleware<CabecerasSeguridadMiddleware>();
app.UseStatusCodePagesWithReExecute("/Error/{0}");
app.UseHttpsRedirection();
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultura),
    SupportedCultures = [cultura],
    SupportedUICultures = [cultura]
});
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();

// Verificación de salud para monitoreo y pruebas de humo.
app.MapGet("/salud", () => Results.Text("Saludable", "text/plain; charset=utf-8")).AllowAnonymous();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Inicio}/{action=Index}/{id?}")
    .WithStaticAssets();

await app.RunAsync();
return 0;

/// <summary>Punto de entrada; parcial y público para las pruebas de integración.</summary>
public partial class Program;
