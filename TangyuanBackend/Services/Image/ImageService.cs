using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TangyuanBackend.Dtos.Image;
using TangyuanBackend.Infra;
using TangyuanBackend.Services.Setting;
using TangyuanBackend.Settings;

namespace TangyuanBackend.Services.Image;

public class ImageService(
    AppDbContext db,
    ISettingsService settingsService,
    IImageStorage imageStorage,
    ILogger<ImageService> logger) : IImageService
{
    public async Task<UploadImageResult> UploadAsync(
        UploadImageRequest request,
        long uploaderUserId,
        CancellationToken cancellationToken = default)
    {
        if (request.File.Length == 0)
            return new UploadImageResult(UploadImageStatus.EmptyFile);

        var uploader = await db.Users.SingleOrDefaultAsync(u => u.Id == uploaderUserId, cancellationToken);
        if (uploader is null)
            return new UploadImageResult(UploadImageStatus.UserNotFound);

        var settings = await settingsService.GetAsync(
            SettingsKey.ImageUpload,
            ImageUploadSettings.Default,
            cancellationToken);

        var startOfToday = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
        var todayCount = await db.Images.AsNoTracking()
            .Where(i => i.UploaderId == uploaderUserId && i.CreatedAt >= startOfToday)
            .CountAsync(cancellationToken);

        if (todayCount >= settings.MaxUploadsPerDay)
            return new UploadImageResult(UploadImageStatus.DailyUploadLimitExceeded);

        if (request.File.Length > settings.MaxFileSizeBytes)
            return new UploadImageResult(UploadImageStatus.TooLarge);

        ImageFormat format;
        await using (var sniffStream = request.File.OpenReadStream())
            format = await ImageFormatSniffer.DetectAsync(sniffStream, cancellationToken);

        var extension = format.ToExtension();
        var contentType = format.ToContentType();
        if (extension is null || contentType is null)
            return new UploadImageResult(UploadImageStatus.FormatNotSupported);

        byte[] sha256;
        await using (var hashStream = request.File.OpenReadStream())
            sha256 = await SHA256.HashDataAsync(hashStream, cancellationToken);

        var existing = await db.Images.AsNoTracking()
            .Include(i => i.Uploader)
            .SingleOrDefaultAsync(i => i.Sha256 == sha256, cancellationToken);
        if (existing is not null)
            return new UploadImageResult(UploadImageStatus.Duplicate, MapMetadata(existing));

        var guid = Guid.NewGuid();
        var objectKey = BuildObjectKey(guid, extension);

        try
        {
            await using var uploadStream = request.File.OpenReadStream();
            await imageStorage.UploadAsync(objectKey, uploadStream, contentType, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "上传图片到存储后端失败：{ObjectKey}", objectKey);
            return new UploadImageResult(UploadImageStatus.StorageFailed);
        }

        var image = new Models.Image
        {
            Guid = guid,
            Extension = extension,
            ContentType = contentType,
            SizeBytes = request.File.Length,
            Sha256 = sha256,
            UploaderId = uploader.Id,
            Uploader = uploader,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Images.Add(image);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            try
            {
                await imageStorage.DeleteAsync(objectKey, CancellationToken.None);
            }
            catch (Exception)
            {
            }

            var raced = await db.Images.AsNoTracking()
                .Include(i => i.Uploader)
                .SingleOrDefaultAsync(i => i.Sha256 == sha256, cancellationToken);
            return new UploadImageResult(UploadImageStatus.Duplicate, raced is null ? null : MapMetadata(raced));
        }

        return new UploadImageResult(UploadImageStatus.Success, MapMetadata(image));
    }

    public async Task<ImageMetadataResponse?> GetMetadataAsync(
        Guid guid,
        CancellationToken cancellationToken = default)
    {
        var image = await db.Images.AsNoTracking()
            .Include(i => i.Uploader)
            .SingleOrDefaultAsync(i => i.Guid == guid, cancellationToken);

        return image is null ? null : MapMetadata(image);
    }

    public async Task<GetImageContentResult> GetContentAsync(
        Guid guid,
        CancellationToken cancellationToken = default)
    {
        var image = await db.Images.AsNoTracking()
            .SingleOrDefaultAsync(i => i.Guid == guid, cancellationToken);
        if (image is null)
            return new GetImageContentResult(GetImageContentStatus.NotFound);

        var objectKey = BuildObjectKey(image.Guid, image.Extension);
        var accessUrl = imageStorage.CreateAccessUrl(objectKey, image.ContentType);
        if (accessUrl is not null)
            return new GetImageContentResult(GetImageContentStatus.Redirect, ContentType: image.ContentType,
                AccessUrl: accessUrl);

        var stream = await imageStorage.OpenReadAsync(objectKey, cancellationToken);
        if (stream is null)
            return new GetImageContentResult(GetImageContentStatus.NotFound);

        return new GetImageContentResult(GetImageContentStatus.Stream, Content: stream, ContentType: image.ContentType);
    }

    public async Task<DeleteImageResult> DeleteAsync(
        Guid guid,
        long? requiredUploaderId = null,
        CancellationToken cancellationToken = default)
    {
        var image = await db.Images.SingleOrDefaultAsync(i => i.Guid == guid, cancellationToken);
        if (image is null)
            return new DeleteImageResult(DeleteImageStatus.NotFound);

        if (requiredUploaderId is { } uploaderId && image.UploaderId != uploaderId)
            return new DeleteImageResult(DeleteImageStatus.Forbidden);

        var objectKey = BuildObjectKey(image.Guid, image.Extension);

        db.Images.Remove(image);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            await imageStorage.DeleteAsync(objectKey, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "删除图片底层对象失败：{ObjectKey}", objectKey);
        }

        return new DeleteImageResult(DeleteImageStatus.Success);
    }

    private static string BuildObjectKey(Guid guid, string extension) => guid.ToString("N") + extension;

    private static ImageMetadataResponse MapMetadata(Models.Image image) =>
        new(
            image.Id,
            image.Guid,
            image.Extension,
            image.ContentType,
            image.SizeBytes,
            Convert.ToHexStringLower(image.Sha256),
            image.UploaderId,
            image.Uploader.Nickname.Value,
            image.CreatedAt);
}
