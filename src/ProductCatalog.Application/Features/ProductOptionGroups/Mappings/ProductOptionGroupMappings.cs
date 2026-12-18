using ProductCatalog.Application.Features.ProductOptionGroups.Dtos;
using ProductCatalog.Application.Features.ProductOptions.Mappings;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Application.Features.ProductOptionGroups.Mappings;

public static class ProductOptionGroupMappings
{
    public static ProductOptionGroupDto ToDto(this ProductOptionGroup group)
    {
        ArgumentNullException.ThrowIfNull(group);

        var options = group.Options
            .Where(option => !option.IsRemoved)
            .OrderBy(option => option.DisplayOrder)
            .ThenBy(option => option.Name)
            .Select(option => option.ToDto())
            .ToList();

        return new ProductOptionGroupDto(
            group.Id,
            group.ProductId,
            group.Name,
            group.Description,
            group.SelectionType,
            group.IsRequired,
            group.DisplayOrder,
            group.IsActive,
            group.CreatedAtUtc,
            group.UpdatedAtUtc,
            options);
    }
}
