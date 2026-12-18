using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Application.Features.ProductOptions.Dtos;

public sealed record ProductOptionDto(
    Guid Id,
    Guid ProductOptionGroupId,
    string Name,
    string? Value,
    string? SkuSuffix,
    decimal PriceAdjustment,
    Currency Currency,
    int StockQuantity,
    bool IsDefault,
    int DisplayOrder,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
