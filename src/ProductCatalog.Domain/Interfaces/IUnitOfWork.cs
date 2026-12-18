namespace ProductCatalog.Domain.Interfaces;

/// <summary>
/// Coordinates repository access, persistence commits, and explicit database transactions.
/// </summary>
public interface IUnitOfWork
{
    ICategoryRepository Categories { get; }

    IProductRepository Products { get; }

    IProductOptionGroupRepository ProductOptionGroups { get; }

    IProductOptionRepository ProductOptions { get; }

    /// <summary>Commits all staged changes to the underlying database.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Starts an explicit database transaction if one is not already active.</summary>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves pending work and commits the active database transaction.</summary>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Rolls back the active database transaction and discards uncommitted work.</summary>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
