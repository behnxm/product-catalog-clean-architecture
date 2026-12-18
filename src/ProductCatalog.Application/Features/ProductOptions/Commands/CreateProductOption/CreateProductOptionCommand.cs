using FluentValidation;
using Mediator;
using ProductCatalog.Application.Features.ProductOptions.Dtos;
using ProductCatalog.Application.Features.ProductOptions.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Application.Features.ProductOptions.Commands.CreateProductOption;

public sealed record CreateProductOptionCommand(
    Guid ProductOptionGroupId,
    string Name,
    string? Value,
    string? SkuSuffix,
    decimal PriceAdjustment,
    Currency Currency,
    int StockQuantity,
    bool IsDefault,
    int DisplayOrder) : ICommand<Result<ProductOptionDto>>;

public sealed class CreateProductOptionCommandValidator : AbstractValidator<CreateProductOptionCommand>
{
    public CreateProductOptionCommandValidator()
    {
        RuleFor(x => x.ProductOptionGroupId)
            .NotEmpty().WithMessage("Product option group ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Option name is required.")
            .MaximumLength(ProductOption.NameMaxLength);

        RuleFor(x => x.Value)
            .MaximumLength(ProductOption.ValueMaxLength)
            .When(x => x.Value is not null);

        RuleFor(x => x.SkuSuffix)
            .MaximumLength(ProductOption.SkuSuffixMaxLength)
            .When(x => x.SkuSuffix is not null);

        RuleFor(x => x.PriceAdjustment)
            .GreaterThanOrEqualTo(0m).WithMessage("Price adjustment cannot be negative.");

        RuleFor(x => x.Currency)
            .IsInEnum().WithMessage("A valid currency is required.");

        RuleFor(x => x.StockQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("Stock quantity cannot be negative.");
    }
}

public sealed class CreateProductOptionCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<CreateProductOptionCommand, Result<ProductOptionDto>>
{
    public async ValueTask<Result<ProductOptionDto>> Handle(
        CreateProductOptionCommand command,
        CancellationToken cancellationToken)
    {
        var optionGroup = await unitOfWork.ProductOptionGroups
            .GetByIdAsync(command.ProductOptionGroupId, cancellationToken);

        if (optionGroup is null)
        {
            return Error.NotFound(
                "ProductOptionGroup.NotFound",
                $"Product option group with ID '{command.ProductOptionGroupId}' was not found.");
        }

        var normalizedName = command.Name.Trim();
        var exists = await unitOfWork.ProductOptions.ExistsByNameInGroupAsync(
            command.ProductOptionGroupId,
            normalizedName,
            cancellationToken: cancellationToken);

        if (exists)
        {
            return Error.Conflict(
                "ProductOption.DuplicateName",
                $"An option named '{normalizedName}' already exists in this option group.");
        }

        // SingleSelect groups permit only one default option at a time; clear prior defaults before adding.
        if (command.IsDefault && optionGroup.SelectionType == OptionSelectionType.SingleSelect)
        {
            await unitOfWork.ProductOptions.ClearDefaultsInGroupAsync(
                command.ProductOptionGroupId,
                cancellationToken: cancellationToken);
        }

        var priceAdjustment = Money.Create(command.PriceAdjustment, command.Currency);
        var option = ProductOption.Create(
            command.ProductOptionGroupId,
            normalizedName,
            command.Value,
            command.SkuSuffix,
            priceAdjustment,
            command.StockQuantity,
            command.IsDefault,
            command.DisplayOrder);

        await unitOfWork.ProductOptions.AddAsync(option, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return option.ToDto();
    }
}
