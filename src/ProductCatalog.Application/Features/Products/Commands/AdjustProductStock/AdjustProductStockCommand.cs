using FluentValidation;
using Mediator;
using ProductCatalog.Application.Features.Products.Dtos;
using ProductCatalog.Application.Features.Products.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Products.Commands.AdjustProductStock;

public sealed record AdjustProductStockCommand(
    Guid Id,
    int QuantityDelta) : ICommand<Result<ProductDto>>;

public sealed class AdjustProductStockCommandValidator : AbstractValidator<AdjustProductStockCommand>
{
    public AdjustProductStockCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Product ID is required.");

        RuleFor(x => x.QuantityDelta)
            .NotEqual(0).WithMessage("Quantity delta must be non-zero.");
    }
}

public sealed class AdjustProductStockCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<AdjustProductStockCommand, Result<ProductDto>>
{
    public async ValueTask<Result<ProductDto>> Handle(
        AdjustProductStockCommand command,
        CancellationToken cancellationToken)
    {
        var product = await unitOfWork.Products.GetByIdWithDetailsAsync(
            command.Id,
            asNoTracking: false,
            cancellationToken: cancellationToken);

        if (product is null)
        {
            return Error.NotFound(
                "Product.NotFound",
                $"Product with ID '{command.Id}' was not found.");
        }

        if (product.StockQuantity + command.QuantityDelta < 0)
        {
            return Error.Validation(
                "Product.InsufficientStock",
                $"Insufficient stock: current stock is {product.StockQuantity}, cannot adjust by {command.QuantityDelta}.");
        }

        product.AdjustStock(command.QuantityDelta);
        unitOfWork.Products.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return product.ToDto();
    }
}
