using Microsoft.AspNetCore.Identity;

namespace SBI.Infraestructura.Identidad;

/// <summary>Mensajes de ASP.NET Core Identity en español.</summary>
public sealed class ErroresIdentidad : IdentityErrorDescriber
{
    private static IdentityError Error(string codigo, string descripcion) => new() { Code = codigo, Description = descripcion };

    public override IdentityError DefaultError() => Error(nameof(DefaultError), "Ocurrió un error inesperado.");
    public override IdentityError ConcurrencyFailure() => Error(nameof(ConcurrencyFailure), "Otro usuario modificó el registro. Recarga la página e inténtalo de nuevo.");
    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "La contraseña actual no es correcta.");
    public override IdentityError InvalidToken() => Error(nameof(InvalidToken), "El enlace o código no es válido.");
    public override IdentityError LoginAlreadyAssociated() => Error(nameof(LoginAlreadyAssociated), "Ya existe un usuario con este inicio de sesión.");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), $"El nombre de usuario «{userName}» no es válido: usa solo letras, números y . - _ @");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), $"El correo «{email}» no es válido.");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), $"El nombre de usuario «{userName}» ya está registrado.");
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), $"El correo «{email}» ya está registrado.");
    public override IdentityError InvalidRoleName(string? role) => Error(nameof(InvalidRoleName), $"El nombre de perfil «{role}» no es válido.");
    public override IdentityError DuplicateRoleName(string role) => Error(nameof(DuplicateRoleName), $"El perfil «{role}» ya existe.");
    public override IdentityError UserAlreadyHasPassword() => Error(nameof(UserAlreadyHasPassword), "El usuario ya tiene una contraseña.");
    public override IdentityError UserLockoutNotEnabled() => Error(nameof(UserLockoutNotEnabled), "El bloqueo no está habilitado para este usuario.");
    public override IdentityError UserAlreadyInRole(string role) => Error(nameof(UserAlreadyInRole), $"El usuario ya tiene el perfil «{role}».");
    public override IdentityError UserNotInRole(string role) => Error(nameof(UserNotInRole), $"El usuario no tiene el perfil «{role}».");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"La contraseña debe tener al menos {length} caracteres.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars), $"La contraseña debe tener al menos {uniqueChars} caracteres distintos.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "La contraseña debe tener al menos un símbolo (por ejemplo, ! * - _).");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "La contraseña debe tener al menos un número.");
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "La contraseña debe tener al menos una letra minúscula.");
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "La contraseña debe tener al menos una letra mayúscula.");
}
