using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Identidad;
using SBI.Infraestructura.Seguridad;

namespace SBI.Infraestructura.Trazabilidad;

/// <summary>
/// Auditoría automática (DD23, RNF10): cada inserción, modificación o eliminación de inv, seg.parametro,
/// usuarios y su perfil queda en seg.auditoria con usuario, fecha, valores anteriores y nuevos.
/// Nunca guarda hashes de contraseña ni sellos de seguridad.
/// </summary>
public sealed class AuditoriaInterceptor(IUsuarioActual usuario) : SaveChangesInterceptor
{
    private static readonly HashSet<string> Excluidas = new(StringComparer.Ordinal)
    {
        nameof(Usuario.PasswordHash), nameof(Usuario.SecurityStamp), nameof(Usuario.ConcurrencyStamp),
        nameof(Usuario.NormalizedUserName), nameof(Usuario.NormalizedEmail), "Version"
    };

    /// <summary>Cambios propios del inicio de sesión: se registran como InicioSesion o IntentoFallido, no como Modificar.</summary>
    private static readonly HashSet<string> DeSesion = new(StringComparer.Ordinal)
    {
        nameof(Usuario.AccessFailedCount), nameof(Usuario.LockoutEnd), nameof(Usuario.UltimoAcceso),
        nameof(Usuario.SecurityStamp), nameof(Usuario.ConcurrencyStamp)
    };

    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private sealed record Pendiente(EntityEntry Entrada, AccionAuditoria Accion, string Entidad, string? IdRegistro,
        string? Anteriores, string? Nuevos);

