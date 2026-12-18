using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Domain.Interfaces;

/// <summary>
/// Category-specific persistence operations, hierarchy checks, and paginated queries.
/// </summary>
public interface ICategoryRepository : IRepository<Category>
{
    /// <summary>Loads a category with its parent category and active subcategories.</summary>
    Task<Category?> GetByIdWithSubCategoriesAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Loads a category with its parent and subcategories by normalized slug.</summary>
    Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Checks whether a non-removed category already uses the given slug.</summary>
    Task<bool> ExistsBySlugAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>Returns true if the category still has non-removed products assigned to it.</summary>
    Task<bool> HasProductsAsync(Guid categoryId, CancellationToken cancellationToken = default);

    /// <summary>Returns true if the category still has non-removed child categories.</summary>
    Task<bool> HasSubCategoriesAsync(Guid categoryId, CancellationToken cancellationToken = default);

    /// <summary>Returns a filtered, sorted page of categories along with total matching count.</summary>
    Task<(IReadOnlyList<Category> Items, int TotalCount)> GetPagedAsync(
        string? search,
        Guid? parentCategoryId,
        bool? isActive,
        string? sortBy,
        bool sortDescending,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
