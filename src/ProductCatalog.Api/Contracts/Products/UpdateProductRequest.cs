using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Api.Contracts.Products;

/// <summary>Request payload for updating an existing catalog product.</summary>
public sealed record UpdateProductRequest(
    string Name,
    string? Slug,
    string Sku,
    string? ShortDescription,
    string? Description,
    decimal BasePrice,
    Currency Currency,
    int StockQuantity,
    Guid CategoryId);
