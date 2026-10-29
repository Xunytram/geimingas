namespace Geimingas.Api.Data.Entities;

public class Game
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 4000;
    public const int DeveloperMaxLength = 200;
    public const int CoverImageUrlMaxLength = 500;

    public int Id { get; set; }
    public int GenreId { get; set; }
    public Genre Genre { get; set; } = null!;
    public required string Title { get; set; }
    public string? Description { get; set; }
    public string? Developer { get; set; }
    public DateOnly? ReleaseDate { get; set; }
    public string? CoverImageUrl { get; set; }
    public int CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public List<Review> Reviews { get; set; } = [];
}
