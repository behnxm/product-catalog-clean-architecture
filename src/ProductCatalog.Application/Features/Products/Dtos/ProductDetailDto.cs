using ProductCatalog.Application.Features.ProductOptionGroups.Dtos;
using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Application.Features.Products.Dtos;

public sealed record ProductDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string Sku,
    string? ShortDescription,
    string? Description,
    decimal BasePrice,
    Currency Currency,
    int StockQuantity,
    ProductStatus Status,
    Guid CategoryId,
    string CategoryName,
    string CategorySlug,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    IReadOnlyList<ProductOptionGroupDto> OptionGroups);
