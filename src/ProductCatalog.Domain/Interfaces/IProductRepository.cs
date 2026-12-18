using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Domain.Interfaces;

/// <summary>
/// Product-specific persistence operations, detail graph loading, and paginated catalog queries.
/// </summary>
public interface IProductRepository : IRepository<Product>
{
    /// <summary>Loads a product together with its category, option groups, and options.</summary>
    Task<Product?> GetByIdWithDetailsAsync(
        Guid id,
        bool asNoTracking = true,
        CancellationToken cancellationToken = default);

    /// <summary>Loads a product and its full option graph by normalized slug.</summary>
    Task<Product?> GetBySlugWithDetailsAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Checks whether a non-removed product already uses the given SKU.</summary>
    Task<bool> ExistsBySkuAsync(string sku, Guid? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>Checks whether a non-removed product already uses the given slug.</summary>
    Task<bool> ExistsBySlugAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>Returns a filtered, sorted page of products along with total matching count.</summary>
    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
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
        CancellationToken cancellationToken = default);
}
