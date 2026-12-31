using TangyuanBackend.Dtos.Image;

namespace TangyuanBackend.Services.Image;

public interface IImageStorage
{
    Task UploadAsync(string objectKey, Stream content, string contentType, CancellationToken cancellationToken);

    Task<Stream?> OpenReadAsync(string objectKey, CancellationToken cancellationToken);

    ImageDownloadUrlResponse? CreateAccessUrl(string objectKey, string contentType);

    Task DeleteAsync(string objectKey, CancellationToken cancellationToken);
}
