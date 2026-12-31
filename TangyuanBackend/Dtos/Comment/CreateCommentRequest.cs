using System.ComponentModel.DataAnnotations;

namespace TangyuanBackend.Dtos.Comment;

public record CreateCommentRequest
{
    [Range(1, long.MaxValue, ErrorMessage = "帖子 ID 无效。")]
    public required long PostId { get; init; }

    [Range(1, long.MaxValue, ErrorMessage = "父评论 ID 无效。")]
    public long? ParentCommentId { get; init; }

    [Required(ErrorMessage = "评论内容不能为空。")]
    [StringLength(1000, MinimumLength = 1, ErrorMessage = "评论内容长度必须在 1 到 1000 个字符之间。")]
    public required string Content { get; init; }

    public Guid? ImageGuid { get; init; }
}
