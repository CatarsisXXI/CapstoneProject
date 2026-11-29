namespace SBI.Infraestructura.Seguridad;

/// <summary>Quién realiza la operación, para la auditoría (RNF10).</summary>
public interface IUsuarioActual
{
    int? Id { get; }
    string? Nombre { get; }
    string? DireccionIp { get; }
}

/// <summary>Usuario de los procesos sin sesión web (consola, inicializador, pruebas).</summary>
public sealed class UsuarioSistema : IUsuarioActual
{
    public int? Id => null;
    public string Nombre => "sistema";
    public string? DireccionIp => null;
}
