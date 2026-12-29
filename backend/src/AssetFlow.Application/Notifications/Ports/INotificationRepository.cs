using AssetFlow.Domain.Notifications;

namespace AssetFlow.Application.Notifications.Ports;

public interface INotificationRepository
{
    /// <summary>Ajoute la notification à la transaction courante.</summary>
    Task AddAsync(Notification notification, CancellationToken cancellationToken);

    /// <summary>
    /// Insère la notification si sa clé de déduplication n'existe pas encore. Renvoie false si elle existait déjà.
    /// Sûr sous exécutions concurrentes : c'est la base qui tranche.
    /// </summary>
    Task<bool> TryAddAsync(Notification notification, CancellationToken cancellationToken);

    /// <summary>Notification d'un destinataire, suivie pour modification (marquer comme lue).</summary>
    Task<Notification?> FindForRecipientAsync(
        Guid organizationId,
        Guid recipientId,
        Guid notificationId,
        CancellationToken cancellationToken);

    Task MarkAllReadAsync(Guid organizationId, Guid recipientId, DateTimeOffset now, CancellationToken cancellationToken);
}
