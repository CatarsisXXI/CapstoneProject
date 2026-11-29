using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Parametros;
using SBI.Dominio.Reportes;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Datos;
using SBI.Infraestructura.Identidad;
using SBI.Infraestructura.Seguridad;
using SBI.Infraestructura.Trazabilidad;

namespace SBI.Infraestructura.Administracion;

public sealed record PerfilMatriz(int Id, string Nombre);

public sealed record CeldaMatriz(bool Concedido, bool Bloqueado);

/// <summary>Fila de la matriz: un permiso y su estado en cada perfil. Etiqueta: «Sprint 3» para reportes aún inactivos.</summary>
public sealed record FilaMatriz(DefinicionPermiso Permiso, string? Etiqueta, IReadOnlyDictionary<int, CeldaMatriz> Celdas);

public sealed record ModuloMatriz(string Modulo, IReadOnlyList<FilaMatriz> Filas);

public sealed record MatrizPermisos(IReadOnlyList<PerfilMatriz> Perfiles, IReadOnlyList<ModuloMatriz> Modulos);

/// <summary>
/// Matriz de permisos editable (HU20, REQUISITOS §5.2): perfiles × permisos agrupados por módulo. El
/// Administrador conserva siempre Usuarios.* y Perfiles.Gestionar. Al guardar se invalida la caché
/// (rige desde la siguiente solicitud, HU20 CA3) y cada cambio queda en la auditoría (CambiarPermisos).
/// </summary>
public sealed class MatrizPermisosServicio(SbiDbContext db, RoleManager<Rol> roles, IPermisoServicio permisos, AuditoriaServicio auditoria)
{
    public async Task<MatrizPermisos> ObtenerAsync(CancellationToken ct = default)
    {
        var perfiles = await db.Roles.AsNoTracking().OrderBy(r => r.Orden).Select(r => new PerfilMatriz(r.Id, r.Name!)).ToListAsync(ct);
        var concedidos = await db.RoleClaims.AsNoTracking().Where(c => c.ClaimType == Permisos.TipoClaim)
            .Select(c => new { c.RoleId, c.ClaimValue }).ToListAsync(ct);
        var porRol = concedidos.GroupBy(c => c.RoleId).ToDictionary(g => g.Key, g => g.Select(c => c.ClaimValue!).ToHashSet());
        var administrador = perfiles.FirstOrDefault(p => p.Nombre == Perfiles.Administrador)?.Id;

        var modulos = Permisos.Todos.GroupBy(p => p.Modulo)
            .Select(g => new ModuloMatriz(g.Key, g.Select(p =>
            {
                var reporte = CatalogoReportes.Todos.FirstOrDefault(r => r.Permiso == p.Codigo);
                var etiqueta = reporte is { Activo: false } ? $"Sprint {reporte.Sprint}" : null;
                var celdas = perfiles.ToDictionary(r => r.Id, r => new CeldaMatriz(
                    porRol.TryGetValue(r.Id, out var set) && set.Contains(p.Codigo),
                    r.Id == administrador && Permisos.ProtegidosAdministrador.Contains(p.Codigo)));
                return new FilaMatriz(p, etiqueta, celdas);
            }).ToList()))
            .ToList();
        return new MatrizPermisos(perfiles, modulos);
    }

    /// <summary>Guarda la selección completa: cada perfil queda exactamente con los permisos marcados.</summary>
    public async Task<Resultado> GuardarAsync(IReadOnlyDictionary<int, IReadOnlyCollection<string>> seleccion, CancellationToken ct = default)
    {
        var validos = Permisos.Todos.Select(p => p.Codigo).ToHashSet();
        var cambios = 0;
        foreach (var rol in await roles.Roles.OrderBy(r => r.Orden).ToListAsync(ct))
        {
            var deseados = (seleccion.TryGetValue(rol.Id, out var marcados) ? marcados : []).Where(validos.Contains).ToHashSet();
            if (rol.Name == Perfiles.Administrador)
            {
                deseados.UnionWith(Permisos.ProtegidosAdministrador);
            }

            var claims = (await roles.GetClaimsAsync(rol)).Where(c => c.Type == Permisos.TipoClaim).ToList();
            var actuales = claims.Select(c => c.Value).ToHashSet();
            var quitar = actuales.Except(deseados).Order(StringComparer.Ordinal).ToList();
            var agregar = deseados.Except(actuales).Order(StringComparer.Ordinal).ToList();
            if (quitar.Count == 0 && agregar.Count == 0)
            {
                continue;
            }

            foreach (var claim in claims.Where(c => quitar.Contains(c.Value)))
            {
                await roles.RemoveClaimAsync(rol, claim);
            }

            foreach (var codigo in agregar)
            {
                await roles.AddClaimAsync(rol, new Claim(Permisos.TipoClaim, codigo));
            }

            cambios += quitar.Count + agregar.Count;
            await auditoria.RegistrarAsync(AccionAuditoria.CambiarPermisos, "rol", rol.Id.ToString(),
                anteriores: new { Perfil = rol.Name, Quitados = quitar }, nuevos: new { Perfil = rol.Name, Agregados = agregar }, ct: ct);
        }

        permisos.Invalidar();
        return Resultado.Correcto(cambios == 0
            ? "No había cambios en la matriz de permisos."
            : $"Se guardó la matriz de permisos ({cambios} cambios). Rige desde la siguiente solicitud de cada usuario.");
    }
}

