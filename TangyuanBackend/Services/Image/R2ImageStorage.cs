using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using TangyuanBackend.Dtos.Image;
using TangyuanBackend.Options;

namespace TangyuanBackend.Services.Image;

public sealed class R2ImageStorage : IImageStorage, IDisposable
{
    private readonly ImageStorageOptions _options;
    private readonly AmazonS3Client _s3Client;

    public R2ImageStorage(IOptions<ImageStorageOptions> options)
    {
        _options = options.Value;
        if (string.IsNullOrWhiteSpace(_options.ServiceUrl)
            || string.IsNullOrWhiteSpace(_options.BucketName)
            || string.IsNullOrWhiteSpace(_options.AccessKeyId)
            || string.IsNullOrWhiteSpace(_options.SecretAccessKey)
            || _options.PresignExpiryMinutes <= 0)
        {
            throw new InvalidOperationException(
                "ImageStorage(R2) 配置无效：需提供 ServiceUrl、BucketName、AccessKeyId、SecretAccessKey 和正数 PresignExpiryMinutes。");
        }

        var credentials = new BasicAWSCredentials(_options.AccessKeyId, _options.SecretAccessKey);
        var config = new AmazonS3Config
        {
            ServiceURL = _options.ServiceUrl,
            ForcePathStyle = true,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        };

        _s3Client = new AmazonS3Client(credentials, config);
    }

    public void Dispose() => _s3Client.Dispose();

    public async Task UploadAsync(
        string objectKey,
        Stream content,
        string contentType,
        CancellationToken cancellationToken)
    {
        var request = new PutObjectRequest
        {
            BucketName = _options.BucketName,
            Key = objectKey,
            InputStream = content,
            ContentType = contentType,
            AutoCloseStream = false,
            DisablePayloadSigning = true
        };

        await _s3Client.PutObjectAsync(request, cancellationToken);
    }

    public Task<Stream?> OpenReadAsync(string objectKey, CancellationToken cancellationToken) =>
        Task.FromResult<Stream?>(null);

    public ImageDownloadUrlResponse CreateAccessUrl(string objectKey, string contentType)
    {
        if (!string.IsNullOrWhiteSpace(_options.PublicBaseUrl))
        {
            var baseUrl = _options.PublicBaseUrl.TrimEnd('/');
            return new ImageDownloadUrlResponse($"{baseUrl}/{objectKey}", null, contentType);
        }

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(_options.PresignExpiryMinutes);
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _options.BucketName,
            Key = objectKey,
            Verb = HttpVerb.GET,
            Expires = expiresAt.UtcDateTime,
            ResponseHeaderOverrides = new ResponseHeaderOverrides
            {
                ContentType = contentType,
                ContentDisposition = "inline"
            }
        };

        var url = _s3Client.GetPreSignedURL(request);
        return new ImageDownloadUrlResponse(url, expiresAt, contentType);
    }

    public Task DeleteAsync(string objectKey, CancellationToken cancellationToken) =>
        _s3Client.DeleteObjectAsync(_options.BucketName, objectKey, cancellationToken);
}
