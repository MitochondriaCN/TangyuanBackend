namespace TangyuanBackend.Services.Category;

public enum DeleteCategoryStatus
{
    Success,
    NotFound,
    HasPosts
}

public record DeleteCategoryResult(DeleteCategoryStatus Status);
