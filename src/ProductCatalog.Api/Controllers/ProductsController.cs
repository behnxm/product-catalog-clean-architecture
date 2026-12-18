using Mediator;
using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Api.Contracts.Products;
using ProductCatalog.Api.Extensions;
using ProductCatalog.Application.Common.Models;
using ProductCatalog.Application.Features.Products.Commands.AdjustProductStock;
using ProductCatalog.Application.Features.Products.Commands.CreateProduct;
using ProductCatalog.Application.Features.Products.Commands.DeleteProduct;
using ProductCatalog.Application.Features.Products.Commands.UpdateProduct;
using ProductCatalog.Application.Features.Products.Commands.UpdateProductStatus;
using ProductCatalog.Application.Features.Products.Dtos;
using ProductCatalog.Application.Features.Products.Queries.GetProductById;
using ProductCatalog.Application.Features.Products.Queries.GetProductBySlug;
using ProductCatalog.Application.Features.Products.Queries.GetProducts;

namespace ProductCatalog.Api.Controllers;

/// <summary>
/// Manages catalog products, pricing, inventory adjustments, and lifecycle status.
/// </summary>
[ApiController]
[Route("api/v1/products")]
[Produces("application/json")]
public sealed class ProductsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Retrieves a paginated, filterable, and sortable list of products.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ProductDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetProductsRequest request,
        CancellationToken cancellationToken)
    {
        var query = new GetProductsQuery(
            request.Search,
            request.CategoryId,
            request.Status,
            request.MinPrice,
            request.MaxPrice,
            request.IsActive,
            request.SortBy,
            request.SortDescending,
            request.PageNumber,
            request.PageSize);

        var result = await sender.Send(query, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Retrieves a single product with its category and configurable option groups by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProductDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductByIdQuery(id), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Retrieves a single product with its category and configurable option groups by slug.
    /// </summary>
    [HttpGet("by-slug/{slug}")]
    [ProducesResponseType(typeof(ProductDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductBySlugQuery(slug), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Creates a new catalog product.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ProductDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateProductCommand(
            request.Name,
            request.Slug,
            request.Sku,
            request.ShortDescription,
            request.Description,
            request.BasePrice,
            request.Currency,
            request.StockQuantity,
            request.CategoryId,
            request.Status);

        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto));
    }

    /// <summary>
    /// Updates an existing catalog product.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ProductDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateProductCommand(
            id,
            request.Name,
            request.Slug,
            request.Sku,
            request.ShortDescription,
            request.Description,
            request.BasePrice,
            request.Currency,
            request.StockQuantity,
            request.CategoryId);

        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Updates the lifecycle status of a product.
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateProductStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateProductStatusCommand(id, request.Status), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Adjusts product stock quantity by a positive or negative delta.
    /// </summary>
    [HttpPatch("{id:guid}/stock")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AdjustStock(
        Guid id,
        [FromBody] AdjustProductStockRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new AdjustProductStockCommand(id, request.QuantityDelta), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Soft-deletes a product along with its option groups and options.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteProductCommand(id), cancellationToken);
        return result.ToNoContentResult();
    }
}
