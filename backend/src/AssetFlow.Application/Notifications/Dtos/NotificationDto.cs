using AssetFlow.Domain.Notifications;

namespace AssetFlow.Application.Notifications.Dtos;

public sealed record NotificationDto(
    Guid Id,
    NotificationKind Kind,
    string Message,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);
