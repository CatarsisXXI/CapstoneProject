using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Identidad;

namespace SBI.Infraestructura.Datos;

/// <summary>
/// Usuarios de demostración, uno por perfil (Fase 6, paso 9). Solo en desarrollo, con la clave de
/// Semilla:ClaveDemo (user-secrets). Idempotente: si el usuario existe, lo reactiva y restablece su clave.
/// </summary>
public static class SembradorDemo
{
    public const string ClaveSemilla = "Semilla:ClaveDemo";

    public static readonly IReadOnlyList<(string Usuario, string Nombre, string Perfil, string Area, string Cargo)> Usuarios =
    [
        ("jalmacen", "Jefe de Almacén (demo)", Perfiles.JefeAlmacen, "Almacén", "Jefe de Almacén"),
        ("compras", "Responsable de Compras (demo)", Perfiles.ResponsableCompras, "Compras", "Responsable de Compras"),
        ("ventas", "Responsable de Ventas (demo)", Perfiles.ResponsableVentas, "Ventas", "Responsable de Ventas"),
        ("gerencia", "Gerente de Operaciones (demo)", Perfiles.GerenteOperaciones, "Gerencia", "Gerente de Operaciones"),
        ("consulta", "Colaborador de consulta (demo)", Perfiles.Consulta, "Almacén", "Asistente")
    ];

    public static async Task<IReadOnlyList<string>> EjecutarAsync(IServiceProvider proveedor, CancellationToken ct = default)
    {
        await using var alcance = proveedor.CreateAsyncScope();
        var servicios = alcance.ServiceProvider;
        var clave = servicios.GetRequiredService<IConfiguration>()[ClaveSemilla];
        if (string.IsNullOrWhiteSpace(clave))
        {
            throw new ConfiguracionFaltanteException(
                "Falta la clave de los usuarios de demostración. Configúrala en otra terminal con: " +
                "dotnet user-secrets set 'Semilla:ClaveDemo' '<clave segura>' --project src/SBI.Web");
        }

        var usuarios = servicios.GetRequiredService<UserManager<Usuario>>();
        var creados = new List<string>();
        foreach (var (nombreUsuario, nombre, perfil, area, cargo) in Usuarios)
        {
            var usuario = await usuarios.FindByNameAsync(nombreUsuario);
            if (usuario is null)
            {
                usuario = new Usuario
                {
                    UserName = nombreUsuario,
                    Email = $"{nombreUsuario}@pharmaelite.local",
                    EmailConfirmed = true,
                    NombreCompleto = nombre,
                    Area = area,
                    Cargo = cargo,
                    Estado = EstadoUsuario.Activo,
                    FechaRegistro = DateTime.Now,
                    FechaAprobacion = DateTime.Now,
                    LockoutEnabled = true
                };
                Verificar(await usuarios.CreateAsync(usuario, clave));
            }
            else
            {
                usuario.Estado = EstadoUsuario.Activo;
                usuario.DebeCambiarClave = false;
                Verificar(await usuarios.UpdateAsync(usuario));
                Verificar(await usuarios.RemovePasswordAsync(usuario));
                Verificar(await usuarios.AddPasswordAsync(usuario, clave));
                await usuarios.SetLockoutEndDateAsync(usuario, null);
            }

            foreach (var actual in (await usuarios.GetRolesAsync(usuario)).Where(r => r != perfil))
            {
                await usuarios.RemoveFromRoleAsync(usuario, actual);
            }

            if (!await usuarios.IsInRoleAsync(usuario, perfil))
            {
                Verificar(await usuarios.AddToRoleAsync(usuario, perfil));
            }

            creados.Add($"{nombreUsuario} ({perfil})");
        }

        return creados;
    }

    private static void Verificar(IdentityResult resultado)
    {
        if (!resultado.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", resultado.Errors.Select(e => e.Description)));
        }
    }
}
