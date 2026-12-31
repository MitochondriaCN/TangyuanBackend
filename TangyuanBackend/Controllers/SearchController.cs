using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TangyuanBackend.Dtos.Comment;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Post;
using TangyuanBackend.Dtos.User;
using TangyuanBackend.Services.Search;

namespace TangyuanBackend.Controllers;

[ApiController]
[Route("search")]
public class SearchController(ISearchService searchService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("posts")]
    public async Task<ActionResult<PagedResponse<PostResponse>>> SearchPosts(
        [FromQuery] [Required(ErrorMessage = "搜索关键词不能为空。")] [StringLength(100, MinimumLength = 1, ErrorMessage = "搜索关键词长度必须在 1 到 100 之间。")]
        string keyword,
        [FromQuery] PageRequest request,
        CancellationToken cancellationToken) =>
        Ok(await searchService.SearchPostsAsync(keyword, request, cancellationToken));

    [AllowAnonymous]
    [HttpGet("users")]
    public async Task<ActionResult<PagedResponse<PublicUserDto>>> SearchUsers(
        [FromQuery] [Required(ErrorMessage = "搜索关键词不能为空。")] [StringLength(100, MinimumLength = 1, ErrorMessage = "搜索关键词长度必须在 1 到 100 之间。")]
        string keyword,
        [FromQuery] PageRequest request,
        CancellationToken cancellationToken) =>
        Ok(await searchService.SearchUsersAsync(keyword, request, cancellationToken));

    [AllowAnonymous]
    [HttpGet("comments")]
    public async Task<ActionResult<PagedResponse<CommentResponse>>> SearchComments(
        [FromQuery] [Required(ErrorMessage = "搜索关键词不能为空。")] [StringLength(100, MinimumLength = 1, ErrorMessage = "搜索关键词长度必须在 1 到 100 之间。")]
        string keyword,
        [FromQuery] PageRequest request,
        CancellationToken cancellationToken) =>
        Ok(await searchService.SearchCommentsAsync(keyword, request, cancellationToken));
}
