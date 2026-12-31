using TangyuanBackend.Dtos.Comment;
using TangyuanBackend.Dtos.Common;

namespace TangyuanBackend.Services.Comment;

public enum ListCommentsStatus
{
    Success,
    PostNotFound,
    ParentCommentNotFound
}

public record ListCommentsResult(ListCommentsStatus Status, PagedResponse<CommentResponse>? Response = null);
