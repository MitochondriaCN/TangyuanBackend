using TangyuanBackend.Dtos.Post;

namespace TangyuanBackend.Services.Post;

public enum CreatePostStatus
{
    Success,
    AuthorNotFound,
    CategoryNotFound,
    ForbiddenSection,
    InvalidContent
}

public record CreatePostResult(CreatePostStatus Status, PostResponse? Response = null);
