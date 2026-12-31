namespace TangyuanBackend.Services.Social;

public enum UnfollowStatus
{
    Success,
    NotFound
}

public record UnfollowResult(UnfollowStatus Status);
