using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Identity;

/// <summary>Nom de l'espace de travail (l'organisation).</summary>
public sealed record WorkspaceName
{
    private WorkspaceName(string value) => Value = value;

    public string Value { get; }

    public static WorkspaceName Create(string? raw) =>
        new(TextRules.Required(raw, "workspaceName", "Le nom de l'espace", 120));
}
