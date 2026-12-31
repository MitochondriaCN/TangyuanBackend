namespace TangyuanBackend.Dtos.Category;

public record CategoryResponse(
    long Id,
    string Name,
    string Description,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
