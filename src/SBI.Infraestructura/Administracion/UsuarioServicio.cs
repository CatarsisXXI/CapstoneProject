using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Consultas;
using SBI.Infraestructura.Datos;
using SBI.Infraestructura.Identidad;

namespace SBI.Infraestructura.Administracion;

public sealed record DatosUsuario(
    string? Usuario,
    string NombreCompleto,
    string Correo,
    string? Area,
    string? Cargo,
    string? Perfil = null,
    EstadoUsuario? Estado = null,
    string? Motivo = null,
    string? Clave = null);

public sealed record FilaUsuario(
    int Id,
    string Usuario,
    string NombreCompleto,
    string? Correo,
    string? Area,
    string? Cargo,
    string? Perfil,
    EstadoUsuario Estado,
    bool Bloqueado,
    DateTime FechaRegistro,
    DateTime? UltimoAcceso,
    string? MotivoSolicitud,
    string? MotivoRechazo);

public sealed record FiltroUsuarios(string? Perfil = null, EstadoUsuario? Estado = null, string? Texto = null);

public sealed record ResumenUsuarios(int Activos, int Pendientes, int Bloqueados, int Inactivos, int Rechazados);

/// <summary>
/// Usuarios y registro (HU15, HU16, DD18, DD19): solicitud pública pendiente de aprobación, alta directa
/// con clave temporal, edición, restablecimiento, eliminación o desactivación, y las reglas del último
/// administrador. Un cambio de perfil o de estado renueva el sello de seguridad (cierra sesiones).
/// </summary>
public sealed class UsuarioServicio(SbiDbContext db, UserManager<Usuario> usuarios, RoleManager<Rol> roles)
{
    public const string MensajeSolicitud =
        "Tu solicitud quedó registrada y está pendiente. El administrador la revisará y te asignará un perfil.";

    // ------------------------------------------------------------------ consultas

    public async Task<List<FilaUsuario>> ListarAsync(FiltroUsuarios f, CancellationToken ct = default)
    {
        var consulta = from u in db.Users.AsNoTracking()
                       join ur in db.UserRoles on u.Id equals ur.UserId into urs
                       from ur in urs.DefaultIfEmpty()
                       join r in db.Roles on ur.RoleId equals r.Id into rs
                       from r in rs.DefaultIfEmpty()
                       select new { u, Perfil = r != null ? r.Name : null };
        if (!string.IsNullOrWhiteSpace(f.Perfil))
        {
            consulta = f.Perfil == "(sin perfil)" ? consulta.Where(x => x.Perfil == null) : consulta.Where(x => x.Perfil == f.Perfil);
        }

        if (f.Estado is { } estado)
        {
            consulta = consulta.Where(x => x.u.Estado == estado);
        }

        if (!string.IsNullOrWhiteSpace(f.Texto))
        {
            var t = f.Texto.Trim();
            consulta = consulta.Where(x => x.u.UserName!.Contains(t) || x.u.NombreCompleto.Contains(t) || (x.u.Email != null && x.u.Email.Contains(t)));
        }

        var ahora = DateTimeOffset.UtcNow;
        var filas = await consulta.OrderBy(x => x.u.Estado).ThenBy(x => x.u.NombreCompleto).ToListAsync(ct);
        return filas.Select(x => new FilaUsuario(x.u.Id, x.u.UserName!, x.u.NombreCompleto, x.u.Email, x.u.Area, x.u.Cargo, x.Perfil, x.u.Estado,
            x.u.LockoutEnd > ahora, x.u.FechaRegistro, x.u.UltimoAcceso, x.u.MotivoSolicitud, x.u.MotivoRechazo)).ToList();
    }

    public async Task<FilaUsuario?> ObtenerAsync(int id, CancellationToken ct = default) =>
        (await ListarAsync(new FiltroUsuarios(), ct)).FirstOrDefault(u => u.Id == id);

    public Task<int> PendientesAsync(CancellationToken ct = default) => db.Users.CountAsync(u => u.Estado == EstadoUsuario.Pendiente, ct);

    public async Task<ResumenUsuarios> ResumenAsync(FiltroUsuarios f, CancellationToken ct = default)
    {
        var lista = await ListarAsync(f with { Estado = null }, ct);
        if (f.Estado is { } estado)
        {
            lista = lista.Where(u => u.Estado == estado).ToList();
        }

        return new ResumenUsuarios(lista.Count(u => u.Estado == EstadoUsuario.Activo), lista.Count(u => u.Estado == EstadoUsuario.Pendiente),
            lista.Count(u => u.Bloqueado), lista.Count(u => u.Estado == EstadoUsuario.Inactivo), lista.Count(u => u.Estado == EstadoUsuario.Rechazado));
    }

