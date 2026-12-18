namespace ProductCatalog.Api.Contracts.Categories;

/// <summary>Request payload for creating a new product category.</summary>
public sealed record CreateCategoryRequest(
    string Name,
    string? Slug = null,
    string? Description = null,
    int DisplayOrder = 0,
    Guid? ParentCategoryId = null);
