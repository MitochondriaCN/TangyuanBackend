using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TangyuanBackend.Authorization;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Social;
using TangyuanBackend.Dtos.User;
using TangyuanBackend.Services.Social;

namespace TangyuanBackend.Controllers;

[ApiController]
[Route("social")]
public class SocialController(ISocialService socialService, ICurrentUser currentUser) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("following/{userId:long}")]
    public async Task<ActionResult<PagedResponse<PublicUserDto>>> ListFollowing(
        [FromRoute] long userId,
        [FromQuery] PageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await socialService.ListFollowingAsync(userId, request, cancellationToken);
        return result.Status switch
        {
            ListFollowsStatus.Success => Ok(result.Response),
            ListFollowsStatus.UserNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "用户不存在。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [AllowAnonymous]
    [HttpGet("followers/{userId:long}")]
    public async Task<ActionResult<PagedResponse<PublicUserDto>>> ListFollowers(
        [FromRoute] long userId,
        [FromQuery] PageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await socialService.ListFollowersAsync(userId, request, cancellationToken);
        return result.Status switch
        {
            ListFollowsStatus.Success => Ok(result.Response),
            ListFollowsStatus.UserNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "用户不存在。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [AllowAnonymous]
    [HttpGet("stats/{userId:long}")]
    public async Task<ActionResult<FollowStatsResponse>> GetStats(
        [FromRoute] long userId,
        CancellationToken cancellationToken)
    {
        var stats = await socialService.GetStatsAsync(userId, currentUser.UserId, cancellationToken);
        if (stats is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "用户不存在。");

        return Ok(stats);
    }

    [Authorize]
    [HttpPost("follow/{targetUserId:long}")]
    public async Task<IActionResult> Follow(
        [FromRoute] long targetUserId,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        var result = await socialService.FollowAsync(userId, targetUserId, cancellationToken);
        return result.Status switch
        {
            FollowStatus.Success => Ok(),
            FollowStatus.CannotFollowSelf => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "不能关注自己。"),
            FollowStatus.UserNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "目标用户不存在。"),
            FollowStatus.AlreadyFollowing => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "已关注该用户。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [Authorize]
    [HttpDelete("follow/{targetUserId:long}")]
    public async Task<IActionResult> Unfollow(
        [FromRoute] long targetUserId,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        var result = await socialService.UnfollowAsync(userId, targetUserId, cancellationToken);
        return result.Status switch
        {
            UnfollowStatus.Success => Ok(),
            UnfollowStatus.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "尚未关注该用户。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }
}
