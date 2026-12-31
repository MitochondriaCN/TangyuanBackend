using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TangyuanBackend.Authorization;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Post;
using TangyuanBackend.Services.Post;

namespace TangyuanBackend.Controllers;

[ApiController]
[Route("post")]
public class PostController(IPostService postService, ICurrentUser currentUser) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("{id:long}")]
    public async Task<ActionResult<PostResponse>> GetById(
        [FromRoute] long id,
        CancellationToken cancellationToken)
    {
        var post = await postService.GetByIdAsync(id, cancellationToken);
        if (post is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "帖子不存在。");

        return Ok(post);
    }

    [AllowAnonymous]
    [HttpGet("notice/latest")]
    public async Task<ActionResult<PostResponse>> GetLatestNotice(CancellationToken cancellationToken)
    {
        var notice = await postService.GetLatestNoticeAsync(cancellationToken);
        if (notice is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "暂无公告。");

        return Ok(notice);
    }

    [AllowAnonymous]
    [HttpGet("random")]
    public async Task<ActionResult<IReadOnlyList<PostResponse>>> GetRandom(
        [FromQuery] [Range(1, 20, ErrorMessage = "随机条数必须在 1 到 20 之间。")] int count = 10,
        CancellationToken cancellationToken = default) =>
        Ok(await postService.GetRandomAsync(count, cancellationToken));

    [AllowAnonymous]
    [HttpGet("category/{categoryId:long}")]
    public async Task<ActionResult<PagedResponse<PostResponse>>> ListByCategory(
        [FromRoute] long categoryId,
        [FromQuery] PageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await postService.ListByCategoryAsync(categoryId, request, cancellationToken);
        return result.Status switch
        {
            ListPostsStatus.Success => Ok(result.Response),
            ListPostsStatus.CategoryNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "领域不存在。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [AllowAnonymous]
    [HttpGet("user/{userId:long}")]
    public async Task<ActionResult<PagedResponse<PostResponse>>> ListByUser(
        [FromRoute] long userId,
        [FromQuery] PageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await postService.ListByUserAsync(userId, request, cancellationToken);
        return result.Status switch
        {
            ListPostsStatus.Success => Ok(result.Response),
            ListPostsStatus.UserNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "用户不存在。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [Authorize]
    [HttpPost("create")]
    public async Task<ActionResult<PostResponse>> Create(
        [FromBody] CreatePostRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        var result = await postService.CreateAsync(userId, currentUser.IsModeratorOrAdmin, request, cancellationToken);
        return result.Status switch
        {
            CreatePostStatus.Success => Created(uri: null as Uri, value: result.Response),
            CreatePostStatus.AuthorNotFound => Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "用户不存在。"),
            CreatePostStatus.CategoryNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "领域不存在。"),
            CreatePostStatus.ForbiddenSection => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "无权限发布公告。"),
            CreatePostStatus.InvalidContent => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "帖子正文不能为空。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [Authorize]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(
        [FromRoute] long id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        return MapDeleteResult(await postService.DeleteAsync(id, userId, cancellationToken));
    }

    [Authorize(Policy = Policies.Moderator)]
    [HttpDelete("any/{id:long}")]
    public async Task<IActionResult> DeleteAny(
        [FromRoute] long id,
        CancellationToken cancellationToken) =>
        MapDeleteResult(await postService.DeleteAsync(id, requiredAuthorId: null, cancellationToken));

    private IActionResult MapDeleteResult(DeletePostResult result) =>
        result.Status switch
        {
            DeletePostStatus.Success => Ok(),
            DeletePostStatus.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "帖子不存在。"),
            DeletePostStatus.Forbidden => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "只能删除自己发布的帖子。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
}
