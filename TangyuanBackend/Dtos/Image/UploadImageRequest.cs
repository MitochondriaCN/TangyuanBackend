using System.ComponentModel.DataAnnotations;

namespace TangyuanBackend.Dtos.Image;

public record UploadImageRequest
{
    [Required(ErrorMessage = "请提供要上传的图片文件。")]
    public required IFormFile File { get; init; }
}
