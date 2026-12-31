using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Social;

namespace TangyuanBackend.Services.Social;

public interface ISocialService
{
    Task<ListFollowsResult> ListFollowingAsync(
        long userId,
        PageRequest request,
        CancellationToken cancellationToken = default);

    Task<ListFollowsResult> ListFollowersAsync(
        long userId,
        PageRequest request,
        CancellationToken cancellationToken = default);

    Task<FollowStatsResponse?> GetStatsAsync(
        long userId,
        long? viewerUserId = null,
        CancellationToken cancellationToken = default);

    Task<FollowResult> FollowAsync(
        long followerId,
        long targetUserId,
        CancellationToken cancellationToken = default);

    Task<UnfollowResult> UnfollowAsync(
        long followerId,
        long targetUserId,
        CancellationToken cancellationToken = default);
}
