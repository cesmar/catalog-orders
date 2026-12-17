using FluentValidation;

namespace CatalogOrders.Application.Auth;

internal sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    // Same length as Sec.AppUser.UserName. BCrypt ignores anything beyond 72 bytes of the password.
    private const int UserNameMaxLength = 50;
    private const int PasswordMaxLength = 72;

    public LoginRequestValidator()
    {
        RuleFor(x => x.UserName)
            .NotEmpty().WithMessage("El usuario es obligatorio.")
            .MaximumLength(UserNameMaxLength).WithMessage($"El usuario no puede superar {UserNameMaxLength} caracteres.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MaximumLength(PasswordMaxLength).WithMessage($"La contraseña no puede superar {PasswordMaxLength} caracteres.");
    }
}
