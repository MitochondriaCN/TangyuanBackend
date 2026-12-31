namespace TangyuanBackend.Dtos.Comment;

public record CommentResponse(
    long Id,
    long PostId,
    long? ParentCommentId,
    long AuthorId,
    string AuthorNickname,
    Guid? AuthorAvatarGuid,
    string Content,
    Guid? ImageGuid,
    DateTimeOffset CreatedAt);
