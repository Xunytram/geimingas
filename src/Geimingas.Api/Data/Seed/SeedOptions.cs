using System.ComponentModel.DataAnnotations;

namespace Geimingas.Api.Data.Seed;

public class SeedOptions
{
    public const string SectionName = "Seed";

    /// <summary>Fill an empty database with demo data on startup.</summary>
    public bool Enabled { get; set; }

    /// <summary>Password for every demo account. Override it outside local development.</summary>
    [Required, MinLength(8)] public string DemoPassword { get; set; } = "Geimingas123!";
}
