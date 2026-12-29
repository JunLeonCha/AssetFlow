using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Identity;

/// <summary>
/// Règles de robustesse du mot de passe. Le hachage est un détail d'infrastructure, pas une règle du domaine.
/// </summary>
public static class PasswordPolicy
{
    public const int MinLength = 12;
    public const int MaxLength = 128;

    public static void Ensure(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new InvalidValueException("password", "Le mot de passe est obligatoire.");
        }

        if (password.Length < MinLength)
        {
            throw new InvalidValueException("password", $"Le mot de passe doit contenir au moins {MinLength} caractères.");
        }

        if (password.Length > MaxLength)
        {
            throw new InvalidValueException("password", $"Le mot de passe ne doit pas dépasser {MaxLength} caractères.");
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidValueException("password", "Le mot de passe ne peut pas être composé uniquement d'espaces.");
        }
    }
}
