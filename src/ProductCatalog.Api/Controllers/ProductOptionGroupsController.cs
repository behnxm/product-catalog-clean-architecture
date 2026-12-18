using Mediator;
using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Api.Contracts.ProductOptionGroups;
using ProductCatalog.Api.Extensions;
using ProductCatalog.Application.Features.ProductOptionGroups.Commands.CreateProductOptionGroup;
using ProductCatalog.Application.Features.ProductOptionGroups.Commands.DeleteProductOptionGroup;
using ProductCatalog.Application.Features.ProductOptionGroups.Commands.UpdateProductOptionGroup;
using ProductCatalog.Application.Features.ProductOptionGroups.Dtos;
using ProductCatalog.Application.Features.ProductOptionGroups.Queries.GetProductOptionGroupById;
using ProductCatalog.Application.Features.ProductOptionGroups.Queries.GetProductOptionGroupsByProductId;

namespace ProductCatalog.Api.Controllers;

/// <summary>
/// Manages configurable option groups associated with catalog products.
/// </summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public sealed class ProductOptionGroupsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Retrieves all option groups and their options for a specific product.
    /// </summary>
    [HttpGet("products/{productId:guid}/option-groups")]
    [ProducesResponseType(typeof(IReadOnlyList<ProductOptionGroupDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByProductId(Guid productId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductOptionGroupsByProductIdQuery(productId), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Retrieves a single product option group with its options by ID.
    /// </summary>
    [HttpGet("option-groups/{id:guid}")]
    [ProducesResponseType(typeof(ProductOptionGroupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductOptionGroupByIdQuery(id), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Creates a new option group for a product.
    /// </summary>
    [HttpPost("products/{productId:guid}/option-groups")]
    [ProducesResponseType(typeof(ProductOptionGroupDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        Guid productId,
        [FromBody] CreateProductOptionGroupRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateProductOptionGroupCommand(
            productId,
            request.Name,
            request.Description,
            request.SelectionType,
            request.IsRequired,
            request.DisplayOrder);

        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto));
    }

    /// <summary>
    /// Updates an existing product option group.
    /// </summary>
    [HttpPut("option-groups/{id:guid}")]
    [ProducesResponseType(typeof(ProductOptionGroupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateProductOptionGroupRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateProductOptionGroupCommand(
            id,
            request.Name,
            request.Description,
            request.SelectionType,
            request.IsRequired,
            request.DisplayOrder,
            request.IsActive);

        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Soft-deletes a product option group along with all its options.
    /// </summary>
    [HttpDelete("option-groups/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteProductOptionGroupCommand(id), cancellationToken);
        return result.ToNoContentResult();
    }
}
