using TangyuanBackend.Dtos.Image;

namespace TangyuanBackend.Services.Image;

public interface IImageService
{
    Task<UploadImageResult> UploadAsync(
        UploadImageRequest request,
        long uploaderUserId,
        CancellationToken cancellationToken = default);

    Task<ImageMetadataResponse?> GetMetadataAsync(Guid guid, CancellationToken cancellationToken = default);

    Task<GetImageContentResult> GetContentAsync(Guid guid, CancellationToken cancellationToken = default);

    Task<DeleteImageResult> DeleteAsync(
        Guid guid,
        long? requiredUploaderId = null,
        CancellationToken cancellationToken = default);
}
