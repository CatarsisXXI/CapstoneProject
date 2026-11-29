using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Identidad;
using SBI.Pruebas.Infraestructura;

namespace SBI.Pruebas.Web;

/// <summary>Usuarios de prueba en PharmaElite_SBI_Test: uno por perfil y casos especiales. Clave generada en cada ejecución.</summary>
internal static class UsuariosPrueba
{
    public static readonly string Clave = $"Clave-{Guid.NewGuid():N}"[..16] + "aA9!";

    public const string Administrador = "p.admin";
    public const string JefeAlmacen = "p.almacen";
    public const string Compras = "p.compras";
    public const string Ventas = "p.ventas";
    public const string Gerencia = "p.gerencia";
    public const string Consulta = "p.consulta";
    public const string Pendiente = "p.pendiente";
    public const string Inactivo = "p.inactivo";
    public const string CambioClave = "p.cambioclave";

    public static readonly IReadOnlyDictionary<string, string> PorPerfil = new Dictionary<string, string>
    {
        [Perfiles.Administrador] = Administrador,
        [Perfiles.JefeAlmacen] = JefeAlmacen,
        [Perfiles.ResponsableCompras] = Compras,
        [Perfiles.ResponsableVentas] = Ventas,
        [Perfiles.GerenteOperaciones] = Gerencia,
        [Perfiles.Consulta] = Consulta
    };

    private static readonly SemaphoreSlim Candado = new(1, 1);
    private static bool creados;

    /// <summary>Crea (una vez por ejecución) los usuarios de prueba.</summary>
    public static async Task AsegurarAsync(BaseDatosPrueba bd)
    {
        await Candado.WaitAsync();
        try
        {
            if (creados)
            {
                return;
            }

            await using var alcance = bd.Fabrica.Services.CreateAsyncScope();
            var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
            foreach (var (perfil, nombre) in PorPerfil)
            {
                await CrearAsync(usuarios, nombre, perfil, EstadoUsuario.Activo, false);
            }

            await CrearAsync(usuarios, Pendiente, null, EstadoUsuario.Pendiente, false);
            await CrearAsync(usuarios, Inactivo, Perfiles.Consulta, EstadoUsuario.Inactivo, false);
            await CrearAsync(usuarios, CambioClave, Perfiles.Consulta, EstadoUsuario.Activo, true);
            creados = true;
        }
        finally
        {
            Candado.Release();
        }
    }

    /// <summary>Usuario activo de un solo uso (por ejemplo, para probar el bloqueo).</summary>
    public static async Task<string> CrearTemporalAsync(BaseDatosPrueba bd, string perfil)
    {
        var nombre = $"p.{Guid.NewGuid():N}"[..14];
        await using var alcance = bd.Fabrica.Services.CreateAsyncScope();
        await CrearAsync(alcance.ServiceProvider.GetRequiredService<UserManager<Usuario>>(), nombre, perfil, EstadoUsuario.Activo, false);
        return nombre;
    }

    private static async Task CrearAsync(UserManager<Usuario> usuarios, string nombre, string? perfil, EstadoUsuario estado, bool debeCambiarClave)
    {
        if (await usuarios.FindByNameAsync(nombre) is not null)
        {
            return;
        }

        var usuario = new Usuario
        {
            UserName = nombre,
            Email = $"{nombre}@pruebas.local",
            EmailConfirmed = true,
            NombreCompleto = $"Usuario {nombre}",
            Estado = estado,
            DebeCambiarClave = debeCambiarClave,
            FechaRegistro = DateTime.Now,
            LockoutEnabled = true
        };
        var resultado = await usuarios.CreateAsync(usuario, Clave);
        if (!resultado.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", resultado.Errors.Select(e => e.Description)));
        }

        if (perfil is not null)
        {
            await usuarios.AddToRoleAsync(usuario, perfil);
        }
    }
}
