namespace TangyuanBackend.Dtos.Image;

public record ImageMetadataResponse(
    long Id,
    Guid Guid,
    string Extension,
    string ContentType,
    long SizeBytes,
    string Sha256Hash,
    long UploaderUserId,
    string UploaderNickname,
    DateTimeOffset CreatedAt);
