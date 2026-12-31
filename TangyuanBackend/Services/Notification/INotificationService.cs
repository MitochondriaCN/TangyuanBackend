using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Notification;

namespace TangyuanBackend.Services.Notification;

public interface INotificationService
{
    Task<PagedResponse<NotificationResponse>> ListAsync(
        long userId,
        bool unreadOnly,
        PageRequest request,
        CancellationToken cancellationToken = default);

    Task<UnreadCountResponse> GetUnreadCountAsync(long userId, CancellationToken cancellationToken = default);

    Task<MarkNotificationReadResult> MarkAsReadAsync(
        long userId,
        long notificationId,
        CancellationToken cancellationToken = default);

    Task<int> MarkAllAsReadAsync(long userId, CancellationToken cancellationToken = default);
}
