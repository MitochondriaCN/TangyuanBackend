namespace TangyuanBackend.Services.Comment;

public enum DeleteCommentStatus
{
    Success,
    NotFound,
    Forbidden
}

public record DeleteCommentResult(DeleteCommentStatus Status);
