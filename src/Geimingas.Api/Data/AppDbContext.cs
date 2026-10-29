using Geimingas.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Geimingas.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>(e =>
        {
            e.Property(u => u.UserName).HasMaxLength(User.UserNameMaxLength);
            e.Property(u => u.Email).HasMaxLength(User.EmailMaxLength);
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(u => u.UserName).IsUnique();
            e.HasIndex(u => u.Email).IsUnique();
        });

        model.Entity<RefreshToken>(e =>
        {
            e.Property(t => t.TokenHash).HasMaxLength(128);
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasIndex(t => t.FamilyId);
            e.HasOne(t => t.User).WithMany(u => u.RefreshTokens).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Genre>(e =>
        {
            e.Property(g => g.Name).HasMaxLength(Genre.NameMaxLength);
            e.Property(g => g.Description).HasMaxLength(Genre.DescriptionMaxLength);
            e.HasIndex(g => g.Name).IsUnique();
        });

        model.Entity<Game>(e =>
        {
            e.Property(g => g.Title).HasMaxLength(Game.TitleMaxLength);
            e.Property(g => g.Description).HasMaxLength(Game.DescriptionMaxLength);
            e.Property(g => g.Developer).HasMaxLength(Game.DeveloperMaxLength);
            e.Property(g => g.CoverImageUrl).HasMaxLength(Game.CoverImageUrlMaxLength);
            // A genre that still has games cannot be deleted (the API returns 409).
            e.HasOne(g => g.Genre).WithMany(g => g.Games).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(g => g.CreatedBy).WithMany().OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Review>(e =>
        {
            e.Property(r => r.Title).HasMaxLength(Review.TitleMaxLength);
            e.Property(r => r.Body).HasMaxLength(Review.BodyMaxLength);
            e.ToTable(t => t.HasCheckConstraint(
                "CK_Reviews_Score", $"\"Score\" BETWEEN {Review.MinScore} AND {Review.MaxScore}"));
            // One review per user per game.
            e.HasIndex(r => new { r.GameId, r.AuthorId }).IsUnique();
            e.HasOne(r => r.Game).WithMany(g => g.Reviews).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Author).WithMany().OnDelete(DeleteBehavior.Restrict);
        });
    }
}
