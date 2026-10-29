namespace Geimingas.Contracts.Dashboard;

/// <summary>Home page data assembled from genres, games, reviews and users.</summary>
public record DashboardResponse(
    DashboardStats Stats,
    IReadOnlyList<TopRatedGame> TopRatedGames,
    IReadOnlyList<LatestReview> LatestReviews,
    IReadOnlyList<Link> Links);

public record DashboardStats(int GenreCount, int GameCount, int ReviewCount, int UserCount);

public record TopRatedGame(
    int Id,
    int GenreId,
    string GenreName,
    string Title,
    string? CoverImageUrl,
    double AverageScore,
    int ReviewCount,
    IReadOnlyList<Link> Links);

public record LatestReview(
    int Id,
    int GenreId,
    int GameId,
    string GameTitle,
    string Author,
    int Score,
    string Title,
    DateTimeOffset CreatedAt,
    IReadOnlyList<Link> Links);
