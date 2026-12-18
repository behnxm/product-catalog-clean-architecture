using Mediator;
using ProductCatalog.Application.Features.ProductOptions.Dtos;
using ProductCatalog.Application.Features.ProductOptions.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.ProductOptions.Queries.GetProductOptionById;

public sealed record GetProductOptionByIdQuery(Guid Id) : IQuery<Result<ProductOptionDto>>;

public sealed class GetProductOptionByIdQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProductOptionByIdQuery, Result<ProductOptionDto>>
{
    public async ValueTask<Result<ProductOptionDto>> Handle(
        GetProductOptionByIdQuery query,
        CancellationToken cancellationToken)
    {
        var option = await unitOfWork.ProductOptions.GetByIdAsync(query.Id, cancellationToken);
        if (option is null)
        {
            return Error.NotFound(
                "ProductOption.NotFound",
                $"Product option with ID '{query.Id}' was not found.");
        }

        return option.ToDto();
    }
}
