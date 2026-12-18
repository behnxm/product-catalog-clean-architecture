using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository(ProductCatalogDbContext dbContext)
    : Repository<Product>(dbContext), IProductRepository
{
    public Task<Product?> GetByIdWithDetailsAsync(
        Guid id,
        bool asNoTracking = true,
        CancellationToken cancellationToken = default)
    {
        // Split query avoids Cartesian row multiplication across Category -> OptionGroups -> Options.
        var query = DbSet
            .AsSplitQuery()
            .Include(product => product.Category)
            .Include(product => product.OptionGroups.OrderBy(g => g.DisplayOrder).ThenBy(g => g.Name))
                .ThenInclude(group => group.Options.OrderBy(o => o.DisplayOrder).ThenBy(o => o.Name))
            .AsQueryable();

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return query.FirstOrDefaultAsync(product => product.Id == id, cancellationToken);
    }

    public async Task<Product?> GetBySlugWithDetailsAsync(string slug, CancellationToken cancellationToken = default)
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

        return await DbSet
            .AsNoTracking()
            .AsSplitQuery()
            .Include(product => product.Category)
            .Include(product => product.OptionGroups.OrderBy(g => g.DisplayOrder).ThenBy(g => g.Name))
                .ThenInclude(group => group.Options.OrderBy(o => o.DisplayOrder).ThenBy(o => o.Name))
            .FirstOrDefaultAsync(product => product.Slug == targetSlug, cancellationToken);
    }

    public Task<bool> ExistsBySkuAsync(
        string sku,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var targetSku = Sku.Create(sku);
        var query = DbSet.Where(product => product.Sku == targetSku);

        if (excludeId.HasValue)
        {
            query = query.Where(product => product.Id != excludeId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public Task<bool> ExistsBySlugAsync(
        string slug,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var targetSlug = Slug.Create(slug);
        var query = DbSet.Where(product => product.Slug == targetSlug);

        if (excludeId.HasValue)
        {
            query = query.Where(product => product.Id != excludeId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        string? search,
        Guid? categoryId,
        ProductStatus? status,
        decimal? minPrice,
        decimal? maxPrice,
        bool? isActive,
        string? sortBy,
        bool sortDescending,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .AsNoTracking()
            .Include(product => product.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(product =>
                product.Name.Contains(term) ||
                (product.ShortDescription != null && product.ShortDescription.Contains(term)));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(product => product.CategoryId == categoryId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(product => product.Status == status.Value);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(product => product.BasePrice.Amount >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(product => product.BasePrice.Amount <= maxPrice.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(product => product.IsActive == isActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = (sortBy?.Trim().ToLowerInvariant(), sortDescending) switch
        {
            ("name", true) => query.OrderByDescending(p => p.Name),
            ("name", false) => query.OrderBy(p => p.Name),
            ("price" or "baseprice", true) => query.OrderByDescending(p => p.BasePrice.Amount),
            ("price" or "baseprice", false) => query.OrderBy(p => p.BasePrice.Amount),
            ("stock" or "stockquantity", true) => query.OrderByDescending(p => p.StockQuantity),
            ("stock" or "stockquantity", false) => query.OrderBy(p => p.StockQuantity),
            ("createdat", true) => query.OrderByDescending(p => p.CreatedAtUtc),
            ("createdat", false) => query.OrderBy(p => p.CreatedAtUtc),
            (_, true) => query.OrderByDescending(p => p.CreatedAtUtc),
            _ => query.OrderBy(p => p.Name)
        };

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
