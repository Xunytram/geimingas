namespace Geimingas.Api.Data.Entities;

public class Genre
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 1000;

    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public List<Game> Games { get; set; } = [];
}
