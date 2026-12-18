using ProductCatalog.Application.Features.Categories.Dtos;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Application.Features.Categories.Mappings;

public static class CategoryMappings
{
    public static CategoryDto ToDto(this Category category)
    {
        ArgumentNullException.ThrowIfNull(category);

        return new CategoryDto(
            category.Id,
            category.Name,
            category.Slug.Value,
            category.Description,
            category.DisplayOrder,
            category.ParentCategoryId,
            category.IsActive,
            category.CreatedAtUtc,
            category.UpdatedAtUtc);
    }

    public static CategoryDetailDto ToDetailDto(this Category category)
    {
        ArgumentNullException.ThrowIfNull(category);

        var subCategories = category.SubCategories
            .Where(sub => !sub.IsRemoved)
            .OrderBy(sub => sub.DisplayOrder)
            .ThenBy(sub => sub.Name)
            .Select(sub => sub.ToDto())
            .ToList();

        return new CategoryDetailDto(
            category.Id,
            category.Name,
            category.Slug.Value,
            category.Description,
            category.DisplayOrder,
            category.ParentCategoryId,
            category.ParentCategory?.Name,
            category.IsActive,
            category.CreatedAtUtc,
            category.UpdatedAtUtc,
            subCategories);
    }
}
