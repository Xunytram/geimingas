namespace Geimingas.Contracts.Games;

/// <summary>Body for creating (POST) or replacing (PUT) a game. The genre comes from the URL.</summary>
public record GameRequest(
    string Title,
    string? Description,
    string? Developer,
    DateOnly? ReleaseDate,
    string? CoverImageUrl);
