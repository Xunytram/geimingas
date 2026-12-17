using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Geimingas.Contracts;

namespace Geimingas.Client.Services;

/// <summary>
/// Thin wrapper over HttpClient for the REST API: reads JSON on success and throws
/// <see cref="ApiException"/> (with the server's Lithuanian message) on any error status.
/// </summary>
public sealed class Api(HttpClient http)
{
    public async Task<T> GetAsync<T>(string url) => await ReadAsync<T>(() => http.GetAsync(url));

    public async Task<T> PostAsync<T>(string url, object body) => await ReadAsync<T>(() => http.PostAsJsonAsync(url, body));

    public async Task<T> PutAsync<T>(string url, object body) => await ReadAsync<T>(() => http.PutAsJsonAsync(url, body));

    public async Task DeleteAsync(string url)
    {
        using var _ = await SendAsync(() => http.DeleteAsync(url));
    }

    /// <summary>Builds "path?a=1&amp;b=x", skipping empty values.</summary>
    public static string Url(string path, params (string Name, object? Value)[] query)
    {
        var parts = query
            .Select(q => (q.Name, Value: q.Value switch
            {
                null => null,
                DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                var v => v.ToString(),
            }))
            .Where(q => !string.IsNullOrWhiteSpace(q.Value))
            .Select(q => $"{q.Name}={Uri.EscapeDataString(q.Value!)}");
        var queryString = string.Join("&", parts);
        return queryString.Length == 0 ? path : $"{path}?{queryString}";
    }

    private static async Task<T> ReadAsync<T>(Func<Task<HttpResponseMessage>> send)
    {
        using var response = await SendAsync(send);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> send)
    {
        HttpResponseMessage response;
        try
        {
            response = await send();
        }
        catch (HttpRequestException)
        {
            throw new ApiException(0, "Nepavyko susisiekti su serveriu. Patikrinkite interneto ryšį.");
        }

        await EnsureSuccessAsync(response);
        return response;
    }

    public static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        Problem? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<Problem>();
        }
        catch (Exception)
        {
            // Not a problem+json body: fall back to a message based on the status code.
        }
        response.Dispose();

        var status = (int)response.StatusCode;
        throw new ApiException(status, problem?.Detail ?? DefaultMessage(response.StatusCode), problem?.Errors);
    }

    private static string DefaultMessage(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized => "Prisijunkite, kad galėtumėte tai atlikti.",
        HttpStatusCode.Forbidden => "Neturite teisės atlikti šio veiksmo.",
        HttpStatusCode.NotFound => "Įrašas nerastas. Galbūt jis jau pašalintas.",
        HttpStatusCode.Conflict => "Veiksmas prieštarauja esamiems duomenims.",
        HttpStatusCode.UnprocessableEntity => "Patikrinkite pažymėtus laukus.",
        _ => "Įvyko klaida. Bandykite dar kartą.",
    };

    /// <summary>The fields of an RFC 9457 problem response that the UI shows.</summary>
    private sealed record Problem(string? Title, string? Detail, Dictionary<string, string[]>? Errors);
}

public sealed class ApiException(int status, string message, Dictionary<string, string[]>? errors = null) : Exception(message)
{
    public int Status { get; } = status;

    private readonly Dictionary<string, string[]> _errors =
        new(errors ?? new Dictionary<string, string[]>(), StringComparer.OrdinalIgnoreCase);

    public bool HasFieldErrors => _errors.Count > 0;

    /// <summary>The 422 validation message for a request field, e.g. "Title".</summary>
    public string? ErrorFor(string field) => _errors.TryGetValue(field, out var messages) ? string.Join(" ", messages) : null;
}

public static class LinkExtensions
{
    /// <summary>The API only includes "update"/"delete" links when the current user may do that.</summary>
    public static bool Allows(this IReadOnlyList<Link> links, string rel) => links.Any(l => l.Rel == rel);
}
