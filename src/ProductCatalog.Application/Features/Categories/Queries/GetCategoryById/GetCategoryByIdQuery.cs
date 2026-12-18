using Mediator;
using ProductCatalog.Application.Features.Categories.Dtos;
using ProductCatalog.Application.Features.Categories.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Queries.GetCategoryById;

public sealed record GetCategoryByIdQuery(Guid Id) : IQuery<Result<CategoryDetailDto>>;

public sealed class GetCategoryByIdQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetCategoryByIdQuery, Result<CategoryDetailDto>>
{
    public async ValueTask<Result<CategoryDetailDto>> Handle(
        GetCategoryByIdQuery query,
        CancellationToken cancellationToken)
    {
        var category = await unitOfWork.Categories
            .GetByIdWithSubCategoriesAsync(query.Id, cancellationToken);

        if (category is null)
        {
            return Error.NotFound(
                "Category.NotFound",
                $"Category with ID '{query.Id}' was not found.");
        }

        return category.ToDetailDto();
    }
}
