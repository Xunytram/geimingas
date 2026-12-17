using System.Net;
using System.Net.Http.Headers;

namespace Geimingas.Client.Services;

/// <summary>
/// Adds "Authorization: Bearer &lt;JWT&gt;" to every API request. When the access token has
/// expired (401), it refreshes the token once and repeats the request, so the user does not
/// have to log in again every 15 minutes.
/// </summary>
public sealed class AuthHeaderHandler(AuthService auth) : DelegatingHandler(new HttpClientHandler())
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (auth.AccessToken is null)
        {
            return await base.SendAsync(request, ct);
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var response = await base.SendAsync(request, ct);
        if (response.StatusCode != HttpStatusCode.Unauthorized || !await auth.RefreshAsync())
        {
            return response;
        }

        response.Dispose();
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return await base.SendAsync(request, ct);
    }
}
