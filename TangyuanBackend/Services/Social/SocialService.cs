using Microsoft.EntityFrameworkCore;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Social;
using TangyuanBackend.Dtos.User;
using TangyuanBackend.Infra;
using TangyuanBackend.Models;

namespace TangyuanBackend.Services.Social;

public class SocialService(AppDbContext db) : ISocialService
{
    public async Task<ListFollowsResult> ListFollowingAsync(
        long userId,
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId, cancellationToken))
            return new ListFollowsResult(ListFollowsStatus.UserNotFound);

        var query = db.Follows.AsNoTracking()
            .Where(f => f.FollowerId == userId)
            .OrderByDescending(f => f.FollowedAt)
            .ThenByDescending(f => f.FolloweeId);

        var totalCount = await query.LongCountAsync(cancellationToken);
        var items = await query
            .Skip(request.Skip)
            .Take(request.PageSize)
            .Select(f => new PublicUserDto(
                f.Followee.Id,
                f.Followee.Nickname.Value,
                f.Followee.AvatarGuid,
                f.Followee.IsoRegionName,
                f.Followee.Bio,
                f.Followee.CreatedAt))
            .ToListAsync(cancellationToken);

        return new ListFollowsResult(
            ListFollowsStatus.Success,
            new PagedResponse<PublicUserDto>(items, request.Page, request.PageSize, totalCount));
    }

    public async Task<ListFollowsResult> ListFollowersAsync(
        long userId,
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId, cancellationToken))
            return new ListFollowsResult(ListFollowsStatus.UserNotFound);

        var query = db.Follows.AsNoTracking()
            .Where(f => f.FolloweeId == userId)
            .OrderByDescending(f => f.FollowedAt)
            .ThenByDescending(f => f.FollowerId);

        var totalCount = await query.LongCountAsync(cancellationToken);
        var items = await query
            .Skip(request.Skip)
            .Take(request.PageSize)
            .Select(f => new PublicUserDto(
                f.Follower.Id,
                f.Follower.Nickname.Value,
                f.Follower.AvatarGuid,
                f.Follower.IsoRegionName,
                f.Follower.Bio,
                f.Follower.CreatedAt))
            .ToListAsync(cancellationToken);

        return new ListFollowsResult(
            ListFollowsStatus.Success,
            new PagedResponse<PublicUserDto>(items, request.Page, request.PageSize, totalCount));
    }

    public async Task<FollowStatsResponse?> GetStatsAsync(
        long userId,
        long? viewerUserId = null,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId, cancellationToken))
            return null;

        var followingCount = await db.Follows.AsNoTracking()
            .Where(f => f.FollowerId == userId)
            .LongCountAsync(cancellationToken);

        var followerCount = await db.Follows.AsNoTracking()
            .Where(f => f.FolloweeId == userId)
            .LongCountAsync(cancellationToken);

        var isFollowing = viewerUserId is { } viewer && viewer != userId
            && await db.Follows.AsNoTracking()
                .AnyAsync(f => f.FollowerId == viewer && f.FolloweeId == userId, cancellationToken);

        return new FollowStatsResponse(userId, followingCount, followerCount, isFollowing);
    }

    public async Task<FollowResult> FollowAsync(
        long followerId,
        long targetUserId,
        CancellationToken cancellationToken = default)
    {
        if (followerId == targetUserId)
            return new FollowResult(FollowStatus.CannotFollowSelf);

        var follower = await db.Users.SingleOrDefaultAsync(u => u.Id == followerId, cancellationToken);
        var target = await db.Users.SingleOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);
        if (follower is null || target is null)
            return new FollowResult(FollowStatus.UserNotFound);

        if (await db.Follows.AnyAsync(f => f.FollowerId == followerId && f.FolloweeId == targetUserId,
                cancellationToken))
            return new FollowResult(FollowStatus.AlreadyFollowing);

        var now = DateTimeOffset.UtcNow;
        db.Follows.Add(new Follow
        {
            FollowerId = followerId,
            Follower = follower,
            FolloweeId = targetUserId,
            Followee = target,
            FollowedAt = now
        });

        db.Notifications.Add(new Models.Notification
        {
            Type = NotificationType.Follow,
            TargetUserId = targetUserId,
            TargetUser = target,
            ActorUserId = followerId,
            ActorUser = follower,
            SourceType = NotificationSourceType.User,
            SourceId = followerId,
            IsRead = false,
            CreatedAt = now
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return new FollowResult(FollowStatus.AlreadyFollowing);
        }

        return new FollowResult(FollowStatus.Success);
    }

    public async Task<UnfollowResult> UnfollowAsync(
        long followerId,
        long targetUserId,
        CancellationToken cancellationToken = default)
    {
        var follow = await db.Follows
            .SingleOrDefaultAsync(f => f.FollowerId == followerId && f.FolloweeId == targetUserId,
                cancellationToken);
        if (follow is null)
            return new UnfollowResult(UnfollowStatus.NotFound);

        db.Follows.Remove(follow);
        await db.SaveChangesAsync(cancellationToken);

        return new UnfollowResult(UnfollowStatus.Success);
    }
}
