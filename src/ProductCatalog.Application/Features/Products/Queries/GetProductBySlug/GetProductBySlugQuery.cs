using Mediator;
using ProductCatalog.Application.Features.Products.Dtos;
using ProductCatalog.Application.Features.Products.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Products.Queries.GetProductBySlug;

public sealed record GetProductBySlugQuery(string Slug) : IQuery<Result<ProductDetailDto>>;

public sealed class GetProductBySlugQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProductBySlugQuery, Result<ProductDetailDto>>
{
    public async ValueTask<Result<ProductDetailDto>> Handle(
        GetProductBySlugQuery query,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.Slug))
        {
            return Error.Validation("Product.InvalidSlug", "Slug cannot be empty.");
        }

        var normalizedSlug = query.Slug.Trim().ToLowerInvariant();
        var product = await unitOfWork.Products.GetBySlugWithDetailsAsync(normalizedSlug, cancellationToken);
        if (product is null)
        {
            return Error.NotFound(
                "Product.NotFound",
                $"Product with slug '{normalizedSlug}' was not found.");
        }

        return product.ToDetailDto();
    }
}
