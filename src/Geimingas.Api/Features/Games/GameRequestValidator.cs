using FluentValidation;
using Geimingas.Api.Data.Entities;
using Geimingas.Contracts.Games;

namespace Geimingas.Api.Features.Games;

public class GameRequestValidator : AbstractValidator<GameRequest>
{
    public static readonly DateOnly EarliestReleaseDate = new(1950, 1, 1);

    public GameRequestValidator()
    {
        RuleFor(r => r.Title)
            .NotEmpty().WithMessage("Pavadinimas privalomas.")
            .MaximumLength(Game.TitleMaxLength).WithMessage($"Pavadinimas negali būti ilgesnis nei {Game.TitleMaxLength} simbolių.");

        RuleFor(r => r.Description)
            .MaximumLength(Game.DescriptionMaxLength).WithMessage($"Aprašymas negali būti ilgesnis nei {Game.DescriptionMaxLength} simbolių.");

        RuleFor(r => r.Developer)
            .MaximumLength(Game.DeveloperMaxLength).WithMessage($"Kūrėjo pavadinimas negali būti ilgesnis nei {Game.DeveloperMaxLength} simbolių.");

        RuleFor(r => r.ReleaseDate)
            .GreaterThanOrEqualTo(EarliestReleaseDate).WithMessage($"Išleidimo data negali būti ankstesnė nei {EarliestReleaseDate:yyyy-MM-dd}.");

        RuleFor(r => r.CoverImageUrl)
            .MaximumLength(Game.CoverImageUrlMaxLength).WithMessage($"Nuoroda negali būti ilgesnė nei {Game.CoverImageUrlMaxLength} simbolių.")
            .Must(BeWebUrl).WithMessage("Viršelio nuoroda turi būti http:// arba https:// adresas.")
            .When(r => !string.IsNullOrWhiteSpace(r.CoverImageUrl));
    }

    private static bool BeWebUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
