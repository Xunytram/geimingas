namespace Geimingas.Api.Data.Entities;

public class Genre
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public List<Game> Games { get; set; } = [];
}
