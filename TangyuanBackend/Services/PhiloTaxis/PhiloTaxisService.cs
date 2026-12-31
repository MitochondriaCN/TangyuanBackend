using Microsoft.EntityFrameworkCore;
using TangyuanBackend.Dtos.PhiloTaxis;
using TangyuanBackend.Dtos.Post;
using TangyuanBackend.Infra;
using TangyuanBackend.Services.Post;

namespace TangyuanBackend.Services.PhiloTaxis;

public class PhiloTaxisService(AppDbContext db) : IPhiloTaxisService
{
    private const int MaxLookbackWeeks = 25;

    public async Task<IReadOnlyList<PostResponse>> RecommendAsync(
        RecommendPostsRequest request,
        CancellationToken cancellationToken = default)
    {
        var excludeSet = request.ExcludePostIds is { Count: > 0 }
            ? request.ExcludePostIds.ToHashSet()
            : new HashSet<long>();

        var now = DateTimeOffset.UtcNow;
        var selectedIds = new List<long>(request.Count);

        for (var w = 0; w < MaxLookbackWeeks && selectedIds.Count < request.Count; w++)
        {
            var end = now.AddDays(-7 * w);
            var start = now.AddDays(-7 * (w + 1));

            var windowCandidates = await db.Posts.AsNoTracking()
                .Where(p => p.IsVisible
                            && p.SectionId == request.SectionId
                            && p.CreatedAt >= start
                            && p.CreatedAt < end)
                .Select(p => new Candidate(p.Id, p.CategoryId))
                .ToListAsync(cancellationToken);

            var filtered = excludeSet.Count > 0
                ? windowCandidates.Where(c => !excludeSet.Contains(c.Id)).ToList()
                : windowCandidates;

            if (filtered.Count == 0)
                continue;

            var needed = request.Count - selectedIds.Count;
            var picked = request.CategoryBalanced
                ? SampleBalancedByCategory(filtered, needed)
                : SampleUniform(filtered, needed);

            foreach (var id in picked)
            {
                selectedIds.Add(id);
                excludeSet.Add(id);
            }
        }

        return await LoadOrderedPostsAsync(selectedIds, cancellationToken);
    }

    public async Task<IReadOnlyList<PostResponse>> GetByWeekAsync(
        int weeksAgo,
        int? sectionId = null,
        int count = 20,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var end = now.AddDays(-7 * weeksAgo);
        var start = now.AddDays(-7 * (weeksAgo + 1));

        var query = db.Posts.AsNoTracking()
            .Where(p => p.IsVisible && p.CreatedAt >= start && p.CreatedAt < end);

        if (sectionId is { } targetSection)
            query = query.Where(p => p.SectionId == targetSection);

        var candidates = await query
            .Select(p => new Candidate(p.Id, p.CategoryId))
            .ToListAsync(cancellationToken);

        var selectedIds = SampleUniform(candidates, count);
        return await LoadOrderedPostsAsync(selectedIds, cancellationToken);
    }

    private async Task<IReadOnlyList<PostResponse>> LoadOrderedPostsAsync(
        List<long> orderedIds,
        CancellationToken cancellationToken)
    {
        if (orderedIds.Count == 0)
            return [];

        var rows = await db.Posts.AsNoTracking()
            .Where(p => orderedIds.Contains(p.Id))
            .Select(PostProjection.ToRow)
            .ToListAsync(cancellationToken);

        var map = rows.ToDictionary(r => r.Id);
        return orderedIds
            .Where(map.ContainsKey)
            .Select(id => map[id].ToResponse())
            .ToList();
    }

    private static List<long> SampleUniform(List<Candidate> candidates, int count)
    {
        var take = Math.Min(count, candidates.Count);
        for (var i = 0; i < take; i++)
        {
            var j = Random.Shared.Next(i, candidates.Count);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }

        var result = new List<long>(take);
        for (var i = 0; i < take; i++)
            result.Add(candidates[i].Id);

        return result;
    }

    private static List<long> SampleBalancedByCategory(List<Candidate> candidates, int count)
    {
        var buckets = candidates
            .GroupBy(c => c.CategoryId)
            .Select(g =>
            {
                var ids = g.Select(x => x.Id).ToList();
                Shuffle(ids);
                return new Queue<long>(ids);
            })
            .ToList();

        Shuffle(buckets);

        var result = new List<long>(Math.Min(count, candidates.Count));
        while (result.Count < count && buckets.Count > 0)
        {
            for (var i = buckets.Count - 1; i >= 0 && result.Count < count; i--)
            {
                result.Add(buckets[i].Dequeue());
                if (buckets[i].Count == 0)
                    buckets.RemoveAt(i);
            }
        }

        return result;
    }

    private static void Shuffle<T>(List<T> items)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = Random.Shared.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    private readonly record struct Candidate(long Id, long CategoryId);
}
