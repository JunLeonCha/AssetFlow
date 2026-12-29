using Microsoft.AspNetCore.Http;

namespace AssetFlow.Api.Http;

/// <summary>En-têtes de sécurité par défaut. L'API ne sert que du JSON : aucune page n'a besoin de script ni de cadre.</summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        headers["Cache-Control"] = "no-store";

        return next(context);
    }
}
