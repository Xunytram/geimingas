namespace Geimingas.Contracts.Reviews;

public record ReviewResponse(
    int Id,
    int GameId,
    int Score,
    string Title,
    string? Body,
    int AuthorId,
    string Author,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<Link> Links);
