namespace TangyuanBackend.Services.Notification;

public enum MarkNotificationReadStatus
{
    Success,
    NotFound,
    Forbidden
}

public record MarkNotificationReadResult(MarkNotificationReadStatus Status);
