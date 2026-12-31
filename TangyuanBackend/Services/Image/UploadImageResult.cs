using TangyuanBackend.Dtos.Image;

namespace TangyuanBackend.Services.Image;

public enum UploadImageStatus
{
    Success,
    EmptyFile,
    TooLarge,
    FormatNotSupported,
    Duplicate,
    DailyUploadLimitExceeded,
    UserNotFound,
    StorageFailed
}

public record UploadImageResult(UploadImageStatus Status, ImageMetadataResponse? Response = null);
