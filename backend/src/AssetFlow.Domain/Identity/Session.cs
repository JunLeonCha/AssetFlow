using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Identity;

/// <summary>
/// Session serveur. Seul le HMAC du jeton est stocké ; le jeton clair ne quitte jamais le cookie du navigateur.
/// </summary>
public sealed class Session : Entity
{
    private Session()
    {
    }

    public Session(Guid id, Guid userId, string tokenHash, DateTimeOffset createdAt, DateTimeOffset expiresAt)
        : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        if (expiresAt <= createdAt)
        {
            throw new ArgumentException("L'expiration doit être postérieure à la création.", nameof(expiresAt));
        }

        UserId = userId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public bool IsActiveAt(DateTimeOffset now) => now < ExpiresAt;
}
