using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace TangyuanBackend.Models;

[Table("follows")]
[PrimaryKey(nameof(FollowerId), nameof(FolloweeId))]
[Index(nameof(FolloweeId), nameof(FollowedAt))]
public class Follow
{
    public long FollowerId { get; set; }

    public required User Follower { get; set; }

    public long FolloweeId { get; set; }

    public required User Followee { get; set; }

    public required DateTimeOffset FollowedAt { get; set; }
}
