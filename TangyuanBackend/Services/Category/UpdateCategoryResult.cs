using TangyuanBackend.Dtos.Category;

namespace TangyuanBackend.Services.Category;

public enum UpdateCategoryStatus
{
    Success,
    NotFound,
    InvalidName,
    NameAlreadyExists
}

public record UpdateCategoryResult(UpdateCategoryStatus Status, CategoryResponse? Response = null);