/// <summary>Parámetros del sistema editables (REQUISITOS §7.8), con rangos válidos por clave.</summary>
public sealed class ParametroAdminServicio(SbiDbContext db)
{
    private static readonly Dictionary<string, (decimal Minimo, decimal Maximo)> Rangos = new()
    {
        [ParametrosSistema.DiasAlertaVencimiento] = (1, 3650),
        [ParametrosSistema.MaxPorcentajeRechazo] = (0, 100),
        [ParametrosSistema.MinPorcentajeExtraccion] = (0, 100),
        [ParametrosSistema.MetaExactitud] = (0, 100),
        [ParametrosSistema.TamanoPagina] = (5, 200),
        [ParametrosSistema.DiasPeriodoRotacion] = (7, 730),
        [ParametrosSistema.DiasRotacionAlta] = (1, 365),
        [ParametrosSistema.DiasRotacionBaja] = (2, 730),
        [ParametrosSistema.DiasCoberturaExceso] = (1, 1095),
        [ParametrosSistema.DiasCoberturaReposicion] = (1, 365)
    };

    public Task<List<Parametro>> ListarAsync(CancellationToken ct = default) => db.Parametros.AsNoTracking().OrderBy(p => p.Clave).ToListAsync(ct);

    public async Task<Resultado> GuardarAsync(IReadOnlyDictionary<string, string?> valores, string usuario, CancellationToken ct = default)
    {
        var resultado = new Resultado();
        var parametros = await db.Parametros.ToListAsync(ct);
        foreach (var p in parametros)
        {
            if (!valores.TryGetValue(p.Clave, out var texto) || texto is null)
            {
                continue;
            }

            texto = texto.Trim().Replace(',', '.');
            var (minimo, maximo) = Rangos.GetValueOrDefault(p.Clave, (decimal.MinValue, decimal.MaxValue));
            var esEntero = p.Tipo == "entero";
            var valido = esEntero
                ? int.TryParse(texto, NumberStyles.Integer, CultureInfo.InvariantCulture, out var entero) && entero >= minimo && entero <= maximo
                : p.Tipo != "decimal" || decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out var numero) && numero >= minimo && numero <= maximo;
            if (!valido)
            {
                resultado.Agregar(p.Clave, $"Escribe un {(esEntero ? "número entero" : "número")} entre {minimo:0.##} y {maximo:0.##}.");
                continue;
            }

            if (p.Valor != texto)
            {
                p.Valor = texto;
                p.FechaModificacion = DateTime.Now;
                p.ModificadoPor = usuario;
            }
        }

        // Con alta ≥ baja desaparecería la rotación media (REQUISITOS §7.9).
        var alta = parametros.FirstOrDefault(p => p.Clave == ParametrosSistema.DiasRotacionAlta);
        var baja = parametros.FirstOrDefault(p => p.Clave == ParametrosSistema.DiasRotacionBaja);
        if (resultado.Exito && alta is not null && baja is not null
            && int.TryParse(alta.Valor, CultureInfo.InvariantCulture, out var diasAlta) && int.TryParse(baja.Valor, CultureInfo.InvariantCulture, out var diasBaja)
            && diasAlta >= diasBaja)
        {
            resultado.Agregar(ParametrosSistema.DiasRotacionAlta, "Los días de rotación alta deben ser menos que los de rotación baja.");
        }

        if (!resultado.Exito)
        {
            return resultado;
        }

        await db.SaveChangesAsync(ct);
        return Resultado.Correcto("Se guardaron los parámetros del sistema.");
    }
}
