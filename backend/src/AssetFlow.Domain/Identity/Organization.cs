using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Identity;

/// <summary>
/// Espace de travail, racine de l'agrégat des appartenances. Garantit qu'il reste toujours au moins un administrateur.
/// </summary>
public sealed class Organization : Entity
{
    private readonly List<Membership> _memberships = [];

    private Organization()
    {
    }

    public Organization(Guid id, WorkspaceName name, DateTimeOffset createdAt) : base(id)
    {
        Name = name;
        CreatedAt = createdAt;
    }

    public WorkspaceName Name { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyList<Membership> Memberships => _memberships;

    public Membership AddMember(Guid userId, Role role, DateTimeOffset joinedAt)
    {
        if (FindMembership(userId) is not null)
        {
            throw new BusinessRuleViolationException("ALREADY_MEMBER", "Ce collaborateur fait déjà partie de l'espace.");
        }

        var membership = new Membership(Id, userId, role, joinedAt);
        _memberships.Add(membership);
        return membership;
    }

    /// <summary>
    /// Change le rôle d'un membre existant. L'appelant vérifie au préalable que le membre existe.
    /// </summary>
    public void ChangeMemberRole(Guid userId, Role newRole)
    {
        var membership = FindMembership(userId)
            ?? throw new InvalidOperationException("Le membre doit exister avant de changer son rôle.");

        var demotesLastAdmin = membership.Role == Role.Admin
            && newRole != Role.Admin
            && _memberships.Count(m => m.Role == Role.Admin) == 1;

        if (demotesLastAdmin)
        {
            throw new BusinessRuleViolationException(
                "LAST_ADMIN_REQUIRED",
                "Un espace doit conserver au moins un administrateur.");
        }

        membership.ChangeRole(newRole);
    }

    public Membership? FindMembership(Guid userId) => _memberships.Find(m => m.UserId == userId);
}
