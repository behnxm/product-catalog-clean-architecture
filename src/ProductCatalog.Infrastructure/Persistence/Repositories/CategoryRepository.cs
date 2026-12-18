using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Infrastructure.Persistence.Repositories;

public sealed class CategoryRepository(ProductCatalogDbContext dbContext)
    : Repository<Category>(dbContext), ICategoryRepository
{
    public Task<Category?> GetByIdWithSubCategoriesAsync(Guid id, CancellationToken cancellationToken = default) =>
        DbSet.AsNoTracking()
            .Include(category => category.ParentCategory)
            .Include(category => category.SubCategories.OrderBy(sub => sub.DisplayOrder).ThenBy(sub => sub.Name))
            .FirstOrDefaultAsync(category => category.Id == id, cancellationToken);

    public async Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        Slug targetSlug;
        try
        {
            targetSlug = Slug.Create(slug);
        }
        catch (DomainException)
        {
            return null;
        }

        return await DbSet.AsNoTracking()
            .Include(category => category.ParentCategory)
            .Include(category => category.SubCategories.OrderBy(sub => sub.DisplayOrder).ThenBy(sub => sub.Name))
            .FirstOrDefaultAsync(category => category.Slug == targetSlug, cancellationToken);
    }

    public Task<bool> ExistsBySlugAsync(
        string slug,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var targetSlug = Slug.Create(slug);
        var query = DbSet.Where(category => category.Slug == targetSlug);

        if (excludeId.HasValue)
        {
            query = query.Where(category => category.Id != excludeId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public Task<bool> HasProductsAsync(Guid categoryId, CancellationToken cancellationToken = default) =>
        DbContext.Products.AnyAsync(product => product.CategoryId == categoryId, cancellationToken);

    public Task<bool> HasSubCategoriesAsync(Guid categoryId, CancellationToken cancellationToken = default) =>
        DbSet.AnyAsync(category => category.ParentCategoryId == categoryId, cancellationToken);

    public async Task<(IReadOnlyList<Category> Items, int TotalCount)> GetPagedAsync(
        string? search,
        Guid? parentCategoryId,
        bool? isActive,
        string? sortBy,
        bool sortDescending,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(category =>
                category.Name.Contains(term) ||
                (category.Description != null && category.Description.Contains(term)));
        }

        if (parentCategoryId.HasValue)
        {
            query = query.Where(category => category.ParentCategoryId == parentCategoryId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(category => category.IsActive == isActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = (sortBy?.Trim().ToLowerInvariant(), sortDescending) switch
        {
            ("name", true) => query.OrderByDescending(c => c.Name),
            ("name", false) => query.OrderBy(c => c.Name),
            ("createdat", true) => query.OrderByDescending(c => c.CreatedAtUtc),
            ("createdat", false) => query.OrderBy(c => c.CreatedAtUtc),
            ("displayorder", true) => query.OrderByDescending(c => c.DisplayOrder).ThenBy(c => c.Name),
            ("displayorder", false) => query.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name),
            (_, true) => query.OrderByDescending(c => c.DisplayOrder).ThenByDescending(c => c.Name),
            _ => query.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
        };

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
