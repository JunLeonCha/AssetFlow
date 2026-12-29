using System.Text.RegularExpressions;
using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Inventory;

/// <summary>Code d'inventaire, unique par organisation (AS-07). Normalisé en majuscules.</summary>
public sealed partial record InventoryCode
{
    private const int MaxLength = 64;

    private InventoryCode(string value) => Value = value;

    public string Value { get; }

    public static InventoryCode Create(string? raw)
    {
        var value = raw?.Trim().ToUpperInvariant() ?? string.Empty;
        if (value.Length == 0)
        {
            throw new InvalidValueException("inventoryCode", "Le code d'inventaire est obligatoire.");
        }

        if (value.Length > MaxLength)
        {
            throw new InvalidValueException("inventoryCode", $"Le code d'inventaire ne doit pas dépasser {MaxLength} caractères.");
        }

        if (!CodePattern().IsMatch(value))
        {
            throw new InvalidValueException(
                "inventoryCode",
                "Le code d'inventaire ne peut contenir que des lettres, des chiffres, des tirets, des points ou des tirets bas.");
        }

        return new InventoryCode(value);
    }

    [GeneratedRegex("^[A-Z0-9][A-Z0-9._-]*$")]
    private static partial Regex CodePattern();
}
