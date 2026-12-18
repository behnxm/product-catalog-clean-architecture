namespace ProductCatalog.Api.Contracts.Categories;

/// <summary>Query parameters for filtering, sorting, and paginating categories.</summary>
public sealed class GetCategoriesRequest
{
    public string? Search { get; init; }

    public Guid? ParentCategoryId { get; init; }

    public bool? IsActive { get; init; }

    public string? SortBy { get; init; }

    public bool SortDescending { get; init; }

    public int PageNumber { get; init; } = 1;

    public int PageSize { get; init; } = 20;
}
