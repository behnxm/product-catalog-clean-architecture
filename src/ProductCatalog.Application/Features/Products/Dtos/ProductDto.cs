using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Application.Features.Products.Dtos;

public sealed record ProductDto(
    Guid Id,
    string Name,
    string Slug,
    string Sku,
    string? ShortDescription,
    decimal BasePrice,
    Currency Currency,
    int StockQuantity,
    ProductStatus Status,
    Guid CategoryId,
    string CategoryName,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
