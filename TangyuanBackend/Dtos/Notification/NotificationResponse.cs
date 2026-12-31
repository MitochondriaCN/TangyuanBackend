using TangyuanBackend.Models;

namespace TangyuanBackend.Dtos.Notification;

public record NotificationResponse(
    long Id,
    NotificationType Type,
    long? ActorUserId,
    string? ActorNickname,
    Guid? ActorAvatarGuid,
    NotificationSourceType SourceType,
    long SourceId,
    bool IsRead,
    DateTimeOffset CreatedAt);
