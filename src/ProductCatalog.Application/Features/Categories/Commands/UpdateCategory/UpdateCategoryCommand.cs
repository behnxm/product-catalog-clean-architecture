using FluentValidation;
using Mediator;
using ProductCatalog.Application.Features.Categories.Dtos;
using ProductCatalog.Application.Features.Categories.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Application.Features.Categories.Commands.UpdateCategory;

public sealed record UpdateCategoryCommand(
    Guid Id,
    string Name,
    string? Slug,
    string? Description,
    int DisplayOrder,
    Guid? ParentCategoryId) : ICommand<Result<CategoryDto>>;

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Category ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Category name is required.")
            .MaximumLength(Category.NameMaxLength);

        RuleFor(x => x.Slug)
            .MaximumLength(Slug.MaxLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Slug));

        RuleFor(x => x.Description)
            .MaximumLength(Category.DescriptionMaxLength)
            .When(x => x.Description is not null);
    }
}

public sealed class UpdateCategoryCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateCategoryCommand, Result<CategoryDto>>
{
    public async ValueTask<Result<CategoryDto>> Handle(
        UpdateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        if (command.ParentCategoryId.HasValue && command.ParentCategoryId.Value == command.Id)
        {
            return Error.Validation(
                "Category.SelfParent",
                "A category cannot be its own parent.");
        }

        var category = await unitOfWork.Categories.GetByIdAsync(command.Id, cancellationToken);
        if (category is null)
        {
            return Error.NotFound(
                "Category.NotFound",
                $"Category with ID '{command.Id}' was not found.");
        }

        if (command.ParentCategoryId.HasValue)
        {
            var parentExists = await unitOfWork.Categories
                .ExistsAsync(command.ParentCategoryId.Value, cancellationToken);

            if (!parentExists)
            {
                return Error.NotFound(
                    "Category.ParentNotFound",
                    $"Parent category with ID '{command.ParentCategoryId.Value}' was not found.");
            }
        }

        var resolvedSlug = string.IsNullOrWhiteSpace(command.Slug)
            ? Slug.Create(command.Name)
            : Slug.Create(command.Slug);

        if (await unitOfWork.Categories.ExistsBySlugAsync(
                resolvedSlug.Value,
                excludeId: category.Id,
                cancellationToken: cancellationToken))
        {
            return Error.Conflict(
                "Category.DuplicateSlug",
                $"A category with slug '{resolvedSlug.Value}' already exists.");
        }

        category.Update(
            command.Name,
            resolvedSlug.Value,
            command.Description,
            command.DisplayOrder,
            command.ParentCategoryId);

        unitOfWork.Categories.Update(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return category.ToDto();
    }
}
