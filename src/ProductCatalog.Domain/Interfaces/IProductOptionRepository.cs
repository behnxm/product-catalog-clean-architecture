using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Domain.Interfaces;

/// <summary>
/// Persistence contract for <see cref="ProductOption"/> entities.
/// </summary>
public interface IProductOptionRepository : IRepository<ProductOption>
{
    /// <summary>Retrieves all ordered options belonging to a specific option group.</summary>
    Task<IReadOnlyList<ProductOption>> GetByOptionGroupIdAsync(
        Guid productOptionGroupId,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether an option name already exists within the specified option group.</summary>
    Task<bool> ExistsByNameInGroupAsync(
        Guid productOptionGroupId,
        string name,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Clears existing default flags in a group before assigning a new SingleSelect default.</summary>
    Task ClearDefaultsInGroupAsync(
        Guid productOptionGroupId,
        Guid? excludeOptionId = null,
        CancellationToken cancellationToken = default);
}
