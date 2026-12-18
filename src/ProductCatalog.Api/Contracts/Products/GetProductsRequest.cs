using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Api.Contracts.Products;

/// <summary>Query parameters for filtering, sorting, and paginating catalog products.</summary>
public sealed class GetProductsRequest
{
    public string? Search { get; init; }

    public Guid? CategoryId { get; init; }

    public ProductStatus? Status { get; init; }

    public decimal? MinPrice { get; init; }

    public decimal? MaxPrice { get; init; }

    public bool? IsActive { get; init; }

    public string? SortBy { get; init; }

    public bool SortDescending { get; init; }

    public int PageNumber { get; init; } = 1;

    public int PageSize { get; init; } = 20;
}
