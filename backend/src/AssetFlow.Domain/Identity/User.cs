using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Identity;

/// <summary>Compte utilisateur. Le rattachement à un espace se fait par <see cref="Membership"/>.</summary>
public sealed class User : Entity
{
    private User()
    {
    }

    public User(Guid id, Email email, DisplayName displayName, string passwordHash, DateTimeOffset createdAt)
        : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        Email = email;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public Email Email { get; private set; } = null!;

    public DisplayName DisplayName { get; private set; } = null!;

    public string PasswordHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }
}
