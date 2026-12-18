using FluentValidation;
using Mediator;
using ProductCatalog.Application.Features.ProductOptions.Dtos;
using ProductCatalog.Application.Features.ProductOptions.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Application.Features.ProductOptions.Commands.UpdateProductOption;

public sealed record UpdateProductOptionCommand(
    Guid Id,
    string Name,
    string? Value,
    string? SkuSuffix,
    decimal PriceAdjustment,
    Currency Currency,
    int StockQuantity,
    bool IsDefault,
    int DisplayOrder,
    bool IsActive) : ICommand<Result<ProductOptionDto>>;

public sealed class UpdateProductOptionCommandValidator : AbstractValidator<UpdateProductOptionCommand>
{
    public UpdateProductOptionCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Product option ID is required.");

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

public sealed class UpdateProductOptionCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateProductOptionCommand, Result<ProductOptionDto>>
{
    public async ValueTask<Result<ProductOptionDto>> Handle(
        UpdateProductOptionCommand command,
        CancellationToken cancellationToken)
    {
        var option = await unitOfWork.ProductOptions.GetByIdAsync(command.Id, cancellationToken);
        if (option is null)
        {
            return Error.NotFound(
                "ProductOption.NotFound",
                $"Product option with ID '{command.Id}' was not found.");
        }

        var optionGroup = await unitOfWork.ProductOptionGroups
            .GetByIdAsync(option.ProductOptionGroupId, cancellationToken);

        if (optionGroup is null)
        {
            return Error.NotFound(
                "ProductOptionGroup.NotFound",
                $"Product option group with ID '{option.ProductOptionGroupId}' was not found.");
        }

        var normalizedName = command.Name.Trim();
        var duplicate = await unitOfWork.ProductOptions.ExistsByNameInGroupAsync(
            option.ProductOptionGroupId,
            normalizedName,
            excludeId: option.Id,
            cancellationToken: cancellationToken);

        if (duplicate)
        {
            return Error.Conflict(
                "ProductOption.DuplicateName",
                $"An option named '{normalizedName}' already exists in this option group.");
        }

        // SingleSelect groups permit only one default option at a time; clear other defaults when promoting this one.
        if (command.IsDefault && optionGroup.SelectionType == OptionSelectionType.SingleSelect)
        {
            await unitOfWork.ProductOptions.ClearDefaultsInGroupAsync(
                option.ProductOptionGroupId,
                excludeOptionId: option.Id,
                cancellationToken: cancellationToken);
        }

        var priceAdjustment = Money.Create(command.PriceAdjustment, command.Currency);
        option.Update(
            normalizedName,
            command.Value,
            command.SkuSuffix,
            priceAdjustment,
            command.StockQuantity,
            command.IsDefault,
            command.DisplayOrder);

        if (command.IsActive)
        {
            option.Activate();
        }
        else
        {
            option.Deactivate();
        }

        unitOfWork.ProductOptions.Update(option);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return option.ToDto();
    }
}
