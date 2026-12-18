using ProductCatalog.Domain.Common;

namespace ProductCatalog.Domain.Interfaces;

/// <summary>
/// Generic persistence contract for domain entities inheriting <see cref="BaseEntity"/>.
/// </summary>
public interface IRepository<TEntity> where TEntity : BaseEntity
{
    /// <summary>Retrieves an entity by its unique identifier, or null if not found.</summary>
    Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Retrieves all non-removed entities without change tracking.</summary>
    Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns true if a non-removed entity with the specified identifier exists.</summary>
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Stages a new entity for insertion.</summary>
    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>Marks a detached or tracked entity as modified.</summary>
    void Update(TEntity entity);

    /// <summary>Marks an entity for removal (intercepted as soft-delete on save).</summary>
    void Remove(TEntity entity);
}
