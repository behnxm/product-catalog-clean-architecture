using Mediator;
using ProductCatalog.Application.Features.ProductOptionGroups.Dtos;
using ProductCatalog.Application.Features.ProductOptionGroups.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.ProductOptionGroups.Queries.GetProductOptionGroupsByProductId;

public sealed record GetProductOptionGroupsByProductIdQuery(Guid ProductId)
    : IQuery<Result<IReadOnlyList<ProductOptionGroupDto>>>;

public sealed class GetProductOptionGroupsByProductIdQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProductOptionGroupsByProductIdQuery, Result<IReadOnlyList<ProductOptionGroupDto>>>
{
    public async ValueTask<Result<IReadOnlyList<ProductOptionGroupDto>>> Handle(
        GetProductOptionGroupsByProductIdQuery query,
        CancellationToken cancellationToken)
    {
        var productExists = await unitOfWork.Products.ExistsAsync(query.ProductId, cancellationToken);
        if (!productExists)
        {
            return Error.NotFound(
                "Product.NotFound",
                $"Product with ID '{query.ProductId}' was not found.");
        }

        var groups = await unitOfWork.ProductOptionGroups
            .GetByProductIdAsync(query.ProductId, cancellationToken);

        IReadOnlyList<ProductOptionGroupDto> dtos = groups
            .Select(group => group.ToDto())
            .ToList();

        return Result.Success(dtos);
    }
}
