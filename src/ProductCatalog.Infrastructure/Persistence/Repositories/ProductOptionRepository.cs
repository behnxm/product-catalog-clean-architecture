using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Infrastructure.Persistence.Repositories;

public sealed class ProductOptionRepository(ProductCatalogDbContext dbContext)
    : Repository<ProductOption>(dbContext), IProductOptionRepository
{
    public async Task<IReadOnlyList<ProductOption>> GetByOptionGroupIdAsync(
        Guid productOptionGroupId,
        CancellationToken cancellationToken = default) =>
        await DbSet
            .AsNoTracking()
            .Where(option => option.ProductOptionGroupId == productOptionGroupId)
            .OrderBy(option => option.DisplayOrder)
            .ThenBy(option => option.Name)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsByNameInGroupAsync(
        Guid productOptionGroupId,
        string name,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLowerInvariant();
        var query = DbSet.Where(option =>
            option.ProductOptionGroupId == productOptionGroupId &&
            option.Name.ToLower() == normalized);

        if (excludeId.HasValue)
        {
            query = query.Where(option => option.Id != excludeId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public async Task ClearDefaultsInGroupAsync(
        Guid productOptionGroupId,
        Guid? excludeOptionId = null,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.Where(option =>
            option.ProductOptionGroupId == productOptionGroupId &&
            option.IsDefault);

        if (excludeOptionId.HasValue)
        {
            query = query.Where(option => option.Id != excludeOptionId.Value);
        }

        var existingDefaults = await query.ToListAsync(cancellationToken);
        foreach (var option in existingDefaults)
        {
            option.SetDefault(false);
        }
    }
}
