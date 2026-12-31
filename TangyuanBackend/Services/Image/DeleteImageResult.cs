namespace TangyuanBackend.Services.Image;

public enum DeleteImageStatus
{
    Success,
    NotFound,
    Forbidden
}

public record DeleteImageResult(DeleteImageStatus Status);
