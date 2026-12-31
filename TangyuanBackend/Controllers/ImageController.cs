using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TangyuanBackend.Authorization;
using TangyuanBackend.Dtos.Image;
using TangyuanBackend.Services.Image;

namespace TangyuanBackend.Controllers;

[ApiController]
[Route("image")]
public class ImageController(IImageService imageService, ICurrentUser currentUser) : ControllerBase
{
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.ImageUpload)]
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ImageMetadataResponse>> Upload(
        [FromForm] UploadImageRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        var result = await imageService.UploadAsync(request, userId, cancellationToken);
        return result.Status switch
        {
            UploadImageStatus.Success => Created(uri: null as Uri, value: result.Response),
            UploadImageStatus.EmptyFile => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "文件不能为空。"),
            UploadImageStatus.TooLarge => Problem(
                statusCode: StatusCodes.Status413PayloadTooLarge,
                title: "图片超出大小限制。"),
            UploadImageStatus.FormatNotSupported => Problem(
                statusCode: StatusCodes.Status415UnsupportedMediaType,
                title: "仅支持 JPEG、PNG、GIF 和 WebP 图片格式。"),
            UploadImageStatus.Duplicate => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "图片已存在。",
                extensions: new Dictionary<string, object?> { ["existingImage"] = result.Response }),
            UploadImageStatus.DailyUploadLimitExceeded => Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                title: "今日图片上传次数已达上限。"),
            UploadImageStatus.UserNotFound => Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "用户不存在。"),
            UploadImageStatus.StorageFailed => Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "图片存储服务异常，请稍后重试。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
    }

    [AllowAnonymous]
    [HttpGet("{guid:guid}/metadata")]
    public async Task<ActionResult<ImageMetadataResponse>> GetMetadata(
        [FromRoute] Guid guid,
        CancellationToken cancellationToken)
    {
        var metadata = await imageService.GetMetadataAsync(guid, cancellationToken);
        if (metadata is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "图片不存在。");

        return Ok(metadata);
    }

    [AllowAnonymous]
    [HttpGet("{guid:guid}")]
    public async Task<IActionResult> GetContent(
        [FromRoute] Guid guid,
        CancellationToken cancellationToken)
    {
        var result = await imageService.GetContentAsync(guid, cancellationToken);
        switch (result.Status)
        {
            case GetImageContentStatus.Stream when result.Content is not null && result.ContentType is not null:
                Response.Headers.CacheControl = "public, max-age=31536000, immutable";
                return File(result.Content, result.ContentType);

            case GetImageContentStatus.Redirect when result.AccessUrl is not null:
                return Redirect(result.AccessUrl.Url);

            case GetImageContentStatus.NotFound:
                return Problem(statusCode: StatusCodes.Status404NotFound, title: "图片不存在。");

            default:
                throw new InvalidOperationException("未知结果。");
        }
    }

    [AllowAnonymous]
    [HttpGet("{guid:guid}/url")]
    public async Task<ActionResult<ImageDownloadUrlResponse>> GetAccessUrl(
        [FromRoute] Guid guid,
        CancellationToken cancellationToken)
    {
        var result = await imageService.GetContentAsync(guid, cancellationToken);
        switch (result.Status)
        {
            case GetImageContentStatus.Redirect when result.AccessUrl is not null:
                return Ok(result.AccessUrl);

            case GetImageContentStatus.Stream when result.ContentType is not null:
                if (result.Content is not null)
                    await result.Content.DisposeAsync();
                var localUrl = Url.Action(nameof(GetContent), new { guid }) ?? $"/image/{guid}";
                return Ok(new ImageDownloadUrlResponse(localUrl, null, result.ContentType));

            case GetImageContentStatus.NotFound:
                return Problem(statusCode: StatusCodes.Status404NotFound, title: "图片不存在。");

            default:
                throw new InvalidOperationException("未知结果。");
        }
    }

    [Authorize]
    [HttpDelete("{guid:guid}")]
    public async Task<IActionResult> Delete(
        [FromRoute] Guid guid,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "用户身份无效。");

        return MapDeleteResult(await imageService.DeleteAsync(guid, userId, cancellationToken));
    }

    [Authorize(Policy = Policies.Moderator)]
    [HttpDelete("any/{guid:guid}")]
    public async Task<IActionResult> DeleteAny(
        [FromRoute] Guid guid,
        CancellationToken cancellationToken) =>
        MapDeleteResult(await imageService.DeleteAsync(guid, requiredUploaderId: null, cancellationToken));

    private IActionResult MapDeleteResult(DeleteImageResult result) =>
        result.Status switch
        {
            DeleteImageStatus.Success => Ok(),
            DeleteImageStatus.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "图片不存在。"),
            DeleteImageStatus.Forbidden => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "只能删除自己上传的图片。"),
            _ => throw new InvalidOperationException("未知结果。")
        };
}
