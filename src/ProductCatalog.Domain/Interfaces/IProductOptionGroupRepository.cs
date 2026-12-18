using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Domain.Interfaces;

/// <summary>
/// Persistence contract for <see cref="ProductOptionGroup"/> entities.
/// </summary>
public interface IProductOptionGroupRepository : IRepository<ProductOptionGroup>
{
    /// <summary>Loads an option group together with its ordered options.</summary>
    Task<ProductOptionGroup?> GetByIdWithOptionsAsync(
        Guid id,
        bool asNoTracking = true,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves all option groups and nested options for a given product.</summary>
    Task<IReadOnlyList<ProductOptionGroup>> GetByProductIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether an option group name already exists within the specified product.</summary>
    Task<bool> ExistsByNameInProductAsync(
        Guid productId,
        string name,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);
}
