using Mediator;
using ProductCatalog.Application.Features.Products.Dtos;
using ProductCatalog.Application.Features.Products.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Products.Queries.GetProductById;

public sealed record GetProductByIdQuery(Guid Id) : IQuery<Result<ProductDetailDto>>;

public sealed class GetProductByIdQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProductByIdQuery, Result<ProductDetailDto>>
{
    public async ValueTask<Result<ProductDetailDto>> Handle(
        GetProductByIdQuery query,
        CancellationToken cancellationToken)
    {
        var product = await unitOfWork.Products.GetByIdWithDetailsAsync(
            query.Id,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (product is null)
        {
            return Error.NotFound(
                "Product.NotFound",
                $"Product with ID '{query.Id}' was not found.");
        }

        return product.ToDetailDto();
    }
}
