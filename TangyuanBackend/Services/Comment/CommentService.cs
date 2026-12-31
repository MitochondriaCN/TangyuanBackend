using Microsoft.EntityFrameworkCore;
using TangyuanBackend.Dtos.Comment;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Infra;
using TangyuanBackend.Models;

namespace TangyuanBackend.Services.Comment;

public class CommentService(AppDbContext db) : ICommentService
{
    public Task<CommentResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        db.Comments.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(CommentProjection.ToResponse)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<ListCommentsResult> ListByPostAsync(
        long postId,
        bool topLevelOnly,
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Posts.AsNoTracking().AnyAsync(p => p.Id == postId && p.IsVisible, cancellationToken))
            return new ListCommentsResult(ListCommentsStatus.PostNotFound);

        var query = db.Comments.AsNoTracking()
            .Where(c => c.PostId == postId);

        if (topLevelOnly)
            query = query.Where(c => c.ParentCommentId == null);

        var ordered = query.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id);
        var paged = await ToPagedAsync(ordered, request, cancellationToken);
        return new ListCommentsResult(ListCommentsStatus.Success, paged);
    }

    public async Task<ListCommentsResult> ListRepliesAsync(
        long parentCommentId,
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Comments.AsNoTracking().AnyAsync(c => c.Id == parentCommentId, cancellationToken))
            return new ListCommentsResult(ListCommentsStatus.ParentCommentNotFound);

        var query = db.Comments.AsNoTracking()
            .Where(c => c.ParentCommentId == parentCommentId)
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id);

        var paged = await ToPagedAsync(query, request, cancellationToken);
        return new ListCommentsResult(ListCommentsStatus.Success, paged);
    }

    public async Task<CreateCommentResult> CreateAsync(
        long authorId,
        CreateCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        var content = request.Content.Trim();
        if (string.IsNullOrWhiteSpace(content))
            return new CreateCommentResult(CreateCommentStatus.InvalidContent);

        var author = await db.Users.SingleOrDefaultAsync(u => u.Id == authorId, cancellationToken);
        if (author is null)
            return new CreateCommentResult(CreateCommentStatus.AuthorNotFound);

        var post = await db.Posts
            .Include(p => p.Author)
            .SingleOrDefaultAsync(p => p.Id == request.PostId && p.IsVisible, cancellationToken);
        if (post is null)
            return new CreateCommentResult(CreateCommentStatus.PostNotFound);

        Models.Comment? parentComment = null;
        if (request.ParentCommentId is { } parentId)
        {
            parentComment = await db.Comments
                .Include(c => c.Author)
                .SingleOrDefaultAsync(c => c.Id == parentId, cancellationToken);
            if (parentComment is null)
                return new CreateCommentResult(CreateCommentStatus.ParentCommentNotFound);
            if (parentComment.PostId != post.Id)
                return new CreateCommentResult(CreateCommentStatus.ParentCommentMismatch);
        }

        var now = DateTimeOffset.UtcNow;
        var comment = new Models.Comment
        {
            Post = post,
            Author = author,
            ParentComment = parentComment,
            Content = content,
            ImageGuid = request.ImageGuid is { } g && g != Guid.Empty ? g : null,
            CreatedAt = now
        };

        db.Comments.Add(comment);
        await db.SaveChangesAsync(cancellationToken);

        await CreateNotificationsAsync(comment, post, parentComment, author, now, cancellationToken);

        return new CreateCommentResult(
            CreateCommentStatus.Success,
            new CommentResponse(
                comment.Id,
                post.Id,
                parentComment?.Id,
                author.Id,
                author.Nickname.Value,
                author.AvatarGuid,
                comment.Content,
                comment.ImageGuid,
                comment.CreatedAt));
    }

    public async Task<DeleteCommentResult> DeleteAsync(
        long id,
        long? requiredAuthorId = null,
        CancellationToken cancellationToken = default)
    {
        var comment = await db.Comments.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (comment is null)
            return new DeleteCommentResult(DeleteCommentStatus.NotFound);

        if (requiredAuthorId is { } authorId && comment.AuthorId != authorId)
            return new DeleteCommentResult(DeleteCommentStatus.Forbidden);

        var postComments = await db.Comments
            .Where(c => c.PostId == comment.PostId)
            .ToListAsync(cancellationToken);

        var toDeleteIds = CollectSubtreeIds(postComments, id);
        var toDelete = postComments.Where(c => toDeleteIds.Contains(c.Id)).ToList();

        foreach (var item in toDelete)
            item.ParentCommentId = null;
        await db.SaveChangesAsync(cancellationToken);

        db.Comments.RemoveRange(toDelete);
        await db.SaveChangesAsync(cancellationToken);

        return new DeleteCommentResult(DeleteCommentStatus.Success);
    }

    private async Task CreateNotificationsAsync(
        Models.Comment comment,
        Models.Post post,
        Models.Comment? parentComment,
        Models.User actor,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var notifications = new List<Models.Notification>();
        var notifiedUserIds = new HashSet<long> { actor.Id };

        if (notifiedUserIds.Add(post.AuthorId))
        {
            notifications.Add(new Models.Notification
            {
                Type = NotificationType.Comment,
                TargetUserId = post.AuthorId,
                TargetUser = post.Author,
                ActorUserId = actor.Id,
                ActorUser = actor,
                SourceType = NotificationSourceType.Comment,
                SourceId = comment.Id,
                IsRead = false,
                CreatedAt = now
            });
        }

        if (parentComment is not null)
        {
            var replyTargetIds = new HashSet<long>();
            if (notifiedUserIds.Add(parentComment.AuthorId))
                replyTargetIds.Add(parentComment.AuthorId);

            var siblingAuthorIds = await db.Comments.AsNoTracking()
                .Where(c => c.ParentCommentId == parentComment.Id && c.Id != comment.Id)
                .Select(c => c.AuthorId)
                .Distinct()
                .ToListAsync(cancellationToken);

            foreach (var siblingUserId in siblingAuthorIds)
            {
                if (notifiedUserIds.Add(siblingUserId))
                    replyTargetIds.Add(siblingUserId);
            }

            if (replyTargetIds.Count > 0)
            {
                var targetUsers = await db.Users
                    .Where(u => replyTargetIds.Contains(u.Id))
                    .ToListAsync(cancellationToken);

                foreach (var target in targetUsers)
                {
                    notifications.Add(new Models.Notification
                    {
                        Type = NotificationType.Reply,
                        TargetUserId = target.Id,
                        TargetUser = target,
                        ActorUserId = actor.Id,
                        ActorUser = actor,
                        SourceType = NotificationSourceType.Comment,
                        SourceId = comment.Id,
                        IsRead = false,
                        CreatedAt = now
                    });
                }
            }
        }

        if (notifications.Count > 0)
        {
            db.Notifications.AddRange(notifications);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static HashSet<long> CollectSubtreeIds(List<Models.Comment> postComments, long rootId)
    {
        var childrenMap = postComments
            .Where(c => c.ParentCommentId is not null)
            .GroupBy(c => c.ParentCommentId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(c => c.Id).ToList());

        var result = new HashSet<long> { rootId };
        var queue = new Queue<long>();
        queue.Enqueue(rootId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!childrenMap.TryGetValue(current, out var children))
                continue;

            foreach (var childId in children)
            {
                if (result.Add(childId))
                    queue.Enqueue(childId);
            }
        }

        return result;
    }

    private static async Task<PagedResponse<CommentResponse>> ToPagedAsync(
        IQueryable<Models.Comment> query,
        PageRequest request,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.LongCountAsync(cancellationToken);
        var items = await query
            .Skip(request.Skip)
            .Take(request.PageSize)
            .Select(CommentProjection.ToResponse)
            .ToListAsync(cancellationToken);

        return new PagedResponse<CommentResponse>(items, request.Page, request.PageSize, totalCount);
    }
}
