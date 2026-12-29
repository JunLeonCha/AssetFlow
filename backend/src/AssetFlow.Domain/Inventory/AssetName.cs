using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Inventory;

/// <summary>Nom de l'actif, par exemple « Ordinateur portable 14 pouces ».</summary>
public sealed record AssetName
{
    private AssetName(string value) => Value = value;

    public string Value { get; }

    public static AssetName Create(string? raw) =>
        new(TextRules.Required(raw, "name", "Le nom", 160));
}
