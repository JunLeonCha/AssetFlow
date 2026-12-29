namespace AssetFlow.Domain.Identity;

/// <summary>
/// Appartenance d'un utilisateur à un espace. Elle appartient à l'agrégat <see cref="Organization"/> :
/// seul l'agrégat la crée ou change son rôle.
/// </summary>
public sealed class Membership
{
    private Membership()
    {
    }

    internal Membership(Guid organizationId, Guid userId, Role role, DateTimeOffset joinedAt)
    {
        OrganizationId = organizationId;
        UserId = userId;
        Role = role;
        JoinedAt = joinedAt;
    }

    public Guid OrganizationId { get; private set; }

    public Guid UserId { get; private set; }

    public Role Role { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }

    internal void ChangeRole(Role role) => Role = role;
}
