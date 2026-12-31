namespace TangyuanBackend.Services.Social;

public enum FollowStatus
{
    Success,
    CannotFollowSelf,
    UserNotFound,
    AlreadyFollowing
}

public record FollowResult(FollowStatus Status);
