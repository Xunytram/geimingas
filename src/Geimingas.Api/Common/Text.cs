namespace Geimingas.Api.Common;

public static class Text
{
    /// <summary>Trims optional text and turns empty or whitespace-only values into null.</summary>
    public static string? NullIfBlank(this string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
