using System.ComponentModel.DataAnnotations;
using TangyuanBackend.Models;

namespace TangyuanBackend.Dtos.PhiloTaxis;

public record RecommendPostsRequest
{
    [Range(0, int.MaxValue, ErrorMessage = "板块 ID 无效。")]
    public int SectionId { get; init; } = PostSections.Normal;

    [Range(1, 50, ErrorMessage = "推荐条数必须在 1 到 50 之间。")]
    public int Count { get; init; } = 20;

    [MaxLength(2000, ErrorMessage = "排除列表最多包含 2000 条帖子 ID。")]
    public IReadOnlyList<long>? ExcludePostIds { get; init; }

    public bool CategoryBalanced { get; init; }
}
