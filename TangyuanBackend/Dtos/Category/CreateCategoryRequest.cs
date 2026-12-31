using System.ComponentModel.DataAnnotations;

namespace TangyuanBackend.Dtos.Category;

public record CreateCategoryRequest
{
    [Required(ErrorMessage = "领域名称不能为空。")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "领域名称长度必须在 1 到 50 个字符之间。")]
    public required string Name { get; init; }

    [StringLength(500, ErrorMessage = "领域简介长度不能超过 500 个字符。")]
    public string Description { get; init; } = string.Empty;
}
