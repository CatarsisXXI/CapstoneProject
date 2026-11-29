using Microsoft.AspNetCore.Identity;
using SBI.Dominio.Enumeraciones;

namespace SBI.Infraestructura.Identidad;

/// <summary>seg.usuario: usuario de ASP.NET Core Identity con los datos del registro (HU16).</summary>
public class Usuario : IdentityUser<int>
{
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Area { get; set; }
    public string? Cargo { get; set; }
    public EstadoUsuario Estado { get; set; } = EstadoUsuario.Pendiente;
    public string? MotivoSolicitud { get; set; }
    public string? MotivoRechazo { get; set; }
    public bool DebeCambiarClave { get; set; }
    public DateTime FechaRegistro { get; set; }
    public DateTime? FechaAprobacion { get; set; }
    public int? IdAprobadoPor { get; set; }
    public DateTime? UltimoAcceso { get; set; }
}

/// <summary>seg.rol: perfil de acceso. Los seis perfiles del sistema no se eliminan.</summary>
public class Rol : IdentityRole<int>
{
    public string? Descripcion { get; set; }
    public bool EsSistema { get; set; }
    public int Orden { get; set; }
}
