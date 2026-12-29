using System.Net.Http.Json;

namespace AssetFlow.Api.Tests.Support;

/// <summary>
/// Client HTTP de test. Il conserve le cookie de session comme le ferait un navigateur, et ajoute l'en-tête CSRF
/// sur les requêtes non sûres, comme le fait le client web.
/// </summary>
public sealed class TestApi(HttpClient client)
{
    private const string SessionPrefix = "af_session=";

    /// <summary>Valeur complète de l'en-tête Cookie, ou null si la session est absente.</summary>
    public string? Cookie { get; private set; }

    public Task<HttpResponseMessage> GetAsync(string url) => SendAsync(HttpMethod.Get, url, body: null);

    public Task<HttpResponseMessage> PostAsync(string url, object? body = null) => SendAsync(HttpMethod.Post, url, body);

    public Task<HttpResponseMessage> PatchAsync(string url, object body) => SendAsync(HttpMethod.Patch, url, body);

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body, bool withCsrfHeader = true)
    {
        using var request = new HttpRequestMessage(method, url);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (Cookie is not null)
        {
            request.Headers.Add("Cookie", Cookie);
        }

        if (withCsrfHeader && method != HttpMethod.Get)
        {
            request.Headers.Add("X-Requested-With", "AssetFlow");
        }

        var response = await client.SendAsync(request);
        UpdateSessionCookie(response);
        return response;
    }

    private void UpdateSessionCookie(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            return;
        }

        foreach (var cookie in cookies)
        {
            if (!cookie.StartsWith(SessionPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var value = cookie[SessionPrefix.Length..].Split(';')[0];
            Cookie = string.IsNullOrEmpty(value) ? null : SessionPrefix + value;
        }
    }
}
