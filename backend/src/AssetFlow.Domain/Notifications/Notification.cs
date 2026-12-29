using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Notifications;

/// <summary>Notification in-app adressée à un utilisateur de l'espace. La clé de déduplication rend la génération idempotente.</summary>
public sealed class Notification : Entity
{
    public const int MaxMessageLength = 300;
    public const int MaxDedupeKeyLength = 200;

    private Notification()
    {
    }

    private Notification(
        Guid id,
        Guid organizationId,
        Guid recipientId,
        NotificationKind kind,
        string message,
        string dedupeKey,
        DateTimeOffset createdAt) : base(id)
    {
        OrganizationId = organizationId;
        RecipientId = recipientId;
        Kind = kind;
        Message = message;
        DedupeKey = dedupeKey;
        CreatedAt = createdAt;
    }

    public Guid OrganizationId { get; private set; }

    public Guid RecipientId { get; private set; }

    public NotificationKind Kind { get; private set; }

    public string Message { get; private set; } = string.Empty;

    public string DedupeKey { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ReadAt { get; private set; }

    public bool IsRead => ReadAt is not null;

    public static Notification Create(
        Guid id,
        Guid organizationId,
        Guid recipientId,
        NotificationKind kind,
        string message,
        string dedupeKey,
        DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(dedupeKey);

        if (message.Length > MaxMessageLength)
        {
            throw new ArgumentException($"Le message ne doit pas dépasser {MaxMessageLength} caractères.", nameof(message));
        }

        if (dedupeKey.Length > MaxDedupeKeyLength)
        {
            throw new ArgumentException($"La clé de déduplication ne doit pas dépasser {MaxDedupeKeyLength} caractères.", nameof(dedupeKey));
        }

        return new Notification(id, organizationId, recipientId, kind, message, dedupeKey, createdAt);
    }

    /// <summary>Marquer comme lue est idempotent : la première date de lecture est conservée.</summary>
    public void MarkRead(DateTimeOffset now) => ReadAt ??= now;
}
