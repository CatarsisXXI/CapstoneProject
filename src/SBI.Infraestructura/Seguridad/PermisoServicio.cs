using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Seguridad;

/// <summary>Permisos de los perfiles (claims de rol «permiso»), con caché corta (REQUISITOS §5.2, HU20 CA3).</summary>
public interface IPermisoServicio
{
    Task<IReadOnlySet<string>> PermisosDeRolesAsync(IEnumerable<string> roles, CancellationToken ct = default);

    /// <summary>Descarta la caché: los cambios de la matriz rigen desde la siguiente solicitud.</summary>
    void Invalidar();
}

public sealed class PermisoServicio(IServiceScopeFactory alcances, IMemoryCache cache) : IPermisoServicio
{
    public static readonly TimeSpan Duracion = TimeSpan.FromSeconds(60);

    private CancellationTokenSource version = new();

    public async Task<IReadOnlySet<string>> PermisosDeRolesAsync(IEnumerable<string> roles, CancellationToken ct = default)
    {
        var resultado = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rol in roles.Distinct(StringComparer.Ordinal))
        {
            var permisos = await cache.GetOrCreateAsync($"sbi:permisos:{rol}", async entrada =>
            {
                entrada.AbsoluteExpirationRelativeToNow = Duracion;
                entrada.AddExpirationToken(new CancellationChangeToken(version.Token));
                await using var alcance = alcances.CreateAsyncScope();
                var db = alcance.ServiceProvider.GetRequiredService<SbiDbContext>();
                return (IReadOnlyCollection<string>)await (
                    from r in db.Roles
                    join c in db.RoleClaims on r.Id equals c.RoleId
                    where r.Name == rol && c.ClaimType == Permisos.TipoClaim
                    select c.ClaimValue!).ToListAsync(ct);
            });
            resultado.UnionWith(permisos ?? []);
        }

        return resultado;
    }

    public void Invalidar()
    {
        var anterior = Interlocked.Exchange(ref version, new CancellationTokenSource());
        anterior.Cancel();
        anterior.Dispose();
    }
}
