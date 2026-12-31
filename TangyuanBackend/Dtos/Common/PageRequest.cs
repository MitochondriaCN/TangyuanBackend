using System.ComponentModel.DataAnnotations;

namespace TangyuanBackend.Dtos.Common;

public record PageRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "页码必须大于等于 1。")]
    public int Page { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "每页数量必须在 1 到 100 之间。")]
    public int PageSize { get; init; } = 20;

    internal int Skip => (Page - 1) * PageSize;
}
