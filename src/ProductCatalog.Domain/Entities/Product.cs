using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Domain.Entities;

/// <summary>
/// Aggregate root representing a sellable product, its pricing, stock, status, and configurable option groups.
/// </summary>
public sealed class Product : BaseEntity
{
    public const int NameMaxLength = 200;
    public const int ShortDescriptionMaxLength = 400;
    public const int DescriptionMaxLength = 4000;

    private readonly List<ProductOptionGroup> _optionGroups = [];

    private Product()
    {
    }

    private Product(
        string name,
        Slug slug,
        Sku sku,
        string? shortDescription,
        string? description,
        Money basePrice,
        int stockQuantity,
        Guid categoryId,
        ProductStatus status)
    {
        Name = name;
        Slug = slug;
        Sku = sku;
        ShortDescription = shortDescription;
        Description = description;
        BasePrice = basePrice;
        StockQuantity = stockQuantity;
        CategoryId = categoryId;
        Status = status;
    }

    public string Name { get; private set; } = null!;

    public Slug Slug { get; private set; } = null!;

    public Sku Sku { get; private set; } = null!;

    public string? ShortDescription { get; private set; }

    public string? Description { get; private set; }

    public Money BasePrice { get; private set; } = null!;

    public int StockQuantity { get; private set; }

    public ProductStatus Status { get; private set; }

    public Guid CategoryId { get; private set; }

    public Category Category { get; private set; } = null!;

    public IReadOnlyCollection<ProductOptionGroup> OptionGroups => _optionGroups.AsReadOnly();

    /// <summary>
    /// Creates a validated product and reconciles initial <see cref="ProductStatus.Published"/> status when stock is zero.
    /// </summary>
    public static Product Create(
        string name,
        string? slug,
        string sku,
        string? shortDescription,
        string? description,
        Money basePrice,
        int stockQuantity,
        Guid categoryId,
        ProductStatus status = ProductStatus.Draft)
    {
        ArgumentNullException.ThrowIfNull(basePrice);

        var validatedName = ValidateName(name);
        var resolvedSlug = string.IsNullOrWhiteSpace(slug)
            ? Slug.Create(validatedName)
            : Slug.Create(slug);
        var resolvedSku = Sku.Create(sku);
        var validatedShortDescription = ValidateOptionalText(
            shortDescription,
            ShortDescriptionMaxLength,
            "Short description");
        var validatedDescription = ValidateOptionalText(
            description,
            DescriptionMaxLength,
            "Description");

        if (stockQuantity < 0)
        {
            throw new DomainException("Stock quantity cannot be negative.");
        }

        if (categoryId == Guid.Empty)
        {
            throw new DomainException("Category ID is required.");
        }

        if (!Enum.IsDefined(status))
        {
            throw new DomainException($"Invalid product status '{status}'.");
        }

        // A published product created with zero stock immediately transitions to OutOfStock to preserve catalog truth.
        var resolvedStatus = status == ProductStatus.Published && stockQuantity == 0
            ? ProductStatus.OutOfStock
            : status;

        return new Product(
            validatedName,
            resolvedSlug,
            resolvedSku,
            validatedShortDescription,
            validatedDescription,
            basePrice,
            stockQuantity,
            categoryId,
            resolvedStatus);
    }

    /// <summary>
    /// Updates core product attributes and synchronizes <see cref="Status"/> between Published and OutOfStock.
    /// </summary>
    public void Update(
        string name,
        string? slug,
        string sku,
        string? shortDescription,
        string? description,
        Money basePrice,
        int stockQuantity,
        Guid categoryId)
    {
        ArgumentNullException.ThrowIfNull(basePrice);

        if (stockQuantity < 0)
        {
            throw new DomainException("Stock quantity cannot be negative.");
        }

        if (categoryId == Guid.Empty)
        {
            throw new DomainException("Category ID is required.");
        }

        Name = ValidateName(name);
        Slug = string.IsNullOrWhiteSpace(slug)
            ? Slug.Create(Name)
            : Slug.Create(slug);
        Sku = Sku.Create(sku);
        ShortDescription = ValidateOptionalText(
            shortDescription,
            ShortDescriptionMaxLength,
            "Short description");
        Description = ValidateOptionalText(
            description,
            DescriptionMaxLength,
            "Description");
        BasePrice = basePrice;
        StockQuantity = stockQuantity;
        CategoryId = categoryId;

        if (Status == ProductStatus.Published && StockQuantity == 0)
        {
            Status = ProductStatus.OutOfStock;
        }
        else if (Status == ProductStatus.OutOfStock && StockQuantity > 0)
        {
            Status = ProductStatus.Published;
        }
    }

    /// <summary>
    /// Explicitly transitions the product lifecycle status.
    /// </summary>
    public void ChangeStatus(ProductStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new DomainException($"Invalid product status '{status}'.");
        }

        Status = status;
    }

    /// <summary>
    /// Applies a positive or negative stock delta and automatically toggles Published/OutOfStock when stock crosses zero.
    /// </summary>
    public void AdjustStock(int quantityDelta)
    {
        var resultingStock = StockQuantity + quantityDelta;
        if (resultingStock < 0)
        {
            throw new DomainException(
                $"Insufficient stock: current stock is {StockQuantity}, cannot adjust by {quantityDelta}.");
        }

        StockQuantity = resultingStock;

        if (Status == ProductStatus.Published && StockQuantity == 0)
        {
            Status = ProductStatus.OutOfStock;
        }
        else if (Status == ProductStatus.OutOfStock && StockQuantity > 0)
        {
            Status = ProductStatus.Published;
        }
    }

    /// <summary>
    /// Soft-deletes the product together with all nested option groups and options.
    /// </summary>
    public void MarkAsRemovedWithChildren(DateTime utcNow)
    {
        foreach (var group in _optionGroups)
        {
            group.MarkAsRemovedWithOptions(utcNow);
        }

        MarkAsRemoved(utcNow);
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Product name is required.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new DomainException($"Product name cannot exceed {NameMaxLength} characters.");
        }

        return trimmed;
    }

    private static string? ValidateOptionalText(string? value, int maxLength, string fieldName)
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
}
