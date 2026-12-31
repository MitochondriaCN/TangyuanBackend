namespace TangyuanBackend.Options;

public class ImageStorageOptions
{
    public const string SectionName = "ImageStorage";

    public string Provider { get; init; } = "Local";

    public string LocalRootPath { get; init; } = "storage/images";

    public string ServiceUrl { get; init; } = string.Empty;

    public string BucketName { get; init; } = string.Empty;

    public string AccessKeyId { get; init; } = string.Empty;

    public string SecretAccessKey { get; init; } = string.Empty;

    public string? PublicBaseUrl { get; init; }

    public int PresignExpiryMinutes { get; init; } = 15;
}
