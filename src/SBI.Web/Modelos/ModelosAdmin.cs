using System.ComponentModel.DataAnnotations;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Administracion;

namespace SBI.Web.Modelos;

/// <summary>Formulario de solicitud pública de cuenta (HU16 CA1).</summary>
public sealed class RegistroModelo
{
    [Required(ErrorMessage = "Escribe el nombre de usuario.")]
    [StringLength(40, MinimumLength = 3, ErrorMessage = "El usuario debe tener entre 3 y 40 caracteres.")]
    [RegularExpression(@"^[a-zA-Z0-9._@-]+$", ErrorMessage = "Usa solo letras sin tildes, números y . - _ @")]
    [Display(Name = "Usuario")]
    public string Usuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe tu nombre completo.")]
    [StringLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    [Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe tu correo.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [StringLength(256)]
    [Display(Name = "Correo")]
    public string Correo { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Área")]
    public string? Area { get; set; }

    [StringLength(80)]
    [Display(Name = "Cargo")]
    public string? Cargo { get; set; }

    [StringLength(300)]
    [Display(Name = "Motivo de la solicitud")]
    public string? Motivo { get; set; }

    [Required(ErrorMessage = "Escribe una contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Clave { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Clave), ErrorMessage = "La confirmación no coincide con la contraseña.")]
    [Display(Name = "Confirma la contraseña")]
    public string Confirmacion { get; set; } = string.Empty;
}

/// <summary>Alta directa o edición de un usuario por el administrador (HU15, HU16 CA4).</summary>
public sealed class UsuarioFormulario
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Escribe el nombre de usuario.")]
    [StringLength(40, MinimumLength = 3, ErrorMessage = "El usuario debe tener entre 3 y 40 caracteres.")]
    [RegularExpression(@"^[a-zA-Z0-9._@-]+$", ErrorMessage = "Usa solo letras sin tildes, números y . - _ @")]
    [Display(Name = "Usuario")]
    public string Usuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe el nombre completo.")]
    [StringLength(120)]
    [Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe el correo.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [Display(Name = "Correo")]
    public string Correo { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Área")]
    public string? Area { get; set; }

    [StringLength(80)]
    [Display(Name = "Cargo")]
    public string? Cargo { get; set; }

    [Display(Name = "Perfil")]
    public string? Perfil { get; set; }

    [Display(Name = "Estado")]
    public EstadoUsuario Estado { get; set; } = EstadoUsuario.Activo;

    [DataType(DataType.Password)]
    [Display(Name = "Contraseña temporal")]
    public string? Clave { get; set; }

    public DatosUsuario ADatos() => new(Usuario, NombreCompleto, Correo, Area, Cargo, Perfil, Estado, Clave: Clave);
}

public sealed record UsuariosModelo(IReadOnlyList<FilaUsuario> Usuarios, IReadOnlyList<string> Perfiles, string? Perfil, EstadoUsuario? Estado, string? Q,
    int Pendientes);

public sealed record UsuarioEdicionModelo(UsuarioFormulario Formulario, FilaUsuario? Usuario, IReadOnlyList<string> Perfiles);

public sealed record SolicitudesModelo(IReadOnlyList<FilaUsuario> Pendientes, IReadOnlyList<string> Perfiles);

public sealed record UsuariosReporteModelo(IReadOnlyList<FilaUsuario> Usuarios, IReadOnlyList<string> Perfiles, string? Perfil, EstadoUsuario? Estado);
