namespace TangyuanBackend.Dtos.Post;

public record PostResponse(
    long Id,
    long AuthorId,
    string AuthorNickname,
    Guid? AuthorAvatarGuid,
    long CategoryId,
    string CategoryName,
    int SectionId,
    string Content,
    IReadOnlyList<Guid> ImageGuids,
    bool IsVisible,
    DateTimeOffset CreatedAt);
