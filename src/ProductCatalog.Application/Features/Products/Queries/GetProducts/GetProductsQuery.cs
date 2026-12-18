using Mediator;
using ProductCatalog.Application.Common.Models;
using ProductCatalog.Application.Features.Products.Dtos;
using ProductCatalog.Application.Features.Products.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Products.Queries.GetProducts;

public sealed record GetProductsQuery(
    string? Search,
    Guid? CategoryId,
    ProductStatus? Status,
    decimal? MinPrice,
    decimal? MaxPrice,
    bool? IsActive,
    string? SortBy,
    bool SortDescending,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<Result<PagedResult<ProductDto>>>;

public sealed class GetProductsQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProductsQuery, Result<PagedResult<ProductDto>>>
{
    public async ValueTask<Result<PagedResult<ProductDto>>> Handle(
        GetProductsQuery query,
        CancellationToken cancellationToken)
    {
        var pageNumber = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        if (query.MinPrice.HasValue && query.MaxPrice.HasValue && query.MinPrice > query.MaxPrice)
        {
            return Error.Validation(
                "Product.InvalidPriceRange",
                "Minimum price cannot exceed maximum price.");
        }

        var (items, totalCount) = await unitOfWork.Products.GetPagedAsync(
            query.Search,
            query.CategoryId,
            query.Status,
            query.MinPrice,
            query.MaxPrice,
            query.IsActive,
            query.SortBy,
            query.SortDescending,
            pageNumber,
            pageSize,
            cancellationToken);

        var dtos = items.Select(product => product.ToDto()).ToList();

        return new PagedResult<ProductDto>(dtos, totalCount, pageNumber, pageSize);
    }
}
