using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Post;

namespace TangyuanBackend.Services.Post;

public enum ListPostsStatus
{
    Success,
    CategoryNotFound,
    UserNotFound
}

public record ListPostsResult(ListPostsStatus Status, PagedResponse<PostResponse>? Response = null);