    public Task<List<string>> PerfilesAsync(CancellationToken ct = default) =>
        db.Roles.AsNoTracking().OrderBy(r => r.Orden).Select(r => r.Name!).ToListAsync(ct);

    // ------------------------------------------------------------------ registro y alta

    /// <summary>Solicitud pública (HU16 CA1): queda «Pendiente», sin perfil, hasta que el administrador la apruebe.</summary>
    public async Task<Resultado> RegistrarSolicitudAsync(DatosUsuario d, CancellationToken ct = default)
    {
        var usuario = Nuevo(d, EstadoUsuario.Pendiente);
        usuario.MotivoSolicitud = Recortar(d.Motivo, 300);
        var resultado = await CrearIdentidadAsync(usuario, d.Clave);
        return resultado.Exito ? Resultado.Correcto(MensajeSolicitud, usuario.Id) : resultado;
    }

    /// <summary>Alta directa (HU16 CA4): activa, con perfil y clave temporal que debe cambiarse al primer ingreso.</summary>
    public async Task<Resultado> CrearAsync(DatosUsuario d, int idAdministrador, CancellationToken ct = default)
    {
        if (await ValidarPerfilAsync(d.Perfil) is { } error)
        {
            return error;
        }

        var usuario = Nuevo(d, EstadoUsuario.Activo);
        usuario.DebeCambiarClave = true;
        usuario.FechaAprobacion = DateTime.Now;
        usuario.IdAprobadoPor = idAdministrador;
        var resultado = await CrearIdentidadAsync(usuario, d.Clave);
        if (!resultado.Exito)
        {
            return resultado;
        }

        await usuarios.AddToRoleAsync(usuario, d.Perfil!);
        return Resultado.Correcto($"Se registró a {usuario.UserName} con el perfil {d.Perfil}. Deberá cambiar su contraseña temporal al primer ingreso.", usuario.Id);
    }

    // ------------------------------------------------------------------ aprobación

    /// <summary>HU16 CA3: la cuenta pasa a «Activa» con el perfil asignado.</summary>
    public async Task<Resultado> AprobarAsync(int id, string? perfil, int idAdministrador, CancellationToken ct = default)
    {
        var usuario = await usuarios.FindByIdAsync(id.ToString());
        if (usuario is null)
        {
            return Resultado.Error("El usuario no existe.");
        }

        if (usuario.Estado != EstadoUsuario.Pendiente)
        {
            return Resultado.Error("Solo se pueden aprobar solicitudes pendientes.");
        }

        if (await ValidarPerfilAsync(perfil) is { } error)
        {
            return error;
        }

        usuario.Estado = EstadoUsuario.Activo;
        usuario.FechaAprobacion = DateTime.Now;
        usuario.IdAprobadoPor = idAdministrador;
        usuario.MotivoRechazo = null;
        await usuarios.UpdateAsync(usuario);
        await AsignarPerfilAsync(usuario, perfil!);
        return Resultado.Correcto($"Se aprobó la solicitud de {usuario.UserName} con el perfil {perfil}.", usuario.Id);
    }

    public async Task<Resultado> RechazarAsync(int id, string? motivo, CancellationToken ct = default)
    {
        var usuario = await usuarios.FindByIdAsync(id.ToString());
        if (usuario is null)
        {
            return Resultado.Error("El usuario no existe.");
        }

        if (usuario.Estado != EstadoUsuario.Pendiente)
        {
            return Resultado.Error("Solo se pueden rechazar solicitudes pendientes.");
        }

        if (string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length < 5)
        {
            return Resultado.Error("Indica el motivo del rechazo (al menos 5 caracteres).", "Motivo");
        }

        usuario.Estado = EstadoUsuario.Rechazado;
        usuario.MotivoRechazo = Recortar(motivo, 300);
        await usuarios.UpdateAsync(usuario);
        await usuarios.UpdateSecurityStampAsync(usuario);
        return Resultado.Correcto($"Se rechazó la solicitud de {usuario.UserName}.", usuario.Id);
    }

    // ------------------------------------------------------------------ edición

