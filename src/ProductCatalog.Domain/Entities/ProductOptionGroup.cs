using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Domain.Entities;

/// <summary>
/// Represents a configurable group of options belonging to a product (for example, Memory or Color).
/// </summary>
public sealed class ProductOptionGroup : BaseEntity
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 300;

    private readonly List<ProductOption> _options = [];

    private ProductOptionGroup()
    {
    }

    private ProductOptionGroup(
        Guid productId,
        string name,
        string? description,
        OptionSelectionType selectionType,
        bool isRequired,
        int displayOrder)
    {
        ProductId = productId;
        Name = name;
        Description = description;
        SelectionType = selectionType;
        IsRequired = isRequired;
        DisplayOrder = displayOrder;
    }

    public Guid ProductId { get; private set; }

    public Product Product { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public OptionSelectionType SelectionType { get; private set; }

    public bool IsRequired { get; private set; }

    public int DisplayOrder { get; private set; }

    public IReadOnlyCollection<ProductOption> Options => _options.AsReadOnly();

    /// <summary>
    /// Creates a validated option group attached to an existing product.
    /// </summary>
    public static ProductOptionGroup Create(
        Guid productId,
        string name,
        string? description,
        OptionSelectionType selectionType,
        bool isRequired,
        int displayOrder = 0)
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("Product ID is required.");
        }

        if (!Enum.IsDefined(selectionType))
        {
            throw new DomainException($"Invalid option selection type '{selectionType}'.");
        }

        return new ProductOptionGroup(
            productId,
            ValidateName(name),
            ValidateDescription(description),
            selectionType,
            isRequired,
            displayOrder);
    }

    /// <summary>
    /// Updates option group metadata, selection mode, and display ordering.
    /// </summary>
    public void Update(
        string name,
        string? description,
        OptionSelectionType selectionType,
        bool isRequired,
        int displayOrder)
    {
        if (!Enum.IsDefined(selectionType))
        {
            throw new DomainException($"Invalid option selection type '{selectionType}'.");
        }

        Name = ValidateName(name);
        Description = ValidateDescription(description);
        SelectionType = selectionType;
        IsRequired = isRequired;
        DisplayOrder = displayOrder;
    }

    /// <summary>
    /// Soft-deletes the option group and all child options inside it.
    /// </summary>
    public void MarkAsRemovedWithOptions(DateTime utcNow)
    {
        foreach (var option in _options)
        {
            option.MarkAsRemoved(utcNow);
        }

        MarkAsRemoved(utcNow);
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Option group name is required.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new DomainException($"Option group name cannot exceed {NameMaxLength} characters.");
        }

        return trimmed;
    }

    private static string? ValidateDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var trimmed = description.Trim();
        if (trimmed.Length > DescriptionMaxLength)
        {
            throw new DomainException($"Option group description cannot exceed {DescriptionMaxLength} characters.");
        }

        return trimmed;
    }
}
