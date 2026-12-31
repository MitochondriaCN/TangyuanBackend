using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace TangyuanBackend.Models;

[Table("comments")]
[Index(nameof(PostId), nameof(CreatedAt))]
[Index(nameof(ParentCommentId), nameof(CreatedAt))]
public class Comment
{
    public long Id { get; set; }

    public long PostId { get; set; }

    public required Post Post { get; set; }

    public long AuthorId { get; set; }

    public required User Author { get; set; }

    public long? ParentCommentId { get; set; }

    public Comment? ParentComment { get; set; }

    [MaxLength(1000)] public required string Content { get; set; }

    public Guid? ImageGuid { get; set; }

    public required DateTimeOffset CreatedAt { get; set; }
}
