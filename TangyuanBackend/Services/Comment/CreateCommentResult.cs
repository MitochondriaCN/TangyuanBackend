using TangyuanBackend.Dtos.Comment;

namespace TangyuanBackend.Services.Comment;

public enum CreateCommentStatus
{
    Success,
    AuthorNotFound,
    PostNotFound,
    ParentCommentNotFound,
    ParentCommentMismatch,
    InvalidContent
}

public record CreateCommentResult(CreateCommentStatus Status, CommentResponse? Response = null);
