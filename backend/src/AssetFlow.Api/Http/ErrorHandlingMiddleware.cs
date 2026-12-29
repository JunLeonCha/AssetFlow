using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;

namespace AssetFlow.Api.Http;

/// <summary>Traduit les exceptions du domaine et de l'application en réponses HTTP à l'enveloppe stable.</summary>
public sealed class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception) when (!context.RequestAborted.IsCancellationRequested)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            var mapped = Map(exception);
            if (mapped.Status >= StatusCodes.Status500InternalServerError)
            {
                logger.LogError(exception, "Erreur non prévue pendant {Method} {Path}", context.Request.Method, context.Request.Path);
            }

            await ApiErrorWriter.WriteAsync(context, mapped.Status, mapped.Code, mapped.Message, mapped.Fields);
        }
    }

    private static MappedError Map(Exception exception) => exception switch
    {
        InvalidValueException invalid => new MappedError(
            StatusCodes.Status400BadRequest,
            "VALIDATION_ERROR",
            invalid.Message,
            new Dictionary<string, string[]> { [invalid.Field] = [invalid.Message] }),
        BusinessRuleViolationException rule => new MappedError(StatusCodes.Status409Conflict, rule.Code, rule.Message),
        NotFoundException notFound => new MappedError(StatusCodes.Status404NotFound, "NOT_FOUND", notFound.Message),
        ForbiddenException forbidden => new MappedError(StatusCodes.Status403Forbidden, "FORBIDDEN", forbidden.Message),
        UnauthorizedException unauthorized => new MappedError(StatusCodes.Status401Unauthorized, unauthorized.Code, unauthorized.Message),
        ConflictException conflict => new MappedError(StatusCodes.Status409Conflict, conflict.Code, conflict.Message),
        BadHttpRequestException { StatusCode: StatusCodes.Status413RequestEntityTooLarge } => new MappedError(
            StatusCodes.Status413RequestEntityTooLarge,
            "PAYLOAD_TOO_LARGE",
            "Le corps de la requête dépasse la taille autorisée."),
        BadHttpRequestException => new MappedError(
            StatusCodes.Status400BadRequest,
            "INVALID_REQUEST",
            "Requête mal formée ou valeur inattendue."),
        _ => new MappedError(
            StatusCodes.Status500InternalServerError,
            "INTERNAL_ERROR",
            "Une erreur inattendue est survenue."),
    };

    private sealed record MappedError(
        int Status,
        string Code,
        string Message,
        IReadOnlyDictionary<string, string[]>? Fields = null);
}
