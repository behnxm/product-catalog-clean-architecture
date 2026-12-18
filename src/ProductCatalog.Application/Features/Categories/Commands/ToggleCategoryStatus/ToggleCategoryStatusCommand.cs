using FluentValidation;
using Mediator;
using ProductCatalog.Application.Features.Categories.Dtos;
using ProductCatalog.Application.Features.Categories.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Commands.ToggleCategoryStatus;

public sealed record ToggleCategoryStatusCommand(
    Guid Id,
    bool IsActive) : ICommand<Result<CategoryDto>>;

public sealed class ToggleCategoryStatusCommandValidator : AbstractValidator<ToggleCategoryStatusCommand>
{
    public ToggleCategoryStatusCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Category ID is required.");
    }
}

public sealed class ToggleCategoryStatusCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<ToggleCategoryStatusCommand, Result<CategoryDto>>
{
    public async ValueTask<Result<CategoryDto>> Handle(
        ToggleCategoryStatusCommand command,
        CancellationToken cancellationToken)
    {
        var category = await unitOfWork.Categories.GetByIdAsync(command.Id, cancellationToken);
        if (category is null)
        {
            return Error.NotFound(
                "Category.NotFound",
                $"Category with ID '{command.Id}' was not found.");
        }

        if (command.IsActive)
        {
            category.Activate();
        }
        else
        {
            category.Deactivate();
        }

        unitOfWork.Categories.Update(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return category.ToDto();
    }
}
