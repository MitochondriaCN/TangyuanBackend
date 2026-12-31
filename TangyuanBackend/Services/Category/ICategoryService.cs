using TangyuanBackend.Dtos.Category;
using TangyuanBackend.Dtos.Common;

namespace TangyuanBackend.Services.Category;

public interface ICategoryService
{
    Task<CategoryResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<PagedResponse<CategoryResponse>> ListAsync(PageRequest request, CancellationToken cancellationToken = default);

    Task<CategoryStatsResponse?> GetStatsAsync(long id, CancellationToken cancellationToken = default);

    Task<CreateCategoryResult> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);

    Task<UpdateCategoryResult> UpdateAsync(
        long id,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<DeleteCategoryResult> DeleteAsync(long id, CancellationToken cancellationToken = default);
}
