using System.Text.Encodings.Web;
using System.Text.Json;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Datos;
using SBI.Infraestructura.Seguridad;

namespace SBI.Infraestructura.Trazabilidad;

/// <summary>Registro explícito de eventos que no son cambios de datos: inicios de sesión, intentos fallidos,
/// bloqueos y cambios de la matriz de permisos.</summary>
public sealed class AuditoriaServicio(SbiDbContext db, IUsuarioActual usuarioActual)
{
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public async Task RegistrarAsync(AccionAuditoria accion, string entidad, string? idRegistro, object? anteriores = null, object? nuevos = null,
        int? idUsuario = null, string? nombreUsuario = null, CancellationToken ct = default)
    {
        db.Auditorias.Add(new Auditoria
        {
            FechaHora = DateTime.Now,
            IdUsuario = idUsuario ?? usuarioActual.Id,
            NombreUsuario = nombreUsuario ?? usuarioActual.Nombre,
            Accion = accion,
            Entidad = entidad,
            IdRegistro = idRegistro is { Length: > 50 } ? idRegistro[..50] : idRegistro,
            ValoresAnteriores = anteriores is null ? null : JsonSerializer.Serialize(anteriores, Json),
            ValoresNuevos = nuevos is null ? null : JsonSerializer.Serialize(nuevos, Json),
            DireccionIp = usuarioActual.DireccionIp
        });
        await db.SaveChangesAsync(ct);
    }
}
