namespace Geimingas.Api.Data.Entities;

public class Review
{
    public const int MinScore = 1;
    public const int MaxScore = 10;
    public const int TitleMaxLength = 200;
    public const int BodyMaxLength = 4000;

    public int Id { get; set; }
    public int GameId { get; set; }
    public Game Game { get; set; } = null!;
    public int AuthorId { get; set; }
    public User Author { get; set; } = null!;
    public int Score { get; set; }
    public required string Title { get; set; }
    public string? Body { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
