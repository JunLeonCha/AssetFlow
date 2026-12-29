using Microsoft.AspNetCore.Http;

namespace AssetFlow.Api.Http;

/// <summary>
/// Protection CSRF par en-tête : un formulaire ou une requête cross-site simple ne peut pas poser
/// <c>X-Requested-With</c> sans préflight CORS, que l'API refuse pour les origines non autorisées.
/// </summary>
public sealed class CsrfProtectionMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Requested-With";

    public async Task InvokeAsync(HttpContext context)
    {
        var isUnsafe = HttpMethods.IsPost(context.Request.Method)
            || HttpMethods.IsPatch(context.Request.Method)
            || HttpMethods.IsPut(context.Request.Method)
            || HttpMethods.IsDelete(context.Request.Method);

        if (isUnsafe
            && context.Request.Path.StartsWithSegments("/api")
            && !context.Request.Headers.ContainsKey(HeaderName))
        {
            await ApiErrorWriter.WriteAsync(
                context,
                StatusCodes.Status403Forbidden,
                "CSRF_HEADER_MISSING",
                $"L'en-tête {HeaderName} est requis pour cette opération.");
            return;
        }

        await next(context);
    }
}
