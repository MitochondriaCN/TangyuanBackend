using Microsoft.EntityFrameworkCore;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Post;
using TangyuanBackend.Infra;
using TangyuanBackend.Models;

namespace TangyuanBackend.Services.Post;

public class PostService(AppDbContext db) : IPostService
{
    public async Task<PostResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var row = await db.Posts.AsNoTracking()
            .Where(p => p.Id == id && p.IsVisible)
            .Select(PostProjection.ToRow)
            .SingleOrDefaultAsync(cancellationToken);

        return row?.ToResponse();
    }

    public async Task<PostResponse?> GetLatestNoticeAsync(CancellationToken cancellationToken = default)
    {
        var row = await db.Posts.AsNoTracking()
            .Where(p => p.SectionId == PostSections.Notice && p.IsVisible)
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Select(PostProjection.ToRow)
            .FirstOrDefaultAsync(cancellationToken);

        return row?.ToResponse();
    }

    public async Task<IReadOnlyList<PostResponse>> GetRandomAsync(
        int count,
        CancellationToken cancellationToken = default)
    {
        var oneWeekAgo = DateTimeOffset.UtcNow.AddDays(-7);

        var recentIds = await db.Posts.AsNoTracking()
            .Where(p => p.IsVisible && p.CreatedAt >= oneWeekAgo)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

        var selectedIds = SampleDistinct(recentIds, count);

        if (selectedIds.Count < count)
        {
            var remaining = count - selectedIds.Count;
            var olderIds = await db.Posts.AsNoTracking()
                .Where(p => p.IsVisible && p.CreatedAt < oneWeekAgo)
                .Select(p => p.Id)
                .ToListAsync(cancellationToken);

            selectedIds.AddRange(SampleDistinct(olderIds, remaining));
        }

        if (selectedIds.Count == 0)
            return [];

        var rows = await db.Posts.AsNoTracking()
            .Where(p => selectedIds.Contains(p.Id))
            .Select(PostProjection.ToRow)
            .ToListAsync(cancellationToken);

        var rowMap = rows.ToDictionary(r => r.Id);
        return selectedIds
            .Where(rowMap.ContainsKey)
            .Select(id => rowMap[id].ToResponse())
            .ToList();
    }

    public async Task<ListPostsResult> ListByCategoryAsync(
        long categoryId,
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Categories.AsNoTracking().AnyAsync(c => c.Id == categoryId, cancellationToken))
            return new ListPostsResult(ListPostsStatus.CategoryNotFound);

        var query = db.Posts.AsNoTracking()
            .Where(p => p.CategoryId == categoryId && p.IsVisible)
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id);

        var paged = await ToPagedAsync(query, request, cancellationToken);
        return new ListPostsResult(ListPostsStatus.Success, paged);
    }

    public async Task<ListPostsResult> ListByUserAsync(
        long userId,
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId, cancellationToken))
            return new ListPostsResult(ListPostsStatus.UserNotFound);

        var query = db.Posts.AsNoTracking()
            .Where(p => p.AuthorId == userId && p.IsVisible)
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id);

        var paged = await ToPagedAsync(query, request, cancellationToken);
        return new ListPostsResult(ListPostsStatus.Success, paged);
    }

    public async Task<CreatePostResult> CreateAsync(
        long authorId,
        bool canPostNotice,
        CreatePostRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.SectionId == PostSections.Notice && !canPostNotice)
            return new CreatePostResult(CreatePostStatus.ForbiddenSection);

        var content = request.Content.Trim();
        if (string.IsNullOrWhiteSpace(content))
            return new CreatePostResult(CreatePostStatus.InvalidContent);

        var author = await db.Users.SingleOrDefaultAsync(u => u.Id == authorId, cancellationToken);
        if (author is null)
            return new CreatePostResult(CreatePostStatus.AuthorNotFound);

        var category = await db.Categories.SingleOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);
        if (category is null)
            return new CreatePostResult(CreatePostStatus.CategoryNotFound);

        var images = request.ImageGuids?
            .Where(g => g != Guid.Empty)
            .Take(3)
            .ToArray() ?? [];

        var post = new Models.Post
        {
            Author = author,
            Category = category,
            SectionId = request.SectionId,
            Content = content,
            Image1Guid = images.Length > 0 ? images[0] : null,
            Image2Guid = images.Length > 1 ? images[1] : null,
            Image3Guid = images.Length > 2 ? images[2] : null,
            IsVisible = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Posts.Add(post);
        await db.SaveChangesAsync(cancellationToken);

        return new CreatePostResult(
            CreatePostStatus.Success,
            new PostResponse(
                post.Id,
                author.Id,
                author.Nickname.Value,
                author.AvatarGuid,
                category.Id,
                category.Name.Value,
                post.SectionId,
                post.Content,
                images,
                post.IsVisible,
                post.CreatedAt));
    }

    public async Task<DeletePostResult> DeleteAsync(
        long id,
        long? requiredAuthorId = null,
        CancellationToken cancellationToken = default)
    {
        var post = await db.Posts.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (post is null)
            return new DeletePostResult(DeletePostStatus.NotFound);

        if (requiredAuthorId is { } authorId && post.AuthorId != authorId)
            return new DeletePostResult(DeletePostStatus.Forbidden);

        var comments = await db.Comments
            .Where(c => c.PostId == id)
            .ToListAsync(cancellationToken);
        if (comments.Count > 0)
        {
            foreach (var comment in comments)
                comment.ParentCommentId = null;
            await db.SaveChangesAsync(cancellationToken);
            db.Comments.RemoveRange(comments);
        }

        db.Posts.Remove(post);
        await db.SaveChangesAsync(cancellationToken);

        return new DeletePostResult(DeletePostStatus.Success);
    }

    private static async Task<PagedResponse<PostResponse>> ToPagedAsync(
        IQueryable<Models.Post> query,
        PageRequest request,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.LongCountAsync(cancellationToken);
        var rows = await query
            .Skip(request.Skip)
            .Take(request.PageSize)
            .Select(PostProjection.ToRow)
            .ToListAsync(cancellationToken);

        return new PagedResponse<PostResponse>(
            rows.Select(r => r.ToResponse()).ToList(),
            request.Page,
            request.PageSize,
            totalCount);
    }

    private static List<long> SampleDistinct(List<long> source, int count)
    {
        if (source.Count == 0 || count <= 0)
            return [];

        var take = Math.Min(count, source.Count);
        for (var i = 0; i < take; i++)
        {
            var j = Random.Shared.Next(i, source.Count);
            (source[i], source[j]) = (source[j], source[i]);
        }

        return source.GetRange(0, take);
    }
}
