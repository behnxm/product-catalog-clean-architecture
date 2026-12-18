using Mediator;
using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Api.Contracts.Categories;
using ProductCatalog.Api.Extensions;
using ProductCatalog.Application.Common.Models;
using ProductCatalog.Application.Features.Categories.Commands.CreateCategory;
using ProductCatalog.Application.Features.Categories.Commands.DeleteCategory;
using ProductCatalog.Application.Features.Categories.Commands.ToggleCategoryStatus;
using ProductCatalog.Application.Features.Categories.Commands.UpdateCategory;
using ProductCatalog.Application.Features.Categories.Dtos;
using ProductCatalog.Application.Features.Categories.Queries.GetCategories;
using ProductCatalog.Application.Features.Categories.Queries.GetCategoryById;
using ProductCatalog.Application.Features.Categories.Queries.GetCategoryBySlug;

namespace ProductCatalog.Api.Controllers;

/// <summary>
/// Manages product catalog categories and hierarchical category trees.
/// </summary>
[ApiController]
[Route("api/v1/categories")]
[Produces("application/json")]
public sealed class CategoriesController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Retrieves a paginated, filterable, and sortable list of categories.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetCategoriesRequest request,
        CancellationToken cancellationToken)
    {
        var query = new GetCategoriesQuery(
            request.Search,
            request.ParentCategoryId,
            request.IsActive,
            request.SortBy,
            request.SortDescending,
            request.PageNumber,
            request.PageSize);

        var result = await sender.Send(query, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Retrieves detailed category information, including active subcategories, by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CategoryDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCategoryByIdQuery(id), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Retrieves detailed category information, including active subcategories, by slug.
    /// </summary>
    [HttpGet("by-slug/{slug}")]
    [ProducesResponseType(typeof(CategoryDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCategoryBySlugQuery(slug), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Creates a new product category.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateCategoryCommand(
            request.Name,
            request.Slug,
            request.Description,
            request.DisplayOrder,
            request.ParentCategoryId);

        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto));
    }

    /// <summary>
    /// Updates an existing product category.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateCategoryCommand(
            id,
            request.Name,
            request.Slug,
            request.Description,
            request.DisplayOrder,
            request.ParentCategoryId);

        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Activates or deactivates a category.
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleStatus(
        Guid id,
        [FromBody] ToggleCategoryStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ToggleCategoryStatusCommand(id, request.IsActive), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Soft-deletes a category when it has no active products or subcategories.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteCategoryCommand(id), cancellationToken);
        return result.ToNoContentResult();
    }
}
