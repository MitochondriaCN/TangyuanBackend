using TangyuanBackend.Dtos.Category;

namespace TangyuanBackend.Services.Category;

public enum CreateCategoryStatus
{
    Success,
    InvalidName,
    NameAlreadyExists
}

public record CreateCategoryResult(CreateCategoryStatus Status, CategoryResponse? Response = null);
