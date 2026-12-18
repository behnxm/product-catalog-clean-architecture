namespace ProductCatalog.Domain.Common;

/// <summary>
/// Base class for all domain entities providing identity, soft-delete, activation, and UTC audit metadata.
/// </summary>
public abstract class BaseEntity
{
    // UUIDv7 embeds a timestamp prefix so clustered primary keys append sequentially in SQL Server.
    public Guid Id { get; protected set; } = Guid.CreateVersion7();

    public bool IsRemoved { get; protected set; }

    public bool IsActive { get; protected set; } = true;

    public DateTime CreatedAtUtc { get; protected set; }

    public DateTime? UpdatedAtUtc { get; protected set; }

    /// <summary>Marks the entity as active in the catalog.</summary>
    public void Activate() => IsActive = true;

    /// <summary>Marks the entity as inactive without soft-deleting it.</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Soft-deletes and deactivates the entity using the supplied UTC timestamp.</summary>
    public void MarkAsRemoved(DateTime utcNow)
    {
        IsRemoved = true;
        IsActive = false;
        UpdatedAtUtc = utcNow;
    }

    /// <summary>Restores a previously soft-deleted entity and reactivates it.</summary>
    public void Restore(DateTime utcNow)
    {
        IsRemoved = false;
        IsActive = true;
        UpdatedAtUtc = utcNow;
    }

    /// <summary>Initializes creation audit metadata on initial persistence.</summary>
    public void SetCreatedAudit(DateTime utcNow)
    {
        CreatedAtUtc = utcNow;
        UpdatedAtUtc = null;
    }

    /// <summary>Updates modification audit metadata when the entity changes.</summary>
    public void SetUpdatedAudit(DateTime utcNow)
    {
        UpdatedAtUtc = utcNow;
    }
}