    public async Task<Resultado> EditarAsync(int id, DatosUsuario d, int idAdministrador, CancellationToken ct = default)
    {
        var usuario = await usuarios.FindByIdAsync(id.ToString());
        if (usuario is null)
        {
            return Resultado.Error("El usuario no existe.");
        }

        var perfilActual = (await usuarios.GetRolesAsync(usuario)).FirstOrDefault();
        var estado = d.Estado ?? usuario.Estado;
        if (estado is EstadoUsuario.Activo or EstadoUsuario.Inactivo && usuario.Estado is EstadoUsuario.Pendiente or EstadoUsuario.Rechazado)
        {
            return Resultado.Error("Las solicitudes pendientes o rechazadas se aprueban desde «Solicitudes pendientes».");
        }

        if (estado == EstadoUsuario.Activo && await ValidarPerfilAsync(d.Perfil) is { } errorPerfil)
        {
            return errorPerfil;
        }

        if (id == idAdministrador && estado != EstadoUsuario.Activo)
        {
            return Resultado.Error("No puedes desactivar tu propia cuenta.", "Estado");
        }

        if (await EsUltimoAdministradorActivoAsync(usuario, ct) && (estado != EstadoUsuario.Activo || d.Perfil != Perfiles.Administrador))
        {
            return Resultado.Error("Debe quedar al menos un administrador activo: asigna antes el perfil Administrador a otro usuario.");
        }

        usuario.NombreCompleto = d.NombreCompleto.Trim();
        usuario.Area = Recortar(d.Area, 80);
        usuario.Cargo = Recortar(d.Cargo, 80);
        var cambioSensible = usuario.Estado != estado || perfilActual != d.Perfil;
        usuario.Estado = estado;
        var resultadoCorreo = await usuarios.SetEmailAsync(usuario, d.Correo.Trim());
        if (!resultadoCorreo.Succeeded)
        {
            return Convertir(resultadoCorreo);
        }

        usuario.EmailConfirmed = true;
        var resultado = await usuarios.UpdateAsync(usuario);
        if (!resultado.Succeeded)
        {
            return Convertir(resultado);
        }

        if (d.Perfil is not null && perfilActual != d.Perfil)
        {
            await AsignarPerfilAsync(usuario, d.Perfil);
        }
        else if (cambioSensible)
        {
            await usuarios.UpdateSecurityStampAsync(usuario);
        }

        return Resultado.Correcto($"Se guardaron los cambios de {usuario.UserName}.", usuario.Id);
    }

    /// <summary>Nueva clave temporal: el usuario debe cambiarla al ingresar; se desbloquea la cuenta.</summary>
    public async Task<Resultado> RestablecerClaveAsync(int id, string? claveTemporal, CancellationToken ct = default)
    {
        var usuario = await usuarios.FindByIdAsync(id.ToString());
        if (usuario is null)
        {
            return Resultado.Error("El usuario no existe.");
        }

        if (string.IsNullOrWhiteSpace(claveTemporal))
        {
            return Resultado.Error("Escribe la contraseña temporal.", "Clave");
        }

        foreach (var validador in usuarios.PasswordValidators)
        {
            var validacion = await validador.ValidateAsync(usuarios, usuario, claveTemporal);
            if (!validacion.Succeeded)
            {
                return Convertir(validacion, "Clave");
            }
        }

        await usuarios.RemovePasswordAsync(usuario);
        await usuarios.AddPasswordAsync(usuario, claveTemporal);
        usuario.DebeCambiarClave = true;
        await usuarios.UpdateAsync(usuario);
        await usuarios.ResetAccessFailedCountAsync(usuario);
        await usuarios.SetLockoutEndDateAsync(usuario, null);
        await usuarios.UpdateSecurityStampAsync(usuario);
        return Resultado.Correcto($"Se restableció la contraseña de {usuario.UserName}; deberá cambiarla al ingresar.", usuario.Id);
    }

