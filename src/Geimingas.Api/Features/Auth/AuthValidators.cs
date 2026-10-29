using FluentValidation;
using Geimingas.Api.Data.Entities;
using Geimingas.Contracts.Auth;

namespace Geimingas.Api.Features.Auth;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;

    public RegisterRequestValidator()
    {
        RuleFor(r => r.UserName)
            .NotEmpty().WithMessage("Naudotojo vardas privalomas.")
            .Length(3, User.UserNameMaxLength).WithMessage($"Naudotojo vardas turi būti nuo 3 iki {User.UserNameMaxLength} simbolių.")
            .Matches(@"^[\p{L}\p{N}._-]+$").WithMessage("Naudotojo vardą gali sudaryti tik raidės, skaičiai ir simboliai . _ -");

        RuleFor(r => r.Email)
            .NotEmpty().WithMessage("El. paštas privalomas.")
            .EmailAddress().WithMessage("Neteisingas el. pašto adresas.")
            .MaximumLength(User.EmailMaxLength).WithMessage($"El. paštas negali būti ilgesnis nei {User.EmailMaxLength} simbolių.");

        RuleFor(r => r.Password)
            .NotEmpty().WithMessage("Slaptažodis privalomas.")
            .Length(PasswordMinLength, PasswordMaxLength).WithMessage($"Slaptažodis turi būti nuo {PasswordMinLength} iki {PasswordMaxLength} simbolių.");
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(r => r.UserName).NotEmpty().WithMessage("Naudotojo vardas privalomas.");
        RuleFor(r => r.Password).NotEmpty().WithMessage("Slaptažodis privalomas.");
    }
}
