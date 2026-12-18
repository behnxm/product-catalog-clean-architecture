using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Infrastructure.Persistence.Repositories;

public sealed class ProductOptionGroupRepository(ProductCatalogDbContext dbContext)
    : Repository<ProductOptionGroup>(dbContext), IProductOptionGroupRepository
{
    public Task<ProductOptionGroup?> GetByIdWithOptionsAsync(
        Guid id,
        bool asNoTracking = true,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(group => group.Options.OrderBy(o => o.DisplayOrder).ThenBy(o => o.Name))
            .AsQueryable();

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return query.FirstOrDefaultAsync(group => group.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<ProductOptionGroup>> GetByProductIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default) =>
        await DbSet
            .AsNoTracking()
            .Include(group => group.Options.OrderBy(o => o.DisplayOrder).ThenBy(o => o.Name))
            .Where(group => group.ProductId == productId)
            .OrderBy(group => group.DisplayOrder)
            .ThenBy(group => group.Name)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsByNameInProductAsync(
        Guid productId,
        string name,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLowerInvariant();
        var query = DbSet.Where(group =>
            group.ProductId == productId &&
            group.Name.ToLower() == normalized);

        if (excludeId.HasValue)
        {
            query = query.Where(group => group.Id != excludeId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }
}
