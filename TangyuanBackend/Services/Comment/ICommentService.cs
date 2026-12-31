using TangyuanBackend.Dtos.Comment;
using TangyuanBackend.Dtos.Common;

namespace TangyuanBackend.Services.Comment;

public interface ICommentService
{
    Task<CommentResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<ListCommentsResult> ListByPostAsync(
        long postId,
        bool topLevelOnly,
        PageRequest request,
        CancellationToken cancellationToken = default);

    Task<ListCommentsResult> ListRepliesAsync(
        long parentCommentId,
        PageRequest request,
        CancellationToken cancellationToken = default);

    Task<CreateCommentResult> CreateAsync(
        long authorId,
        CreateCommentRequest request,
        CancellationToken cancellationToken = default);

    Task<DeleteCommentResult> DeleteAsync(
        long id,
        long? requiredAuthorId = null,
        CancellationToken cancellationToken = default);
}
