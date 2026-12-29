using Microsoft.AspNetCore.Http;

namespace AssetFlow.Api.Auth;

/// <summary>Cookie de session : HttpOnly, SameSite=Lax, Secure hors développement local.</summary>
public static class SessionCookie
{
    public const string Name = "af_session";

    public static void Issue(HttpContext context, string token, DateTimeOffset expiresAt, bool secure) =>
        context.Response.Cookies.Append(Name, token, Options(secure, expiresAt));

    public static void Clear(HttpContext context, bool secure) =>
        context.Response.Cookies.Delete(Name, Options(secure, expiresAt: null));

    private static CookieOptions Options(bool secure, DateTimeOffset? expiresAt) => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Secure = secure,
        Path = "/",
        Expires = expiresAt,
    };
}
