using TangyuanBackend.Dtos.Image;

namespace TangyuanBackend.Services.Image;

public enum GetImageContentStatus
{
    Stream,
    Redirect,
    NotFound
}

public record GetImageContentResult(
    GetImageContentStatus Status,
    Stream? Content = null,
    string? ContentType = null,
    ImageDownloadUrlResponse? AccessUrl = null);
