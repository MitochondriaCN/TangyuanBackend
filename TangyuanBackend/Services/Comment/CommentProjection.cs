using System.Linq.Expressions;
using TangyuanBackend.Dtos.Comment;

namespace TangyuanBackend.Services.Comment;

internal static class CommentProjection
{
    public static readonly Expression<Func<Models.Comment, CommentResponse>> ToResponse =
        c => new CommentResponse(
            c.Id,
            c.PostId,
            c.ParentCommentId,
            c.AuthorId,
            c.Author.Nickname.Value,
            c.Author.AvatarGuid,
            c.Content,
            c.ImageGuid,
            c.CreatedAt);
}
