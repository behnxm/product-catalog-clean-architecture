using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Api.Contracts.Products;

/// <summary>Request payload for creating a new catalog product.</summary>
public sealed record CreateProductRequest(
    string Name,
    string Sku,
    decimal BasePrice,
    Guid CategoryId,
    string? Slug = null,
    string? ShortDescription = null,
    string? Description = null,
    Currency Currency = Currency.USD,
    int StockQuantity = 0,
    ProductStatus Status = ProductStatus.Draft);
