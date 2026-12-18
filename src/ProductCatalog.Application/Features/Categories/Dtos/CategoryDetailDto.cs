namespace ProductCatalog.Application.Features.Categories.Dtos;

public sealed record CategoryDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    int DisplayOrder,
    Guid? ParentCategoryId,
    string? ParentCategoryName,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    IReadOnlyList<CategoryDto> SubCategories);
