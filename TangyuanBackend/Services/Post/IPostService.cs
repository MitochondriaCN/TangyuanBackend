using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Post;

namespace TangyuanBackend.Services.Post;

public interface IPostService
{
    Task<PostResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<PostResponse?> GetLatestNoticeAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PostResponse>> GetRandomAsync(int count, CancellationToken cancellationToken = default);

    Task<ListPostsResult> ListByCategoryAsync(
        long categoryId,
        PageRequest request,
        CancellationToken cancellationToken = default);

    Task<ListPostsResult> ListByUserAsync(
        long userId,
        PageRequest request,
        CancellationToken cancellationToken = default);

    Task<CreatePostResult> CreateAsync(
        long authorId,
        bool canPostNotice,
        CreatePostRequest request,
        CancellationToken cancellationToken = default);

    Task<DeletePostResult> DeleteAsync(
        long id,
        long? requiredAuthorId = null,
        CancellationToken cancellationToken = default);
}
