namespace AssetFlow.Domain.Common;

/// <summary>Règles communes aux textes courts : espaces retirés, longueur bornée.</summary>
public static class TextRules
{
    /// <summary>Texte obligatoire. Lève <see cref="InvalidValueException"/> s'il est vide après normalisation.</summary>
    public static string Required(string? raw, string field, string label, int maxLength)
    {
        var value = raw?.Trim() ?? string.Empty;
        if (value.Length == 0)
        {
            throw new InvalidValueException(field, $"{label} est obligatoire.");
        }

        EnsureMaxLength(value, field, label, maxLength);
        return value;
    }

    /// <summary>Texte facultatif. Renvoie null si le texte est absent ou vide après normalisation.</summary>
    public static string? Optional(string? raw, string field, string label, int maxLength)
    {
        var value = raw?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        EnsureMaxLength(value, field, label, maxLength);
        return value;
    }

    private static void EnsureMaxLength(string value, string field, string label, int maxLength)
    {
        if (value.Length > maxLength)
        {
            throw new InvalidValueException(field, $"{label} ne doit pas dépasser {maxLength} caractères.");
        }
    }
}
