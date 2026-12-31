using Microsoft.EntityFrameworkCore;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Notification;
using TangyuanBackend.Infra;

namespace TangyuanBackend.Services.Notification;

public class NotificationService(AppDbContext db) : INotificationService
{
    public async Task<PagedResponse<NotificationResponse>> ListAsync(
        long userId,
        bool unreadOnly,
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = db.Notifications.AsNoTracking()
            .Where(n => n.TargetUserId == userId);

        if (unreadOnly)
            query = query.Where(n => !n.IsRead);

        var ordered = query
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id);

        var totalCount = await ordered.LongCountAsync(cancellationToken);
        var items = await ordered
            .Skip(request.Skip)
            .Take(request.PageSize)
            .Select(n => new NotificationResponse(
                n.Id,
                n.Type,
                n.ActorUserId,
                n.ActorUser == null ? null : n.ActorUser.Nickname.Value,
                n.ActorUser == null ? null : n.ActorUser.AvatarGuid,
                n.SourceType,
                n.SourceId,
                n.IsRead,
                n.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResponse<NotificationResponse>(items, request.Page, request.PageSize, totalCount);
    }

    public async Task<UnreadCountResponse> GetUnreadCountAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        var count = await db.Notifications.AsNoTracking()
            .Where(n => n.TargetUserId == userId && !n.IsRead)
            .LongCountAsync(cancellationToken);

        return new UnreadCountResponse(count);
    }

    public async Task<MarkNotificationReadResult> MarkAsReadAsync(
        long userId,
        long notificationId,
        CancellationToken cancellationToken = default)
    {
        var notification = await db.Notifications
            .SingleOrDefaultAsync(n => n.Id == notificationId, cancellationToken);
        if (notification is null)
            return new MarkNotificationReadResult(MarkNotificationReadStatus.NotFound);

        if (notification.TargetUserId != userId)
            return new MarkNotificationReadResult(MarkNotificationReadStatus.Forbidden);

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await db.SaveChangesAsync(cancellationToken);
        }

        return new MarkNotificationReadResult(MarkNotificationReadStatus.Success);
    }

    public Task<int> MarkAllAsReadAsync(long userId, CancellationToken cancellationToken = default) =>
        db.Notifications
            .Where(n => n.TargetUserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true), cancellationToken);
}
