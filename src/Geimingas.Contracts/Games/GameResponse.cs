namespace Geimingas.Contracts.Games;

public record GameResponse(
    int Id,
    int GenreId,
    string Title,
    string? Description,
    string? Developer,
    DateOnly? ReleaseDate,
    string? CoverImageUrl,
    double? AverageScore,
    int ReviewCount,
    int CreatedById,
    string CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<Link> Links);
