using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Identidad;
using SBI.Infraestructura.Seguridad;

namespace SBI.Web.Seguridad;

/// <summary>Solo un usuario «Activo» puede iniciar sesión (HU16 CA2): pendiente, rechazado o inactivo, nunca.</summary>
public sealed class ConfirmacionUsuarioActivo : IUserConfirmation<Usuario>
{
    public Task<bool> IsConfirmedAsync(UserManager<Usuario> manager, Usuario user) => Task.FromResult(user.Estado == EstadoUsuario.Activo);
}

/// <summary>Claims propios: nombre completo para el encabezado y la marca de cambio de clave obligatorio.</summary>
public sealed class FabricaClaimsUsuario(UserManager<Usuario> usuarios, RoleManager<Rol> roles, IOptions<IdentityOptions> opciones)
    : UserClaimsPrincipalFactory<Usuario, Rol>(usuarios, roles, opciones)
{
    public const string NombreCompleto = "sbi:nombre";
    public const string DebeCambiarClave = "sbi:debe_cambiar_clave";

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Usuario user)
    {
        var identidad = await base.GenerateClaimsAsync(user);
        identidad.AddClaim(new Claim(NombreCompleto, user.NombreCompleto));
        if (user.DebeCambiarClave)
        {
            identidad.AddClaim(new Claim(DebeCambiarClave, "1"));
        }

        return identidad;
    }
}

/// <summary>Usuario de la solicitud web para la auditoría.</summary>
public sealed class UsuarioActualWeb(IHttpContextAccessor accesor) : IUsuarioActual
{
    private ClaimsPrincipal? Principal => accesor.HttpContext?.User;

    public int? Id => int.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    /// <summary>Fuera de una solicitud (inicializador, tareas internas) es «sistema»; sin sesión, «anónimo».</summary>
    public string? Nombre => accesor.HttpContext is null ? "sistema"
        : Principal?.Identity?.IsAuthenticated == true ? Principal.Identity.Name : "anónimo";

    public string? DireccionIp => accesor.HttpContext?.Connection.RemoteIpAddress?.ToString();
}

public static class ExtensionesUsuario
{
    public static string NombreCompleto(this ClaimsPrincipal usuario) =>
        usuario.FindFirstValue(FabricaClaimsUsuario.NombreCompleto) ?? usuario.Identity?.Name ?? string.Empty;

    public static string Perfil(this ClaimsPrincipal usuario) =>
        string.Join(", ", usuario.FindAll(ClaimTypes.Role).Select(c => c.Value));

    public static int? Id(this ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
