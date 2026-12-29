using System.Text.RegularExpressions;
using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Identity;

/// <summary>Adresse e-mail normalisée (minuscules, sans espaces autour).</summary>
public sealed partial record Email
{
    private const int MaxLength = 254;

    private Email(string value) => Value = value;

    public string Value { get; }

    public static Email Create(string? raw)
    {
        var value = Normalize(raw);
        if (value.Length == 0)
        {
            throw new InvalidValueException("email", "L'adresse e-mail est obligatoire.");
        }

        if (value.Length > MaxLength || !EmailPattern().IsMatch(value))
        {
            throw new InvalidValueException("email", "L'adresse e-mail n'est pas valide.");
        }

        return new Email(value);
    }

    /// <summary>Forme canonique, utilisée aussi pour la recherche à la connexion.</summary>
    public static string Normalize(string? raw) => raw?.Trim().ToLowerInvariant() ?? string.Empty;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}
