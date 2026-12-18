namespace ProductCatalog.Api.Contracts.Categories;

/// <summary>Request payload for updating an existing product category.</summary>
public sealed record UpdateCategoryRequest(
    string Name,
    string? Slug = null,
    string? Description = null,
    int DisplayOrder = 0,
    Guid? ParentCategoryId = null);
