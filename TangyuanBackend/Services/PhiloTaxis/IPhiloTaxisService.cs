using TangyuanBackend.Dtos.PhiloTaxis;
using TangyuanBackend.Dtos.Post;

namespace TangyuanBackend.Services.PhiloTaxis;

public interface IPhiloTaxisService
{
    Task<IReadOnlyList<PostResponse>> RecommendAsync(
        RecommendPostsRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PostResponse>> GetByWeekAsync(
        int weeksAgo,
        int? sectionId = null,
        int count = 20,
        CancellationToken cancellationToken = default);
}
