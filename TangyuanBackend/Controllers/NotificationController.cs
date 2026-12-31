using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TangyuanBackend.Authorization;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Notification;
using TangyuanBackend.Services.Notification;

namespace TangyuanBackend.Controllers;

[ApiController]
[Route("notification")]
[Authorize]
public class NotificationController(INotificationService notificationService, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("list")]
    public async Task<ActionResult<PagedResponse<NotificationResponse>>> List(
        [FromQuery] PageRequest request,
        [FromQuery] bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        return Ok(await notificationService.ListAsync(userId, unreadOnly, request, cancellationToken));
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadCountResponse>> GetUnreadCount(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        return Ok(await notificationService.GetUnreadCountAsync(userId, cancellationToken));
    }

    [HttpPost("{id:long}/read")]
    public async Task<IActionResult> MarkAsRead(
        [FromRoute] long id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        var result = await notificationService.MarkAsReadAsync(userId, id, cancellationToken);
        return result.Status switch
        {
            MarkNotificationReadStatus.Success => Ok(),
            MarkNotificationReadStatus.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "通知不存在。"),
            MarkNotificationReadStatus.Forbidden => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "无权操作他人的通知。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        await notificationService.MarkAllAsReadAsync(userId, cancellationToken);
        return Ok();
    }
}
