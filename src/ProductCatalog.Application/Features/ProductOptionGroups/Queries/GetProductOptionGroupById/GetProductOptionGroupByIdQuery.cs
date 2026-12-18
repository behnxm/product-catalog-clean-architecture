using Mediator;
using ProductCatalog.Application.Features.ProductOptionGroups.Dtos;
using ProductCatalog.Application.Features.ProductOptionGroups.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.ProductOptionGroups.Queries.GetProductOptionGroupById;

public sealed record GetProductOptionGroupByIdQuery(Guid Id) : IQuery<Result<ProductOptionGroupDto>>;

public sealed class GetProductOptionGroupByIdQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProductOptionGroupByIdQuery, Result<ProductOptionGroupDto>>
{
    public async ValueTask<Result<ProductOptionGroupDto>> Handle(
        GetProductOptionGroupByIdQuery query,
        CancellationToken cancellationToken)
    {
        var group = await unitOfWork.ProductOptionGroups
            .GetByIdWithOptionsAsync(query.Id, asNoTracking: true, cancellationToken: cancellationToken);

        if (group is null)
        {
            return Error.NotFound(
                "ProductOptionGroup.NotFound",
                $"Product option group with ID '{query.Id}' was not found.");
        }

        return group.ToDto();
    }
}
