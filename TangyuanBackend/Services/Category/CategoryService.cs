using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TangyuanBackend.Dtos.Category;
using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Infra;
using TangyuanBackend.Models.ValueObjects;

namespace TangyuanBackend.Services.Category;

public class CategoryService(AppDbContext db) : ICategoryService
{
    private static readonly Expression<Func<Models.Category, CategoryResponse>> ToResponse =
        c => new CategoryResponse(
            c.Id,
            c.Name.Value,
            c.Description,
            c.CreatedAt,
            c.UpdatedAt);

    public Task<CategoryResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        db.Categories.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(ToResponse)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PagedResponse<CategoryResponse>> ListAsync(
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = db.Categories.AsNoTracking().OrderBy(c => c.Id);
        var totalCount = await query.LongCountAsync(cancellationToken);
        var items = await query
            .Skip(request.Skip)
            .Take(request.PageSize)
            .Select(ToResponse)
            .ToListAsync(cancellationToken);

        return new PagedResponse<CategoryResponse>(items, request.Page, request.PageSize, totalCount);
    }

    public async Task<CategoryStatsResponse?> GetStatsAsync(long id, CancellationToken cancellationToken = default)
    {
        if (!await db.Categories.AsNoTracking().AnyAsync(c => c.Id == id, cancellationToken))
            return null;

        var now = DateTimeOffset.UtcNow;
        var since24Hours = now.AddDays(-1);
        var since7Days = now.AddDays(-7);

        var baseQuery = db.Posts.AsNoTracking().Where(p => p.CategoryId == id && p.IsVisible);
        var totalCount = await baseQuery.LongCountAsync(cancellationToken);
        var count24Hours = await baseQuery.Where(p => p.CreatedAt >= since24Hours).LongCountAsync(cancellationToken);
        var count7Days = await baseQuery.Where(p => p.CreatedAt >= since7Days).LongCountAsync(cancellationToken);

        return new CategoryStatsResponse(id, totalCount, count24Hours, count7Days);
    }

    public async Task<CreateCategoryResult> CreateAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        NonEmptyName name;
        try
        {
            name = new NonEmptyName(request.Name);
        }
        catch (ArgumentException)
        {
            return new CreateCategoryResult(CreateCategoryStatus.InvalidName);
        }

        if (await db.Categories.AnyAsync(c => c.Name.Value == name.Value, cancellationToken))
            return new CreateCategoryResult(CreateCategoryStatus.NameAlreadyExists);

        var now = DateTimeOffset.UtcNow;
        var category = new Models.Category
        {
            Name = name,
            Description = request.Description.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Categories.Add(category);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return new CreateCategoryResult(CreateCategoryStatus.NameAlreadyExists);
        }

        return new CreateCategoryResult(
            CreateCategoryStatus.Success,
            new CategoryResponse(category.Id, category.Name.Value, category.Description, category.CreatedAt, category.UpdatedAt));
    }

    public async Task<UpdateCategoryResult> UpdateAsync(
        long id,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        NonEmptyName name;
        try
        {
            name = new NonEmptyName(request.Name);
        }
        catch (ArgumentException)
        {
            return new UpdateCategoryResult(UpdateCategoryStatus.InvalidName);
        }

        var category = await db.Categories.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            return new UpdateCategoryResult(UpdateCategoryStatus.NotFound);

        if (await db.Categories.AnyAsync(c => c.Id != id && c.Name.Value == name.Value, cancellationToken))
            return new UpdateCategoryResult(UpdateCategoryStatus.NameAlreadyExists);

        category.Name = name;
        category.Description = request.Description.Trim();
        category.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return new UpdateCategoryResult(UpdateCategoryStatus.NameAlreadyExists);
        }

        return new UpdateCategoryResult(
            UpdateCategoryStatus.Success,
            new CategoryResponse(category.Id, category.Name.Value, category.Description, category.CreatedAt, category.UpdatedAt));
    }

    public async Task<DeleteCategoryResult> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        var category = await db.Categories.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            return new DeleteCategoryResult(DeleteCategoryStatus.NotFound);

        if (await db.Posts.AnyAsync(p => p.CategoryId == id, cancellationToken))
            return new DeleteCategoryResult(DeleteCategoryStatus.HasPosts);

        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);

        return new DeleteCategoryResult(DeleteCategoryStatus.Success);
    }
}
