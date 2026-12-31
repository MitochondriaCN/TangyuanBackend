using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TangyuanBackend.Authorization;
using TangyuanBackend.Dtos.Category;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Services.Category;

namespace TangyuanBackend.Controllers;

[ApiController]
[Route("category")]
public class CategoryController(ICategoryService categoryService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("{id:long}")]
    public async Task<ActionResult<CategoryResponse>> GetById(
        [FromRoute] long id,
        CancellationToken cancellationToken)
    {
        var category = await categoryService.GetByIdAsync(id, cancellationToken);
        if (category is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "领域不存在。");

        return Ok(category);
    }

    [AllowAnonymous]
    [HttpGet("list")]
    public async Task<ActionResult<PagedResponse<CategoryResponse>>> List(
        [FromQuery] PageRequest request,
        CancellationToken cancellationToken) =>
        Ok(await categoryService.ListAsync(request, cancellationToken));

    [AllowAnonymous]
    [HttpGet("{id:long}/stats")]
    public async Task<ActionResult<CategoryStatsResponse>> GetStats(
        [FromRoute] long id,
        CancellationToken cancellationToken)
    {
        var stats = await categoryService.GetStatsAsync(id, cancellationToken);
        if (stats is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "领域不存在。");

        return Ok(stats);
    }

    [Authorize(Policy = Policies.Admin)]
    [HttpPost("create")]
    public async Task<ActionResult<CategoryResponse>> Create(
        [FromBody] CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await categoryService.CreateAsync(request, cancellationToken);
        return result.Status switch
        {
            CreateCategoryStatus.Success => Created(uri: null as Uri, value: result.Response),
            CreateCategoryStatus.InvalidName => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "领域名称格式无效。"),
            CreateCategoryStatus.NameAlreadyExists => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "领域名称已存在。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [Authorize(Policy = Policies.Admin)]
    [HttpPut("{id:long}")]
    public async Task<ActionResult<CategoryResponse>> Update(
        [FromRoute] long id,
        [FromBody] UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await categoryService.UpdateAsync(id, request, cancellationToken);
        return result.Status switch
        {
            UpdateCategoryStatus.Success => Ok(result.Response),
            UpdateCategoryStatus.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "领域不存在。"),
            UpdateCategoryStatus.InvalidName => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "领域名称格式无效。"),
            UpdateCategoryStatus.NameAlreadyExists => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "领域名称已存在。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [Authorize(Policy = Policies.Admin)]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(
        [FromRoute] long id,
        CancellationToken cancellationToken)
    {
        var result = await categoryService.DeleteAsync(id, cancellationToken);
        return result.Status switch
        {
            DeleteCategoryStatus.Success => Ok(),
            DeleteCategoryStatus.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "领域不存在。"),
            DeleteCategoryStatus.HasPosts => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "该领域下仍有帖子，无法删除。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }
}
