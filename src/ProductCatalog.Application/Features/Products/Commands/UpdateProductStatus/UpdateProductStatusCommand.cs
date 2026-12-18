using FluentValidation;
using Mediator;
using ProductCatalog.Application.Features.Products.Dtos;
using ProductCatalog.Application.Features.Products.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Products.Commands.UpdateProductStatus;

public sealed record UpdateProductStatusCommand(
    Guid Id,
    ProductStatus Status) : ICommand<Result<ProductDto>>;

public sealed class UpdateProductStatusCommandValidator : AbstractValidator<UpdateProductStatusCommand>
{
    public UpdateProductStatusCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Product ID is required.");

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("A valid product status is required.");
    }
}

public sealed class UpdateProductStatusCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateProductStatusCommand, Result<ProductDto>>
{
    public async ValueTask<Result<ProductDto>> Handle(
        UpdateProductStatusCommand command,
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

        product.ChangeStatus(command.Status);
        unitOfWork.Products.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return product.ToDto();
    }
}
