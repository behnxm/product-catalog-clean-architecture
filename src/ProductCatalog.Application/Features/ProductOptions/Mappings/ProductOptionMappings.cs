using ProductCatalog.Application.Features.ProductOptions.Dtos;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Application.Features.ProductOptions.Mappings;

public static class ProductOptionMappings
{
    public static ProductOptionDto ToDto(this ProductOption option)
    {
        ArgumentNullException.ThrowIfNull(option);

        return new ProductOptionDto(
            option.Id,
            option.ProductOptionGroupId,
            option.Name,
            option.Value,
            option.SkuSuffix,
            option.PriceAdjustment.Amount,
            option.PriceAdjustment.Currency,
            option.StockQuantity,
            option.IsDefault,
            option.DisplayOrder,
            option.IsActive,
            option.CreatedAtUtc,
            option.UpdatedAtUtc);
    }
}
