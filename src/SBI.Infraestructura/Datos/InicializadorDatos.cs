using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Parametros;
using SBI.Dominio.Reportes;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Identidad;

namespace SBI.Infraestructura.Datos;

/// <summary>Falta configuración obligatoria para iniciar la aplicación.</summary>
public sealed class ConfiguracionFaltanteException(string mensaje) : Exception(mensaje);

/// <summary>
/// Datos iniciales idempotentes (Fase 2, paso 4): perfiles con su matriz por defecto, parámetros,
/// catálogo de reportes y, si no hay un administrador activo, la cuenta «admin».
/// Nunca pisa los cambios del administrador ni contiene contraseñas en el código.
/// </summary>
public sealed class InicializadorDatos(
    SbiDbContext db,
    RoleManager<Rol> roles,
    UserManager<Usuario> usuarios,
    IConfiguration configuracion,
    ILogger<InicializadorDatos> log)
{
    public const string UsuarioAdministrador = "admin";
    public const string ClaveSemilla = "Semilla:ClaveAdministrador";

    public async Task EjecutarAsync(CancellationToken ct = default)
    {
        await SembrarPerfilesAsync();
        await SembrarParametrosAsync(ct);
        await SembrarReportesAsync(ct);
        await AsegurarAdministradorAsync(ct);
    }

    private async Task SembrarPerfilesAsync()
    {
        foreach (var perfil in Perfiles.Todos)
        {
            var rol = await roles.FindByNameAsync(perfil.Nombre);
            if (rol is null)
            {
                rol = new Rol { Name = perfil.Nombre, Descripcion = perfil.Descripcion, EsSistema = true, Orden = perfil.Orden };
                Verificar(await roles.CreateAsync(rol), $"crear el perfil {perfil.Nombre}");
                log.LogInformation("Perfil creado: {Perfil}", perfil.Nombre);
            }
            else if (!rol.EsSistema || rol.Orden != perfil.Orden || rol.Descripcion != perfil.Descripcion)
            {
                rol.EsSistema = true;
                rol.Orden = perfil.Orden;
                rol.Descripcion = perfil.Descripcion;
                Verificar(await roles.UpdateAsync(rol), $"actualizar el perfil {perfil.Nombre}");
            }

            var actuales = (await roles.GetClaimsAsync(rol))
                .Where(c => c.Type == Permisos.TipoClaim).Select(c => c.Value).ToHashSet();

            // La matriz por defecto se asigna solo si el perfil no tiene permisos: no pisa cambios del administrador.
            var faltantes = actuales.Count == 0 ? perfil.PermisosPorDefecto : new HashSet<string>();
            if (perfil.Nombre == Perfiles.Administrador)
            {
                faltantes = faltantes.Union(Permisos.ProtegidosAdministrador.Where(p => !actuales.Contains(p))).ToHashSet();
            }

            foreach (var permiso in faltantes.Where(p => !actuales.Contains(p)).Order(StringComparer.Ordinal))
            {
                Verificar(await roles.AddClaimAsync(rol, new Claim(Permisos.TipoClaim, permiso)), $"asignar {permiso} a {perfil.Nombre}");
            }
        }
    }

    private async Task SembrarParametrosAsync(CancellationToken ct)
    {
        var existentes = await db.Parametros.Select(p => p.Clave).ToListAsync(ct);
        foreach (var definicion in ParametrosSistema.Todos.Where(d => !existentes.Contains(d.Clave)))
        {
            db.Parametros.Add(new Parametro
            {
                Clave = definicion.Clave,
                Valor = definicion.ValorPorDefecto,
                Tipo = definicion.Tipo,
                Descripcion = definicion.Descripcion,
                FechaModificacion = DateTime.Now,
                ModificadoPor = "sistema"
            });
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Inserta los reportes que falten y actualiza sus metadatos desde el catálogo del dominio. Cuando un reporte
    /// sembrado inactivo se activa (por ejemplo, al llegar su sprint), su permiso se agrega una sola vez a los
    /// perfiles que lo tienen en la matriz por defecto (DD48): si después el administrador lo quita, no se repone.
    /// </summary>
    private async Task SembrarReportesAsync(CancellationToken ct)
    {
        var existentes = await db.Reportes.ToDictionaryAsync(r => r.Codigo, ct);
        var activados = new List<DefinicionReporte>();
        foreach (var definicion in CatalogoReportes.Todos)
        {
            if (!existentes.TryGetValue(definicion.Codigo, out var reporte))
            {
                reporte = new Reporte { Codigo = definicion.Codigo };
                db.Reportes.Add(reporte);
            }
            else if (!reporte.Activo && definicion.Activo)
            {
                activados.Add(definicion);
            }

            reporte.Nombre = definicion.Nombre;
            reporte.Descripcion = definicion.Descripcion;
            reporte.Tipo = definicion.Tipo;
            reporte.Ruta = definicion.Ruta;
            reporte.Permiso = definicion.Permiso;
            reporte.Sprint = definicion.Sprint;
            reporte.Orden = definicion.Orden;
            reporte.Activo = definicion.Activo;
            reporte.Historias = definicion.Historias;
        }

        await db.SaveChangesAsync(ct);
        await AsignarReportesActivadosAsync(activados);
    }

    private async Task AsignarReportesActivadosAsync(IReadOnlyList<DefinicionReporte> activados)
    {
        if (activados.Count == 0)
        {
            return;
        }

        foreach (var perfil in Perfiles.Todos)
        {
            var rol = await roles.FindByNameAsync(perfil.Nombre);
            if (rol is null)
            {
                continue;
            }

            var actuales = (await roles.GetClaimsAsync(rol)).Where(c => c.Type == Permisos.TipoClaim).Select(c => c.Value).ToHashSet();
            var nuevos = activados.Select(r => r.Permiso).Where(p => perfil.PermisosPorDefecto.Contains(p) && !actuales.Contains(p));
            foreach (var permiso in nuevos.Order(StringComparer.Ordinal))
            {
                Verificar(await roles.AddClaimAsync(rol, new Claim(Permisos.TipoClaim, permiso)), $"asignar {permiso} a {perfil.Nombre}");
                log.LogInformation("Reporte activado: {Permiso} asignado a {Perfil}", permiso, perfil.Nombre);
            }
        }
    }

    private async Task AsegurarAdministradorAsync(CancellationToken ct)
    {
        var rolAdministrador = await roles.FindByNameAsync(Perfiles.Administrador)
            ?? throw new InvalidOperationException("No existe el perfil Administrador.");

        var hayAdministradorActivo = await (
            from u in db.Users
            join ur in db.UserRoles on u.Id equals ur.UserId
            where ur.RoleId == rolAdministrador.Id && u.Estado == EstadoUsuario.Activo
            select u.Id).AnyAsync(ct);
        if (hayAdministradorActivo)
        {
            return;
        }

        var clave = configuracion[ClaveSemilla];
        if (string.IsNullOrWhiteSpace(clave))
        {
            throw new ConfiguracionFaltanteException(
                "No hay ningún administrador activo y falta la clave inicial del administrador. " +
                "Configúrala en otra terminal con: dotnet user-secrets set 'Semilla:ClaveAdministrador' '<clave segura>' --project src/SBI.Web");
        }

        await PrepararAdministradorAsync(clave);
        log.LogWarning("Se creó o reactivó el usuario «admin» con la clave de {Clave}; deberá cambiarla al primer ingreso.", ClaveSemilla);
    }

    /// <summary>
    /// Devuelve el acceso a la cuenta «admin» cuando se perdió su clave (solo en desarrollo, con
    /// <c>--restablecer-admin</c>): la reactiva, la desbloquea, le asigna como temporal la clave de
    /// Semilla:ClaveAdministrador, que deberá cambiar al ingresar, y cierra sus sesiones abiertas.
    /// </summary>
    public async Task RestablecerAdministradorAsync(CancellationToken ct = default)
    {
        var clave = configuracion[ClaveSemilla];
        if (string.IsNullOrWhiteSpace(clave))
        {
            throw new ConfiguracionFaltanteException(
                "Falta la clave temporal del administrador. Configúrala en otra terminal con: " +
                "dotnet user-secrets set 'Semilla:ClaveAdministrador' '<clave segura>' --project src/SBI.Web");
        }

        await PrepararAdministradorAsync(clave);
        log.LogWarning("Se restableció el usuario «admin» con la clave de {Clave}; deberá cambiarla al ingresar.", ClaveSemilla);
    }

    /// <summary>Crea o reactiva «admin» con la clave indicada como temporal y el perfil Administrador.</summary>
    private async Task PrepararAdministradorAsync(string clave)
    {
        var admin = await usuarios.FindByNameAsync(UsuarioAdministrador);
        if (admin is null)
        {
            admin = new Usuario
            {
                UserName = UsuarioAdministrador,
                Email = "admin@pharmaelite.local",
                EmailConfirmed = true,
                NombreCompleto = "Administrador del sistema",
                Area = "Tecnologías de la Información",
                Cargo = "Encargado de TI",
                Estado = EstadoUsuario.Activo,
                DebeCambiarClave = true,
                FechaRegistro = DateTime.Now,
                FechaAprobacion = DateTime.Now,
                LockoutEnabled = true
            };
            Verificar(await usuarios.CreateAsync(admin, clave), "crear el usuario admin");
        }
        else
        {
            // La clave se valida antes de quitar la anterior: una clave débil no deja la cuenta sin contraseña.
            foreach (var validador in usuarios.PasswordValidators)
            {
                Verificar(await validador.ValidateAsync(usuarios, admin, clave), "usar esa clave para admin");
            }

            admin.Estado = EstadoUsuario.Activo;
            admin.DebeCambiarClave = true;
            Verificar(await usuarios.UpdateAsync(admin), "reactivar el usuario admin");
            Verificar(await usuarios.RemovePasswordAsync(admin), "restablecer la clave de admin");
            Verificar(await usuarios.AddPasswordAsync(admin, clave), "restablecer la clave de admin");
            await usuarios.SetLockoutEndDateAsync(admin, null);
            await usuarios.ResetAccessFailedCountAsync(admin);
        }

        if (!await usuarios.IsInRoleAsync(admin, Perfiles.Administrador))
        {
            foreach (var rolActual in await usuarios.GetRolesAsync(admin))
            {
                await usuarios.RemoveFromRoleAsync(admin, rolActual);
            }

            Verificar(await usuarios.AddToRoleAsync(admin, Perfiles.Administrador), "asignar el perfil Administrador a admin");
        }
    }

    private static void Verificar(IdentityResult resultado, string accion)
    {
        if (!resultado.Succeeded)
        {
            throw new InvalidOperationException($"No se pudo {accion}: {string.Join(" ", resultado.Errors.Select(e => e.Description))}");
        }
    }
}
