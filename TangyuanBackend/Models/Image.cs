using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace TangyuanBackend.Models;

[Table("images")]
[Index(nameof(Guid), IsUnique = true)]
[Index(nameof(Sha256), IsUnique = true)]
public class Image
{
    public long Id { get; set; }

    public required Guid Guid { get; set; }

    [MaxLength(10)] public required string Extension { get; set; }

    [MaxLength(64)] public required string ContentType { get; set; }

    public long SizeBytes { get; set; }

    public required byte[] Sha256 { get; set; }

    public long UploaderId { get; set; }

    public required User Uploader { get; set; }

    public required DateTimeOffset CreatedAt { get; set; }
}
