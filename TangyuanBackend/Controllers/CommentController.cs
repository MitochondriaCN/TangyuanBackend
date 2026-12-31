using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TangyuanBackend.Authorization;
using TangyuanBackend.Dtos.Comment;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Services.Comment;

namespace TangyuanBackend.Controllers;

[ApiController]
[Route("comment")]
public class CommentController(ICommentService commentService, ICurrentUser currentUser) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("{id:long}")]
    public async Task<ActionResult<CommentResponse>> GetById(
        [FromRoute] long id,
        CancellationToken cancellationToken)
    {
        var comment = await commentService.GetByIdAsync(id, cancellationToken);
        if (comment is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "评论不存在。");

        return Ok(comment);
    }

    [AllowAnonymous]
    [HttpGet("post/{postId:long}")]
    public async Task<ActionResult<PagedResponse<CommentResponse>>> ListByPost(
        [FromRoute] long postId,
        [FromQuery] PageRequest request,
        [FromQuery] bool topLevelOnly = false,
        CancellationToken cancellationToken = default)
    {
        var result = await commentService.ListByPostAsync(postId, topLevelOnly, request, cancellationToken);
        return result.Status switch
        {
            ListCommentsStatus.Success => Ok(result.Response),
            ListCommentsStatus.PostNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "帖子不存在。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [AllowAnonymous]
    [HttpGet("{parentCommentId:long}/replies")]
    public async Task<ActionResult<PagedResponse<CommentResponse>>> ListReplies(
        [FromRoute] long parentCommentId,
        [FromQuery] PageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await commentService.ListRepliesAsync(parentCommentId, request, cancellationToken);
        return result.Status switch
        {
            ListCommentsStatus.Success => Ok(result.Response),
            ListCommentsStatus.ParentCommentNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "父评论不存在。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [Authorize]
    [HttpPost("create")]
    public async Task<ActionResult<CommentResponse>> Create(
        [FromBody] CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        var result = await commentService.CreateAsync(userId, request, cancellationToken);
        return result.Status switch
        {
            CreateCommentStatus.Success => Created(uri: null as Uri, value: result.Response),
            CreateCommentStatus.AuthorNotFound => Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "用户不存在。"),
            CreateCommentStatus.PostNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "帖子不存在。"),
            CreateCommentStatus.ParentCommentNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "父评论不存在。"),
            CreateCommentStatus.ParentCommentMismatch => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "父评论不属于该帖子。"),
            CreateCommentStatus.InvalidContent => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "评论内容不能为空。"),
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

        return MapDeleteResult(await commentService.DeleteAsync(id, userId, cancellationToken));
    }

    [Authorize(Policy = Policies.Moderator)]
    [HttpDelete("any/{id:long}")]
    public async Task<IActionResult> DeleteAny(
        [FromRoute] long id,
        CancellationToken cancellationToken) =>
        MapDeleteResult(await commentService.DeleteAsync(id, requiredAuthorId: null, cancellationToken));

    private IActionResult MapDeleteResult(DeleteCommentResult result) =>
        result.Status switch
        {
            DeleteCommentStatus.Success => Ok(),
            DeleteCommentStatus.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "评论不存在。"),
            DeleteCommentStatus.Forbidden => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "只能删除自己发表的评论。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
}
