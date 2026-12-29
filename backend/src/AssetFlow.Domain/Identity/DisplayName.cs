using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Identity;

/// <summary>Nom affiché d'un utilisateur.</summary>
public sealed record DisplayName
{
    private DisplayName(string value) => Value = value;

    public string Value { get; }

    public static DisplayName Create(string? raw) =>
        new(TextRules.Required(raw, "displayName", "Le nom affiché", 80));
}
