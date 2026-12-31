namespace TangyuanBackend.Settings;

public record ImageUploadSettings(
    long MaxFileSizeBytes,
    int MaxUploadsPerDay)
{
    public static ImageUploadSettings Default => new(
        MaxFileSizeBytes: 5 * 1024 * 1024,
        MaxUploadsPerDay: 50);
}
