namespace Geimingas.Contracts.Genres;

/// <summary>Body for creating (POST) or replacing (PUT) a genre.</summary>
public record GenreRequest(string Name, string? Description);
