using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Inventory;

/// <summary>Catégorie facultative de l'actif, par exemple « Informatique ».</summary>
public sealed record AssetCategory
{
    private AssetCategory(string value) => Value = value;

    public string Value { get; }

    /// <summary>Renvoie null si la catégorie est absente ou vide.</summary>
    public static AssetCategory? Create(string? raw) =>
        TextRules.Optional(raw, "category", "La catégorie", 60) is { } value ? new AssetCategory(value) : null;
}
