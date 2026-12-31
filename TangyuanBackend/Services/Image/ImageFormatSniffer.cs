namespace TangyuanBackend.Services.Image;

public static class ImageFormatSniffer
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Gif87ASignature = [0x47, 0x49, 0x46, 0x38, 0x37, 0x61];
    private static readonly byte[] Gif89ASignature = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61];
    private static readonly byte[] RiffSignature = [0x52, 0x49, 0x46, 0x46];
    private static readonly byte[] WebpSignature = [0x57, 0x45, 0x42, 0x50];

    public static async Task<ImageFormat> DetectAsync(Stream stream, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        if (read == 0)
            return ImageFormat.Unknown;

        var span = header.AsSpan(0, read);

        if (StartsWith(span, JpegSignature))
            return ImageFormat.Jpeg;

        if (StartsWith(span, PngSignature))
            return ImageFormat.Png;

        if (StartsWith(span, Gif87ASignature) || StartsWith(span, Gif89ASignature))
            return ImageFormat.Gif;

        if (read >= 12
            && StartsWith(span, RiffSignature)
            && span.Slice(8, WebpSignature.Length).SequenceEqual(WebpSignature))
            return ImageFormat.Webp;

        return ImageFormat.Unknown;
    }

    public static string? ToExtension(this ImageFormat format) =>
        format switch
        {
            ImageFormat.Jpeg => ".jpg",
            ImageFormat.Png => ".png",
            ImageFormat.Gif => ".gif",
            ImageFormat.Webp => ".webp",
            _ => null
        };

    public static string? ToContentType(this ImageFormat format) =>
        format switch
        {
            ImageFormat.Jpeg => "image/jpeg",
            ImageFormat.Png => "image/png",
            ImageFormat.Gif => "image/gif",
            ImageFormat.Webp => "image/webp",
            _ => null
        };

    private static bool StartsWith(ReadOnlySpan<byte> data, ReadOnlySpan<byte> prefix) =>
        data.Length >= prefix.Length && data[..prefix.Length].SequenceEqual(prefix);
}
