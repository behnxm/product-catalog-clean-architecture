using FluentValidation;
using Mediator;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Commands.DeleteCategory;

public sealed record DeleteCategoryCommand(Guid Id) : ICommand<Result>;

public sealed class DeleteCategoryCommandValidator : AbstractValidator<DeleteCategoryCommand>
{
    public DeleteCategoryCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Category ID is required.");
    }
}

public sealed class DeleteCategoryCommandHandler(
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<DeleteCategoryCommand, Result>
{
    public async ValueTask<Result> Handle(
        DeleteCategoryCommand command,
        CancellationToken cancellationToken)
    {
        var category = await unitOfWork.Categories.GetByIdAsync(command.Id, cancellationToken);
        if (category is null)
        {
            return Error.NotFound(
                "Category.NotFound",
                $"Category with ID '{command.Id}' was not found.");
        }

        if (await unitOfWork.Categories.HasProductsAsync(command.Id, cancellationToken))
        {
            return Error.Conflict(
                "Category.HasProducts",
                "Cannot delete a category that still contains products.");
        }

        if (await unitOfWork.Categories.HasSubCategoriesAsync(command.Id, cancellationToken))
        {
            return Error.Conflict(
                "Category.HasSubCategories",
                "Cannot delete a category that still has subcategories.");
        }

        category.MarkAsRemoved(timeProvider.GetUtcNow().UtcDateTime);
        unitOfWork.Categories.Update(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
