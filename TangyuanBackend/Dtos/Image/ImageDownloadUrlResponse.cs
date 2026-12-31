namespace TangyuanBackend.Dtos.Image;

public record ImageDownloadUrlResponse(
    string Url,
    DateTimeOffset? ExpiresAt,
    string ContentType);
