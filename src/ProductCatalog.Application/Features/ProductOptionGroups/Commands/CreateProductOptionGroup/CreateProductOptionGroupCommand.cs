using FluentValidation;
using Mediator;
using ProductCatalog.Application.Features.ProductOptionGroups.Dtos;
using ProductCatalog.Application.Features.ProductOptionGroups.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.ProductOptionGroups.Commands.CreateProductOptionGroup;

public sealed record CreateProductOptionGroupCommand(
    Guid ProductId,
    string Name,
    string? Description,
    OptionSelectionType SelectionType,
    bool IsRequired,
    int DisplayOrder) : ICommand<Result<ProductOptionGroupDto>>;

public sealed class CreateProductOptionGroupCommandValidator : AbstractValidator<CreateProductOptionGroupCommand>
{
    public CreateProductOptionGroupCommandValidator()
    {
        RuleFor(x => x.ProductId)
            .NotEmpty().WithMessage("Product ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Option group name is required.")
            .MaximumLength(ProductOptionGroup.NameMaxLength);

        RuleFor(x => x.Description)
            .MaximumLength(ProductOptionGroup.DescriptionMaxLength)
            .When(x => x.Description is not null);

        RuleFor(x => x.SelectionType)
            .IsInEnum().WithMessage("A valid selection type is required.");
    }
}

public sealed class CreateProductOptionGroupCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<CreateProductOptionGroupCommand, Result<ProductOptionGroupDto>>
{
    public async ValueTask<Result<ProductOptionGroupDto>> Handle(
        CreateProductOptionGroupCommand command,
        CancellationToken cancellationToken)
    {
        var productExists = await unitOfWork.Products.ExistsAsync(command.ProductId, cancellationToken);
        if (!productExists)
        {
            return Error.NotFound(
                "Product.NotFound",
                $"Product with ID '{command.ProductId}' was not found.");
        }

        var normalizedName = command.Name.Trim();
        var duplicate = await unitOfWork.ProductOptionGroups.ExistsByNameInProductAsync(
            command.ProductId,
            normalizedName,
            cancellationToken: cancellationToken);

        if (duplicate)
        {
            return Error.Conflict(
                "ProductOptionGroup.DuplicateName",
                $"An option group named '{normalizedName}' already exists for this product.");
        }

        var group = ProductOptionGroup.Create(
            command.ProductId,
            normalizedName,
            command.Description,
            command.SelectionType,
            command.IsRequired,
            command.DisplayOrder);

        await unitOfWork.ProductOptionGroups.AddAsync(group, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return group.ToDto();
    }
}
