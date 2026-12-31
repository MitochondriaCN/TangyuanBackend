using Microsoft.EntityFrameworkCore;
using TangyuanBackend.Dtos.Comment;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.Post;
using TangyuanBackend.Dtos.User;
using TangyuanBackend.Infra;
using TangyuanBackend.Services.Comment;
using TangyuanBackend.Services.Post;

namespace TangyuanBackend.Services.Search;

public class SearchService(AppDbContext db) : ISearchService
{
    public async Task<PagedResponse<PostResponse>> SearchPostsAsync(
        string keyword,
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var term = keyword.Trim();
        if (string.IsNullOrEmpty(term))
            return new PagedResponse<PostResponse>([], request.Page, request.PageSize, 0);

        IQueryable<Models.Post> query = db.Posts.AsNoTracking().Where(p => p.IsVisible);

        if (db.Database.IsNpgsql())
        {
            var pattern = $"%{EscapeLikePattern(term)}%";
            query = query
                .Where(p =>
                    EF.Functions.ILike(p.Content, pattern, "\\")
                    || EF.Functions.TrigramsAreSimilar(p.Content, term))
                .OrderByDescending(p => EF.Functions.ILike(p.Content, pattern, "\\"))
                .ThenByDescending(p => EF.Functions.TrigramsSimilarity(p.Content, term))
                .ThenByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id);
        }
        else
        {
            var lowerTerm = term.ToLowerInvariant();
            query = query
                .Where(p => p.Content.ToLower().Contains(lowerTerm))
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id);
        }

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

    public async Task<PagedResponse<PublicUserDto>> SearchUsersAsync(
        string keyword,
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var term = keyword.Trim();
        if (string.IsNullOrEmpty(term))
            return new PagedResponse<PublicUserDto>([], request.Page, request.PageSize, 0);

        IQueryable<Models.User> query = db.Users.AsNoTracking();

        if (db.Database.IsNpgsql())
        {
            var pattern = $"%{EscapeLikePattern(term)}%";
            query = query
                .Where(u =>
                    EF.Functions.ILike(u.Nickname.Value, pattern, "\\")
                    || EF.Functions.TrigramsAreSimilar(u.Nickname.Value, term))
                .OrderByDescending(u => EF.Functions.ILike(u.Nickname.Value, pattern, "\\"))
                .ThenByDescending(u => EF.Functions.TrigramsSimilarity(u.Nickname.Value, term))
                .ThenBy(u => u.Id);
        }
        else
        {
            var lowerTerm = term.ToLowerInvariant();
            query = query
                .Where(u => u.Nickname.Value.ToLower().Contains(lowerTerm))
                .OrderBy(u => u.Id);
        }

        var totalCount = await query.LongCountAsync(cancellationToken);
        var items = await query
            .Skip(request.Skip)
            .Take(request.PageSize)
            .Select(u => new PublicUserDto(
                u.Id,
                u.Nickname.Value,
                u.AvatarGuid,
                u.IsoRegionName,
                u.Bio,
                u.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResponse<PublicUserDto>(items, request.Page, request.PageSize, totalCount);
    }

    public async Task<PagedResponse<CommentResponse>> SearchCommentsAsync(
        string keyword,
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var term = keyword.Trim();
        if (string.IsNullOrEmpty(term))
            return new PagedResponse<CommentResponse>([], request.Page, request.PageSize, 0);

        IQueryable<Models.Comment> query = db.Comments.AsNoTracking()
            .Where(c => c.Post.IsVisible);

        if (db.Database.IsNpgsql())
        {
            var pattern = $"%{EscapeLikePattern(term)}%";
            query = query
                .Where(c =>
                    EF.Functions.ILike(c.Content, pattern, "\\")
                    || EF.Functions.TrigramsAreSimilar(c.Content, term))
                .OrderByDescending(c => EF.Functions.ILike(c.Content, pattern, "\\"))
                .ThenByDescending(c => EF.Functions.TrigramsSimilarity(c.Content, term))
                .ThenByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.Id);
        }
        else
        {
            var lowerTerm = term.ToLowerInvariant();
            query = query
                .Where(c => c.Content.ToLower().Contains(lowerTerm))
                .OrderByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.Id);
        }

        var totalCount = await query.LongCountAsync(cancellationToken);
        var items = await query
            .Skip(request.Skip)
            .Take(request.PageSize)
            .Select(CommentProjection.ToResponse)
            .ToListAsync(cancellationToken);

        return new PagedResponse<CommentResponse>(items, request.Page, request.PageSize, totalCount);
    }

    private static string EscapeLikePattern(string value) =>
        value
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
}
