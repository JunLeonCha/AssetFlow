using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AssetFlow.Api.Http;

/// <summary>Expose l'identifiant de requête (en-tête <c>X-Request-Id</c>) et l'ajoute à chaque entrée de journal.</summary>
public sealed class RequestContextMiddleware(RequestDelegate next, ILogger<RequestContextMiddleware> logger)
{
    public const string HeaderName = "X-Request-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = context.TraceIdentifier;
        context.Response.Headers[HeaderName] = requestId;

        using var scope = logger.BeginScope(new Dictionary<string, object> { ["requestId"] = requestId });
        await next(context);
    }
}
