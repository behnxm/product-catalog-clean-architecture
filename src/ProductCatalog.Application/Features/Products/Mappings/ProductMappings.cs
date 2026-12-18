using ProductCatalog.Application.Features.ProductOptionGroups.Mappings;
using ProductCatalog.Application.Features.Products.Dtos;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Application.Features.Products.Mappings;

public static class ProductMappings
{
    public static ProductDto ToDto(this Product product, Category? categoryOverride = null)
    {
        ArgumentNullException.ThrowIfNull(product);

        var category = categoryOverride ?? product.Category;

        return new ProductDto(
            product.Id,
            product.Name,
            product.Slug.Value,
            product.Sku.Value,
            product.ShortDescription,
            product.BasePrice.Amount,
            product.BasePrice.Currency,
            product.StockQuantity,
            product.Status,
            product.CategoryId,
            category?.Name ?? string.Empty,
            product.IsActive,
            product.CreatedAtUtc,
            product.UpdatedAtUtc);
    }

    public static ProductDetailDto ToDetailDto(this Product product, Category? categoryOverride = null)
    {
        ArgumentNullException.ThrowIfNull(product);

        var category = categoryOverride ?? product.Category;
        var optionGroups = product.OptionGroups
            .Where(group => !group.IsRemoved)
            .OrderBy(group => group.DisplayOrder)
            .ThenBy(group => group.Name)
            .Select(group => group.ToDto())
            .ToList();

        return new ProductDetailDto(
            product.Id,
            product.Name,
            product.Slug.Value,
            product.Sku.Value,
            product.ShortDescription,
            product.Description,
            product.BasePrice.Amount,
            product.BasePrice.Currency,
            product.StockQuantity,
            product.Status,
            product.CategoryId,
            category?.Name ?? string.Empty,
            category?.Slug.Value ?? string.Empty,
            product.IsActive,
            product.CreatedAtUtc,
            product.UpdatedAtUtc,
            optionGroups);
    }
}
