namespace AssetFlow.Domain.Identity;

/// <summary>
/// Rôle d'un membre d'un espace. L'ordre compte : un rôle inclut les droits des rôles qui le précèdent.
/// </summary>
public enum Role
{
    /// <summary>Collaborateur : ne voit que ses propres emprunts.</summary>
    Member = 0,

    /// <summary>Gestionnaire : gère l'inventaire et les prêts.</summary>
    Manager = 1,

    /// <summary>Administrateur : gestionnaire, plus la gestion des comptes et des rôles.</summary>
    Admin = 2,
}

public static class RoleExtensions
{
    public static bool IsAtLeast(this Role role, Role required) => role >= required;
}
