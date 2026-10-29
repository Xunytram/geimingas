using FluentValidation;
using Geimingas.Api.Data.Entities;
using Geimingas.Contracts.Reviews;

namespace Geimingas.Api.Features.Reviews;

public class ReviewRequestValidator : AbstractValidator<ReviewRequest>
{
    public ReviewRequestValidator()
    {
        RuleFor(r => r.Score)
            .InclusiveBetween(Review.MinScore, Review.MaxScore)
            .WithMessage($"Įvertinimas turi būti nuo {Review.MinScore} iki {Review.MaxScore}.");

        RuleFor(r => r.Title)
            .NotEmpty().WithMessage("Pavadinimas privalomas.")
            .MaximumLength(Review.TitleMaxLength).WithMessage($"Pavadinimas negali būti ilgesnis nei {Review.TitleMaxLength} simbolių.");

        RuleFor(r => r.Body)
            .MaximumLength(Review.BodyMaxLength).WithMessage($"Atsiliepimas negali būti ilgesnis nei {Review.BodyMaxLength} simbolių.");
    }
}
