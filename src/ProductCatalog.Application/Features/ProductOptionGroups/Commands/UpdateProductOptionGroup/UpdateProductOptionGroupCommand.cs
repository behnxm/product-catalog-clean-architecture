using FluentValidation;
using Mediator;
using ProductCatalog.Application.Features.ProductOptionGroups.Dtos;
using ProductCatalog.Application.Features.ProductOptionGroups.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.ProductOptionGroups.Commands.UpdateProductOptionGroup;

public sealed record UpdateProductOptionGroupCommand(
    Guid Id,
    string Name,
    string? Description,
    OptionSelectionType SelectionType,
    bool IsRequired,
    int DisplayOrder,
    bool IsActive) : ICommand<Result<ProductOptionGroupDto>>;

public sealed class UpdateProductOptionGroupCommandValidator : AbstractValidator<UpdateProductOptionGroupCommand>
{
    public UpdateProductOptionGroupCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Option group ID is required.");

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

public sealed class UpdateProductOptionGroupCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateProductOptionGroupCommand, Result<ProductOptionGroupDto>>
{
    public async ValueTask<Result<ProductOptionGroupDto>> Handle(
        UpdateProductOptionGroupCommand command,
        CancellationToken cancellationToken)
    {
        var group = await unitOfWork.ProductOptionGroups.GetByIdWithOptionsAsync(
            command.Id,
            asNoTracking: false,
            cancellationToken: cancellationToken);

        if (group is null)
        {
            return Error.NotFound(
                "ProductOptionGroup.NotFound",
                $"Product option group with ID '{command.Id}' was not found.");
        }

        var normalizedName = command.Name.Trim();
        var duplicate = await unitOfWork.ProductOptionGroups.ExistsByNameInProductAsync(
            group.ProductId,
            normalizedName,
            excludeId: group.Id,
            cancellationToken: cancellationToken);

        if (duplicate)
        {
            return Error.Conflict(
                "ProductOptionGroup.DuplicateName",
                $"An option group named '{normalizedName}' already exists for this product.");
        }

        group.Update(
            normalizedName,
            command.Description,
            command.SelectionType,
            command.IsRequired,
            command.DisplayOrder);

        if (command.IsActive)
        {
            group.Activate();
        }
        else
        {
            group.Deactivate();
        }

        if (group.SelectionType == OptionSelectionType.SingleSelect)
        {
            var defaultOptions = group.Options
                .Where(option => option.IsDefault && !option.IsRemoved)
                .OrderBy(option => option.DisplayOrder)
                .ThenBy(option => option.Name)
                .Skip(1);

            foreach (var extraDefault in defaultOptions)
            {
                extraDefault.SetDefault(false);
            }
        }

        unitOfWork.ProductOptionGroups.Update(group);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return group.ToDto();
    }
}
