using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Api.Contracts.ProductOptions;

/// <summary>Request payload for updating an existing selectable product option.</summary>
public sealed record UpdateProductOptionRequest(
    string Name,
    string? Value,
    string? SkuSuffix,
    decimal PriceAdjustment,
    Currency Currency,
    int StockQuantity,
    bool IsDefault,
    int DisplayOrder,
    bool IsActive);
