using TangyuanBackend.Dtos.Comment;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Post;
using TangyuanBackend.Dtos.User;

namespace TangyuanBackend.Services.Search;

public interface ISearchService
{
    Task<PagedResponse<PostResponse>> SearchPostsAsync(
        string keyword,
        PageRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<PublicUserDto>> SearchUsersAsync(
        string keyword,
        PageRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<CommentResponse>> SearchCommentsAsync(
        string keyword,
        PageRequest request,
        CancellationToken cancellationToken = default);
}
