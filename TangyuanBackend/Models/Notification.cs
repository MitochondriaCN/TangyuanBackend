using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace TangyuanBackend.Models;

[Table("notifications")]
[Index(nameof(TargetUserId), nameof(IsRead), nameof(CreatedAt))]
public class Notification
{
    public long Id { get; set; }

    public required NotificationType Type { get; set; }

    public long TargetUserId { get; set; }

    public required User TargetUser { get; set; }

    public long? ActorUserId { get; set; }

    public User? ActorUser { get; set; }

    public required NotificationSourceType SourceType { get; set; }

    public long SourceId { get; set; }

    public bool IsRead { get; set; }

    public required DateTimeOffset CreatedAt { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NotificationType
{
    Comment = 0,
    Reply = 1,
    Follow = 2,
    Mention = 3,
    Notice = 4
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NotificationSourceType
{
    Post = 0,
    Comment = 1,
    User = 2
}
