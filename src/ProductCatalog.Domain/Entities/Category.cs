using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Domain.Entities;

/// <summary>
/// Represents a hierarchical catalog category that groups products and optional subcategories.
/// </summary>
public sealed class Category : BaseEntity
{
    public const int NameMaxLength = 120;
    public const int DescriptionMaxLength = 500;

    private readonly List<Category> _subCategories = [];
    private readonly List<Product> _products = [];

    private Category()
    {
    }

    private Category(
        string name,
        Slug slug,
        string? description,
        int displayOrder,
        Guid? parentCategoryId)
    {
        Name = name;
        Slug = slug;
        Description = description;
        DisplayOrder = displayOrder;
        ParentCategoryId = parentCategoryId;
    }

    public string Name { get; private set; } = null!;

    public Slug Slug { get; private set; } = null!;

    public string? Description { get; private set; }

    public int DisplayOrder { get; private set; }

    public Guid? ParentCategoryId { get; private set; }

    public Category? ParentCategory { get; private set; }

    public IReadOnlyCollection<Category> SubCategories => _subCategories.AsReadOnly();

    public IReadOnlyCollection<Product> Products => _products.AsReadOnly();

    /// <summary>
    /// Creates a validated category, auto-generating a URL slug from <paramref name="name"/> when omitted.
    /// </summary>
    public static Category Create(
        string name,
        string? slug,
        string? description,
        int displayOrder = 0,
        Guid? parentCategoryId = null)
    {
        var validatedName = ValidateName(name);
        var resolvedSlug = string.IsNullOrWhiteSpace(slug)
            ? Slug.Create(validatedName)
            : Slug.Create(slug);
        var validatedDescription = ValidateDescription(description);

        return new Category(
            validatedName,
            resolvedSlug,
            validatedDescription,
            displayOrder,
            parentCategoryId);
    }

    /// <summary>
    /// Updates category details and parent assignment while guarding against self-parenting cycles.
    /// </summary>
    public void Update(
        string name,
        string? slug,
        string? description,
        int displayOrder,
        Guid? parentCategoryId)
    {
        if (parentCategoryId.HasValue && parentCategoryId.Value == Id)
        {
            throw new DomainException("A category cannot be its own parent.");
        }

        Name = ValidateName(name);
        Slug = string.IsNullOrWhiteSpace(slug)
            ? Slug.Create(Name)
            : Slug.Create(slug);
        Description = ValidateDescription(description);
        DisplayOrder = displayOrder;
        ParentCategoryId = parentCategoryId;
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Category name is required.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new DomainException($"Category name cannot exceed {NameMaxLength} characters.");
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
            throw new DomainException($"Category description cannot exceed {DescriptionMaxLength} characters.");
        }

        return trimmed;
    }
}
