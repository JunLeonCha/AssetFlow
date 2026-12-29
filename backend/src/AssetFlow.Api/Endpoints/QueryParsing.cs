using AssetFlow.Domain.Common;

namespace AssetFlow.Api.Endpoints;

internal static class QueryParsing
{
    /// <summary>Lit un enum de requête sans tenir compte de la casse. Une valeur inconnue est une erreur de validation.</summary>
    public static T? ParseOptionalEnum<T>(string? raw, string field) where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        if (Enum.TryParse<T>(raw, ignoreCase: true, out var value) && Enum.IsDefined(value))
        {
            return value;
        }

        throw new InvalidValueException(field, $"Valeur inconnue : {raw}.");
    }
}
