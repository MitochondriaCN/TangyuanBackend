using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TangyuanBackend.Authorization;
using TangyuanBackend.Dtos.Auth;
using TangyuanBackend.Dtos.User;
using TangyuanBackend.Services.User;

namespace TangyuanBackend.Controllers;

[ApiController]
[Route("user")]
public class UserController(IUserService userService, ICurrentUser currentUser) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("{id:long}")]
    public async Task<ActionResult<PublicUserDto>> GetById(
        [FromRoute] long id,
        CancellationToken cancellationToken)
    {
        var user = await userService.GetPublicByIdAsync(id, cancellationToken);
        if (user is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "用户不存在。");

        return Ok(user);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> Me(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        var profile = await userService.GetProfileAsync(userId, cancellationToken);
        if (profile is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "用户不存在。");

        return Ok(profile);
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult<UserProfileDto>> UpdateMe(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        var result = await userService.UpdateProfileAsync(userId, request, cancellationToken);
        return result.Status switch
        {
            UpdateProfileStatus.Success => Ok(result.Response),
            UpdateProfileStatus.UserNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "用户不存在。"),
            UpdateProfileStatus.InvalidProfile => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "昵称格式无效。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [Authorize]
    [HttpPut("me/password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        var result = await userService.ChangePasswordAsync(userId, request, cancellationToken);
        return result.Status switch
        {
            ChangePasswordStatus.Success => Ok(),
            ChangePasswordStatus.UserNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "用户不存在。"),
            ChangePasswordStatus.InvalidCurrentPassword => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "当前密码不正确。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [Authorize]
    [HttpDelete("me")]
    public async Task<IActionResult> DeleteMe(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        return MapDeleteResult(await userService.DeleteAsync(userId, cancellationToken));
    }

    [Authorize(Policy = Policies.Admin)]
    [HttpDelete("any/{id:long}")]
    public async Task<IActionResult> DeleteAny(
        [FromRoute] long id,
        CancellationToken cancellationToken) =>
        MapDeleteResult(await userService.DeleteAsync(id, cancellationToken));

    private IActionResult MapDeleteResult(DeleteUserResult result) =>
        result.Status switch
        {
            DeleteUserStatus.Success => Ok(),
            DeleteUserStatus.UserNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "用户不存在。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
}
