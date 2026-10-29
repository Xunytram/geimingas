namespace Geimingas.Contracts.Reviews;

/// <summary>Body for writing (POST) or replacing (PUT) a review. Score is 1–10.</summary>
public record ReviewRequest(int Score, string Title, string? Body);
