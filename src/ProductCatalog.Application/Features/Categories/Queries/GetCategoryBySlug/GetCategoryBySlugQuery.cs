using Mediator;
using ProductCatalog.Application.Features.Categories.Dtos;
using ProductCatalog.Application.Features.Categories.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Queries.GetCategoryBySlug;

public sealed record GetCategoryBySlugQuery(string Slug) : IQuery<Result<CategoryDetailDto>>;

public sealed class GetCategoryBySlugQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetCategoryBySlugQuery, Result<CategoryDetailDto>>
{
    public async ValueTask<Result<CategoryDetailDto>> Handle(
        GetCategoryBySlugQuery query,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.Slug))
        {
            return Error.Validation("Category.InvalidSlug", "Slug cannot be empty.");
        }

        var normalizedSlug = query.Slug.Trim().ToLowerInvariant();
        var category = await unitOfWork.Categories.GetBySlugAsync(normalizedSlug, cancellationToken);

        if (category is null)
        {
            return Error.NotFound(
                "Category.NotFound",
                $"Category with slug '{normalizedSlug}' was not found.");
        }

        return category.ToDetailDto();
    }
}
