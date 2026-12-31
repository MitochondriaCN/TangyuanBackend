using Microsoft.Extensions.Options;
using TangyuanBackend.Dtos.Image;
using TangyuanBackend.Options;

namespace TangyuanBackend.Services.Image;

public sealed class LocalImageStorage : IImageStorage
{
    private readonly string _rootPath;

    public LocalImageStorage(IOptions<ImageStorageOptions> options, IHostEnvironment environment)
    {
        var configured = string.IsNullOrWhiteSpace(options.Value.LocalRootPath)
            ? "storage/images"
            : options.Value.LocalRootPath;

        _rootPath = Path.IsPathRooted(configured)
            ? Path.GetFullPath(configured)
            : Path.GetFullPath(Path.Combine(environment.ContentRootPath, configured));

        Directory.CreateDirectory(_rootPath);
    }

    public async Task UploadAsync(
        string objectKey,
        Stream content,
        string contentType,
        CancellationToken cancellationToken)
    {
        var targetPath = ResolvePath(objectKey);
        await using var output = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920,
            useAsync: true);
        await content.CopyToAsync(output, cancellationToken);
    }

    public Task<Stream?> OpenReadAsync(string objectKey, CancellationToken cancellationToken)
    {
        var targetPath = ResolvePath(objectKey);
        if (!System.IO.File.Exists(targetPath))
            return Task.FromResult<Stream?>(null);

        Stream stream = new FileStream(targetPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920,
            useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }

    public ImageDownloadUrlResponse? CreateAccessUrl(string objectKey, string contentType) => null;

    public Task DeleteAsync(string objectKey, CancellationToken cancellationToken)
    {
        var targetPath = ResolvePath(objectKey);
        if (System.IO.File.Exists(targetPath))
            System.IO.File.Delete(targetPath);

        return Task.CompletedTask;
    }

    private string ResolvePath(string objectKey)
    {
        var fileName = Path.GetFileName(objectKey);
        if (string.IsNullOrWhiteSpace(fileName) || fileName != objectKey)
            throw new ArgumentException("对象键格式无效。", nameof(objectKey));

        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, fileName));
        if (!fullPath.StartsWith(_rootPath, StringComparison.Ordinal))
            throw new InvalidOperationException("非法的存储路径。");

        return fullPath;
    }
}
