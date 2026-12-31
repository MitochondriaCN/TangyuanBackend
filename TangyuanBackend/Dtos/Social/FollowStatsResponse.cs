namespace TangyuanBackend.Dtos.Social;

public record FollowStatsResponse(
    long UserId,
    long FollowingCount,
    long FollowerCount,
    bool IsFollowing);
