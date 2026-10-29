namespace Geimingas.Contracts.Genres;

public record GenreResponse(
    int Id,
    string Name,
    string? Description,
    int GameCount,
    DateTimeOffset CreatedAt,
    IReadOnlyList<Link> Links);
