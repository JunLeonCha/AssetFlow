using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;

namespace AssetFlow.Api.Http;

/// <summary>Enveloppe d'erreur stable : <c>{ "error": { code, message, requestId, fields? } }</c>.</summary>
public sealed record ApiErrorBody(ApiError Error);

public sealed record ApiError(
    string Code,
    string Message,
    string RequestId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<string, string[]>? Fields);

public static class ApiErrorWriter
{
    public static Task WriteAsync(
        HttpContext context,
        int statusCode,
        string code,
        string message,
        IReadOnlyDictionary<string, string[]>? fields = null)
    {
        context.Response.StatusCode = statusCode;
        var body = new ApiErrorBody(new ApiError(code, message, context.TraceIdentifier, fields));

        return context.Response.WriteAsJsonAsync(body, context.RequestAborted);
    }
}