    private List<Pendiente>? pendientes;
    private bool guardandoAuditoria;

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Capturar(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Capturar(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (Preparar(eventData.Context) is { } contexto)
        {
            try
            {
                contexto.SaveChanges();
            }
            finally
            {
                guardandoAuditoria = false;
            }
        }

        return result;
    }

    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
        CancellationToken cancellationToken = default)
    {
        if (Preparar(eventData.Context) is { } contexto)
        {
            try
            {
                await contexto.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                guardandoAuditoria = false;
            }
        }

        return result;
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData) => pendientes = null;

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        pendientes = null;
        return Task.CompletedTask;
    }

    private void Capturar(DbContext? contexto)
    {
        if (guardandoAuditoria || contexto is null)
        {
            return;
        }

        pendientes = [];
        foreach (var entrada in contexto.ChangeTracker.Entries().ToList())
        {
            if (entrada.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted) || !SeAudita(entrada.Entity))
            {
                continue;
            }

            var entidad = entrada.Metadata.GetTableName() ?? entrada.Metadata.ClrType.Name;
            switch (entrada.State)
            {
                case EntityState.Added:
                    pendientes.Add(new Pendiente(entrada, AccionAuditoria.Insertar, entidad, null, null, null));
                    break;
                case EntityState.Deleted:
                    pendientes.Add(new Pendiente(entrada, AccionAuditoria.Eliminar, entidad, Clave(entrada),
                        Serializar(entrada.Properties.Where(p => !Excluidas.Contains(p.Metadata.Name)).ToDictionary(p => p.Metadata.Name, p => p.OriginalValue)), null));
                    break;
                default:
                    var modificadas = entrada.Properties.Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue)).ToList();
                    if (modificadas.Count == 0 || modificadas.All(p => DeSesion.Contains(p.Metadata.Name)))
                    {
                        if (!modificadas.Any(p => p.Metadata.Name == nameof(Usuario.PasswordHash)))
                        {
                            continue;
                        }
                    }

                    var visibles = modificadas.Where(p => !Excluidas.Contains(p.Metadata.Name) && !DeSesion.Contains(p.Metadata.Name)).ToList();
                    var anteriores = visibles.ToDictionary(p => p.Metadata.Name, p => p.OriginalValue);
                    var nuevos = visibles.ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);
                    if (modificadas.Any(p => p.Metadata.Name == nameof(Usuario.PasswordHash)))
                    {
                        nuevos["Clave"] = "(cambiada)";
                    }

                    pendientes.Add(new Pendiente(entrada, AccionModificacion(entrada), entidad, Clave(entrada), Serializar(anteriores), Serializar(nuevos)));
                    break;
            }
        }
    }

    private DbContext? Preparar(DbContext? contexto)
    {
        if (guardandoAuditoria || contexto is null || pendientes is not { Count: > 0 } lista)
        {
            pendientes = null;
            return null;
        }

        var ahora = DateTime.Now;
        foreach (var p in lista)
        {
            var nuevos = p.Accion == AccionAuditoria.Insertar
                ? Serializar(p.Entrada.Properties.Where(x => !Excluidas.Contains(x.Metadata.Name)).ToDictionary(x => x.Metadata.Name, x => x.CurrentValue))
                : p.Nuevos;
            contexto.Set<Auditoria>().Add(new Auditoria
            {
                FechaHora = ahora,
                IdUsuario = usuario.Id,
                NombreUsuario = usuario.Nombre,
                Accion = p.Accion,
                Entidad = p.Entidad,
                IdRegistro = p.IdRegistro ?? Clave(p.Entrada),
                ValoresAnteriores = p.Anteriores,
                ValoresNuevos = nuevos,
                DireccionIp = usuario.DireccionIp
            });
        }

        pendientes = null;
        guardandoAuditoria = true;
        return contexto;
    }

    private static bool SeAudita(object entidad) => entidad switch
    {
        Auditoria or ConsultaReporte or Carga or Rechazo or Diferencia or Reporte => false,
        EntidadControlada or Stock or Movimiento or Conteo or ConteoDetalle or Parametro => true,
        Usuario or IdentityUserRole<int> => true,
        _ => false
    };

    /// <summary>Desactivar, anular, aprobar o rechazar se reconocen por el cambio de estado.</summary>
    private static AccionAuditoria AccionModificacion(EntityEntry entrada)
    {
        bool Cambio(string propiedad, object valorNuevo) =>
            entrada.Properties.FirstOrDefault(p => p.Metadata.Name == propiedad) is { IsModified: true } p
            && Equals(p.CurrentValue, valorNuevo) && !Equals(p.OriginalValue, valorNuevo);

        if (Cambio("Activo", false))
        {
            return AccionAuditoria.Desactivar;
        }

        if (entrada.Entity is Lote && Cambio(nameof(Lote.Estado), EstadoLote.Anulado))
        {
            return AccionAuditoria.Anular;
        }

        if (entrada.Entity is Usuario u && entrada.Property(nameof(Usuario.Estado)).IsModified)
        {
            var anterior = (EstadoUsuario)entrada.Property(nameof(Usuario.Estado)).OriginalValue!;
            return (anterior, u.Estado) switch
            {
                (EstadoUsuario.Pendiente, EstadoUsuario.Activo) => AccionAuditoria.Aprobar,
                (EstadoUsuario.Pendiente, EstadoUsuario.Rechazado) => AccionAuditoria.Rechazar,
                (_, EstadoUsuario.Inactivo) => AccionAuditoria.Desactivar,
                _ => AccionAuditoria.Modificar
            };
        }

        return AccionAuditoria.Modificar;
    }

    private static string? Clave(EntityEntry entrada)
    {
        var clave = entrada.Metadata.FindPrimaryKey();
        if (clave is null)
        {
            return null;
        }

        var texto = string.Join("|", clave.Properties.Select(p => Convert.ToString(entrada.Property(p.Name).CurrentValue ?? entrada.Property(p.Name).OriginalValue,
            System.Globalization.CultureInfo.InvariantCulture)));
        return texto.Length > 50 ? texto[..50] : texto;
    }

    private static string? Serializar(Dictionary<string, object?> valores) =>
        valores.Count == 0 ? null : JsonSerializer.Serialize(valores.ToDictionary(v => v.Key, v => v.Value is Enum e ? e.ToString() : v.Value), Json);
}
