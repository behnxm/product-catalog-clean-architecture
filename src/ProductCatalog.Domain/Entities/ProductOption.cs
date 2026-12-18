using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Domain.Entities;

/// <summary>
/// Represents an individual selectable option inside a <see cref="ProductOptionGroup"/>.
/// </summary>
public sealed class ProductOption : BaseEntity
{
    public const int NameMaxLength = 100;
    public const int ValueMaxLength = 100;
    public const int SkuSuffixMaxLength = 32;

    private ProductOption()
    {
    }

    private ProductOption(
        Guid productOptionGroupId,
        string name,
        string? value,
        string? skuSuffix,
        Money priceAdjustment,
        int stockQuantity,
        bool isDefault,
        int displayOrder)
    {
        ProductOptionGroupId = productOptionGroupId;
        Name = name;
        Value = value;
        SkuSuffix = skuSuffix;
        PriceAdjustment = priceAdjustment;
        StockQuantity = stockQuantity;
        IsDefault = isDefault;
        DisplayOrder = displayOrder;
    }

    public Guid ProductOptionGroupId { get; private set; }

    public ProductOptionGroup OptionGroup { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string? Value { get; private set; }

    public string? SkuSuffix { get; private set; }

    public Money PriceAdjustment { get; private set; } = null!;

    public int StockQuantity { get; private set; }

    public bool IsDefault { get; private set; }

    public int DisplayOrder { get; private set; }

    /// <summary>
    /// Creates a validated selectable option with normalized SKU suffix and non-negative price adjustment.
    /// </summary>
    public static ProductOption Create(
        Guid productOptionGroupId,
        string name,
        string? value,
        string? skuSuffix,
        Money priceAdjustment,
        int stockQuantity,
        bool isDefault = false,
        int displayOrder = 0)
    {
        ArgumentNullException.ThrowIfNull(priceAdjustment);

        if (productOptionGroupId == Guid.Empty)
        {
            throw new DomainException("Product option group ID is required.");
        }

        if (stockQuantity < 0)
        {
            throw new DomainException("Option stock quantity cannot be negative.");
        }

        return new ProductOption(
            productOptionGroupId,
            ValidateName(name),
            ValidateOptionalValue(value, ValueMaxLength, "Option value"),
            NormalizeSkuSuffix(skuSuffix),
            priceAdjustment,
            stockQuantity,
            isDefault,
            displayOrder);
    }

    /// <summary>
    /// Updates option metadata, price adjustment, stock, default flag, and display order.
    /// </summary>
    public void Update(
        string name,
        string? value,
        string? skuSuffix,
        Money priceAdjustment,
        int stockQuantity,
        bool isDefault,
        int displayOrder)
    {
        ArgumentNullException.ThrowIfNull(priceAdjustment);

        if (stockQuantity < 0)
        {
            throw new DomainException("Option stock quantity cannot be negative.");
        }

        Name = ValidateName(name);
        Value = ValidateOptionalValue(value, ValueMaxLength, "Option value");
        SkuSuffix = NormalizeSkuSuffix(skuSuffix);
        PriceAdjustment = priceAdjustment;
        StockQuantity = stockQuantity;
        IsDefault = isDefault;
        DisplayOrder = displayOrder;
    }

    /// <summary>
    /// Sets whether this option is selected by default within its group.
    /// </summary>
    public void SetDefault(bool isDefault) => IsDefault = isDefault;

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Option name is required.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new DomainException($"Option name cannot exceed {NameMaxLength} characters.");
        }

        return trimmed;
    }

    private static string? ValidateOptionalValue(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{fieldName} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }

    private static string? NormalizeSkuSuffix(string? skuSuffix)
    {
        if (string.IsNullOrWhiteSpace(skuSuffix))
        {
            return null;
        }

        var normalized = skuSuffix.Trim().ToUpperInvariant();
        if (normalized.Length > SkuSuffixMaxLength)
        {
            throw new DomainException($"SKU suffix cannot exceed {SkuSuffixMaxLength} characters.");
        }

        return normalized;
    }
}
