using FluentValidation;
using Geimingas.Api.Data.Entities;
using Geimingas.Contracts.Genres;

namespace Geimingas.Api.Features.Genres;

public class GenreRequestValidator : AbstractValidator<GenreRequest>
{
    public GenreRequestValidator()
    {
        RuleFor(r => r.Name)
            .NotEmpty().WithMessage("Pavadinimas privalomas.")
            .MaximumLength(Genre.NameMaxLength).WithMessage($"Pavadinimas negali būti ilgesnis nei {Genre.NameMaxLength} simbolių.");

        RuleFor(r => r.Description)
            .MaximumLength(Genre.DescriptionMaxLength).WithMessage($"Aprašymas negali būti ilgesnis nei {Genre.DescriptionMaxLength} simbolių.");
    }
}
