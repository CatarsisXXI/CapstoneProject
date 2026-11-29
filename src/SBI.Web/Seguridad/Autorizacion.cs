using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Seguridad;

namespace SBI.Web.Seguridad;

/// <summary>Exige un permiso de la matriz (REQUISITOS §5.2) en el servidor: [RequierePermiso(Permisos.ProductosEditar)].</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequierePermisoAttribute(string permiso) : AuthorizeAttribute(Permisos.PrefijoPolitica + permiso)
{
    public string Permiso { get; } = permiso;
}

public sealed record PermisoRequisito(string Permiso) : IAuthorizationRequirement;

/// <summary>Crea al vuelo la política «Permiso:&lt;código&gt;» para cualquier código de permiso.</summary>
public sealed class ProveedorPoliticasPermiso(IOptions<AuthorizationOptions> opciones) : DefaultAuthorizationPolicyProvider(opciones)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(Permisos.PrefijoPolitica, StringComparison.Ordinal))
        {
            return new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermisoRequisito(policyName[Permisos.PrefijoPolitica.Length..]))
                .Build();
        }

        return await base.GetPolicyAsync(policyName);
    }
}

/// <summary>Concede el requisito si alguno de los perfiles del usuario tiene el permiso (caché de 60 s, HU20 CA3).</summary>
public sealed class ManejadorPermiso(IPermisoServicio permisos) : AuthorizationHandler<PermisoRequisito>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermisoRequisito requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var concedidos = await permisos.PermisosDeRolesAsync(context.User.FindAll(ClaimTypes.Role).Select(c => c.Value));
        if (concedidos.Contains(requirement.Permiso))
        {
            context.Succeed(requirement);
        }
    }
}

/// <summary>Permisos del usuario de la solicitud, para mostrar u ocultar opciones (la protección real es la política).</summary>
public sealed class PermisosUsuario(IHttpContextAccessor accesor, IPermisoServicio permisos)
{
    private IReadOnlySet<string>? cargados;

    public async Task<IReadOnlySet<string>> TodosAsync()
    {
        if (cargados is null)
        {
            var usuario = accesor.HttpContext?.User;
            cargados = usuario?.Identity?.IsAuthenticated == true
                ? await permisos.PermisosDeRolesAsync(usuario.FindAll(ClaimTypes.Role).Select(c => c.Value))
                : new HashSet<string>();
        }

        return cargados;
    }

    public async Task<bool> TieneAsync(string permiso) => (await TodosAsync()).Contains(permiso);
}
