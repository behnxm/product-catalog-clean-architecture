using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Api.Contracts.ProductOptions;

/// <summary>Request payload for adding a selectable option to an option group.</summary>
public sealed record CreateProductOptionRequest(
    string Name,
    string? Value = null,
    string? SkuSuffix = null,
    decimal PriceAdjustment = 0m,
    Currency Currency = Currency.USD,
    int StockQuantity = 0,
    bool IsDefault = false,
    int DisplayOrder = 0);
