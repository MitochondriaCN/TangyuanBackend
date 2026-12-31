using System.ComponentModel.DataAnnotations;
using TangyuanBackend.Models;

namespace TangyuanBackend.Dtos.Post;

public record CreatePostRequest
{
    [Range(1, long.MaxValue, ErrorMessage = "领域 ID 无效。")]
    public required long CategoryId { get; init; }

    [Range(0, int.MaxValue, ErrorMessage = "板块 ID 无效。")]
    public int SectionId { get; init; } = PostSections.Normal;

    [Required(ErrorMessage = "帖子正文不能为空。")]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "帖子正文长度必须在 1 到 2000 个字符之间。")]
    public required string Content { get; init; }

    [MaxLength(3, ErrorMessage = "每条帖子最多附带 3 张图片。")]
    public IReadOnlyList<Guid>? ImageGuids { get; init; }
}
