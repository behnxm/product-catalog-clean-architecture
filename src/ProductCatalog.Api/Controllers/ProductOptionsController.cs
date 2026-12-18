using Mediator;
using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Api.Contracts.ProductOptions;
using ProductCatalog.Api.Extensions;
using ProductCatalog.Application.Features.ProductOptions.Commands.CreateProductOption;
using ProductCatalog.Application.Features.ProductOptions.Commands.DeleteProductOption;
using ProductCatalog.Application.Features.ProductOptions.Commands.UpdateProductOption;
using ProductCatalog.Application.Features.ProductOptions.Dtos;
using ProductCatalog.Application.Features.ProductOptions.Queries.GetProductOptionById;
using ProductCatalog.Application.Features.ProductOptions.Queries.GetProductOptionsByGroupId;

namespace ProductCatalog.Api.Controllers;

/// <summary>
/// Manages individual selectable options within a product option group.
/// </summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public sealed class ProductOptionsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Retrieves all options belonging to an option group.
    /// </summary>
    [HttpGet("option-groups/{optionGroupId:guid}/options")]
    [ProducesResponseType(typeof(IReadOnlyList<ProductOptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByGroupId(Guid optionGroupId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductOptionsByGroupIdQuery(optionGroupId), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Retrieves a single product option by ID.
    /// </summary>
    [HttpGet("options/{id:guid}")]
    [ProducesResponseType(typeof(ProductOptionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductOptionByIdQuery(id), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Creates a new selectable option within an option group.
    /// </summary>
    [HttpPost("option-groups/{optionGroupId:guid}/options")]
    [ProducesResponseType(typeof(ProductOptionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        Guid optionGroupId,
        [FromBody] CreateProductOptionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateProductOptionCommand(
            optionGroupId,
            request.Name,
            request.Value,
            request.SkuSuffix,
            request.PriceAdjustment,
            request.Currency,
            request.StockQuantity,
            request.IsDefault,
            request.DisplayOrder);

        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto));
    }

    /// <summary>
    /// Updates an existing product option.
    /// </summary>
    [HttpPut("options/{id:guid}")]
    [ProducesResponseType(typeof(ProductOptionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateProductOptionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateProductOptionCommand(
            id,
            request.Name,
            request.Value,
            request.SkuSuffix,
            request.PriceAdjustment,
            request.Currency,
            request.StockQuantity,
            request.IsDefault,
            request.DisplayOrder,
            request.IsActive);

        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Soft-deletes a product option.
    /// </summary>
    [HttpDelete("options/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteProductOptionCommand(id), cancellationToken);
        return result.ToNoContentResult();
    }
}
