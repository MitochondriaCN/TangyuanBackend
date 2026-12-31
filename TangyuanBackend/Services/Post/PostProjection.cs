using System.Linq.Expressions;
using TangyuanBackend.Dtos.Post;

namespace TangyuanBackend.Services.Post;

internal sealed record PostRow(
    long Id,
    long AuthorId,
    string AuthorNickname,
    Guid? AuthorAvatarGuid,
    long CategoryId,
    string CategoryName,
    int SectionId,
    string Content,
    Guid? Image1Guid,
    Guid? Image2Guid,
    Guid? Image3Guid,
    bool IsVisible,
    DateTimeOffset CreatedAt)
{
    public PostResponse ToResponse()
    {
        var images = new List<Guid>(3);
        if (Image1Guid is { } img1) images.Add(img1);
        if (Image2Guid is { } img2) images.Add(img2);
        if (Image3Guid is { } img3) images.Add(img3);

        return new PostResponse(
            Id,
            AuthorId,
            AuthorNickname,
            AuthorAvatarGuid,
            CategoryId,
            CategoryName,
            SectionId,
            Content,
            images,
            IsVisible,
            CreatedAt);
    }
}

internal static class PostProjection
{
    public static readonly Expression<Func<Models.Post, PostRow>> ToRow =
        p => new PostRow(
            p.Id,
            p.AuthorId,
            p.Author.Nickname.Value,
            p.Author.AvatarGuid,
            p.CategoryId,
            p.Category.Name.Value,
            p.SectionId,
            p.Content,
            p.Image1Guid,
            p.Image2Guid,
            p.Image3Guid,
            p.IsVisible,
            p.CreatedAt);
}
