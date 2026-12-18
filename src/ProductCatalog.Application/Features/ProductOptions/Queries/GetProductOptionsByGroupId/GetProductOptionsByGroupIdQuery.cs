using Mediator;
using ProductCatalog.Application.Features.ProductOptions.Dtos;
using ProductCatalog.Application.Features.ProductOptions.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.ProductOptions.Queries.GetProductOptionsByGroupId;

public sealed record GetProductOptionsByGroupIdQuery(Guid ProductOptionGroupId)
    : IQuery<Result<IReadOnlyList<ProductOptionDto>>>;

public sealed class GetProductOptionsByGroupIdQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProductOptionsByGroupIdQuery, Result<IReadOnlyList<ProductOptionDto>>>
{
    public async ValueTask<Result<IReadOnlyList<ProductOptionDto>>> Handle(
        GetProductOptionsByGroupIdQuery query,
        CancellationToken cancellationToken)
    {
        var groupExists = await unitOfWork.ProductOptionGroups
            .ExistsAsync(query.ProductOptionGroupId, cancellationToken);

        if (!groupExists)
        {
            return Error.NotFound(
                "ProductOptionGroup.NotFound",
                $"Product option group with ID '{query.ProductOptionGroupId}' was not found.");
        }

        var options = await unitOfWork.ProductOptions
            .GetByOptionGroupIdAsync(query.ProductOptionGroupId, cancellationToken);

        IReadOnlyList<ProductOptionDto> dtos = options
            .Select(option => option.ToDto())
            .ToList();

        return Result.Success(dtos);
    }
}