    /// <summary>
    /// DD18: un usuario pendiente o rechazado que nunca ingresó se elimina; cualquier otro se desactiva,
    /// porque su historial (cargas, conteos, auditoría) debe conservarse.
    /// </summary>
    public async Task<Resultado> EliminarAsync(int id, int idAdministrador, CancellationToken ct = default)
    {
        var usuario = await usuarios.FindByIdAsync(id.ToString());
        if (usuario is null)
        {
            return Resultado.Error("El usuario no existe.");
        }

        if (id == idAdministrador)
        {
            return Resultado.Error("No puedes eliminar ni desactivar tu propia cuenta.");
        }

        if (await EsUltimoAdministradorActivoAsync(usuario, ct))
        {
            return Resultado.Error("No se puede eliminar al último administrador activo.");
        }

        if (usuario.Estado is EstadoUsuario.Pendiente or EstadoUsuario.Rechazado && usuario.UltimoAcceso is null)
        {
            var resultado = await usuarios.DeleteAsync(usuario);
            return resultado.Succeeded ? Resultado.Correcto($"Se eliminó la cuenta {usuario.UserName}.") : Convertir(resultado);
        }

        if (usuario.Estado == EstadoUsuario.Inactivo)
        {
            return Resultado.Correcto($"La cuenta {usuario.UserName} ya estaba desactivada.");
        }

        usuario.Estado = EstadoUsuario.Inactivo;
        await usuarios.UpdateAsync(usuario);
        await usuarios.UpdateSecurityStampAsync(usuario);
        return Resultado.Correcto($"La cuenta {usuario.UserName} se desactivó en lugar de eliminarse porque ya usó el sistema: " +
                                  "su historial se conserva y ya no puede iniciar sesión.", usuario.Id);
    }

    // ------------------------------------------------------------------ apoyo

    public async Task<bool> EsUltimoAdministradorActivoAsync(Usuario usuario, CancellationToken ct = default)
    {
        if (usuario.Estado != EstadoUsuario.Activo || !await usuarios.IsInRoleAsync(usuario, Perfiles.Administrador))
        {
            return false;
        }

        var rol = await roles.FindByNameAsync(Perfiles.Administrador);
        var otros = await (from u in db.Users
                           join ur in db.UserRoles on u.Id equals ur.UserId
                           where ur.RoleId == rol!.Id && u.Estado == EstadoUsuario.Activo && u.Id != usuario.Id
                           select u.Id).CountAsync(ct);
        return otros == 0;
    }

    private async Task AsignarPerfilAsync(Usuario usuario, string perfil)
    {
        foreach (var actual in await usuarios.GetRolesAsync(usuario))
        {
            await usuarios.RemoveFromRoleAsync(usuario, actual);
        }

        await usuarios.AddToRoleAsync(usuario, perfil);
        await usuarios.UpdateSecurityStampAsync(usuario);
    }

    private async Task<Resultado?> ValidarPerfilAsync(string? perfil) =>
        string.IsNullOrWhiteSpace(perfil) ? Resultado.Error("Selecciona un perfil.", "Perfil")
        : await roles.RoleExistsAsync(perfil) ? null
        : Resultado.Error("El perfil seleccionado no existe.", "Perfil");

    private static Usuario Nuevo(DatosUsuario d, EstadoUsuario estado) => new()
    {
        UserName = d.Usuario?.Trim(),
        Email = d.Correo.Trim(),
        EmailConfirmed = true,
        NombreCompleto = d.NombreCompleto.Trim(),
        Area = Recortar(d.Area, 80),
        Cargo = Recortar(d.Cargo, 80),
        Estado = estado,
        FechaRegistro = DateTime.Now,
        LockoutEnabled = true
    };

    private async Task<Resultado> CrearIdentidadAsync(Usuario usuario, string? clave)
    {
        if (string.IsNullOrWhiteSpace(clave))
        {
            return Resultado.Error("Escribe la contraseña.", "Clave");
        }

        var resultado = await usuarios.CreateAsync(usuario, clave);
        return resultado.Succeeded ? Resultado.Correcto(string.Empty, usuario.Id) : Convertir(resultado);
    }

    /// <summary>Errores de Identity junto a su campo (HU16 CA5: usuario o correo repetido).</summary>
    private static Resultado Convertir(IdentityResult resultado, string? campoClave = null)
    {
        var r = new Resultado();
        foreach (var e in resultado.Errors)
        {
            var campo = e.Code switch
            {
                "DuplicateUserName" or "InvalidUserName" => "Usuario",
                "DuplicateEmail" or "InvalidEmail" => "Correo",
                _ when e.Code.StartsWith("Password", StringComparison.Ordinal) => campoClave ?? "Clave",
                _ => string.Empty
            };
            r.Agregar(campo, e.Description);
        }

        return r;
    }

    private static string? Recortar(string? texto, int largo) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim().Length > largo ? texto.Trim()[..largo] : texto.Trim();
}
