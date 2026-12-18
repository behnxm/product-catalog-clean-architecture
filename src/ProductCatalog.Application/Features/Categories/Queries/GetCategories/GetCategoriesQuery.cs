using Mediator;
using ProductCatalog.Application.Common.Models;
using ProductCatalog.Application.Features.Categories.Dtos;
using ProductCatalog.Application.Features.Categories.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Queries.GetCategories;

public sealed record GetCategoriesQuery(
    string? Search,
    Guid? ParentCategoryId,
    bool? IsActive,
    string? SortBy,
    bool SortDescending,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<Result<PagedResult<CategoryDto>>>;

public sealed class GetCategoriesQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetCategoriesQuery, Result<PagedResult<CategoryDto>>>
{
    public async ValueTask<Result<PagedResult<CategoryDto>>> Handle(
        GetCategoriesQuery query,
        CancellationToken cancellationToken)
    {
        var pageNumber = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var (items, totalCount) = await unitOfWork.Categories.GetPagedAsync(
            query.Search,
            query.ParentCategoryId,
            query.IsActive,
            query.SortBy,
            query.SortDescending,
            pageNumber,
            pageSize,
            cancellationToken);

        var dtos = items.Select(category => category.ToDto()).ToList();

        return new PagedResult<CategoryDto>(dtos, totalCount, pageNumber, pageSize);
    }
}
