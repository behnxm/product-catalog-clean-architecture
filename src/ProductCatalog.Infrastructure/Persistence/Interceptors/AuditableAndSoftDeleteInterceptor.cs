using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ProductCatalog.Domain.Common;

namespace ProductCatalog.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Automatically stamps UTC audit timestamps and converts physical deletes into soft deletes on save.
/// </summary>
public sealed class AuditableAndSoftDeleteInterceptor(TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ApplyAuditAndSoftDelete(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditAndSoftDelete(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ApplyAuditAndSoftDelete(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var entry in context.ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.SetCreatedAudit(utcNow);
                    break;

                case EntityState.Modified:
                    entry.Entity.SetUpdatedAudit(utcNow);
                    // Guard CreatedAtUtc against accidental overwrites when updating detached entities.
                    entry.Property(e => e.CreatedAtUtc).IsModified = false;
                    break;

                case EntityState.Deleted:
                    // Convert EF Core physical Remove() calls into an audited soft-delete update.
                    entry.State = EntityState.Modified;
                    entry.Entity.MarkAsRemoved(utcNow);
                    entry.Property(e => e.CreatedAtUtc).IsModified = false;
                    break;
            }
        }
    }
}
