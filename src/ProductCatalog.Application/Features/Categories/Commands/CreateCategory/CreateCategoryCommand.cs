using FluentValidation;
using Mediator;
using ProductCatalog.Application.Features.Categories.Dtos;
using ProductCatalog.Application.Features.Categories.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Application.Features.Categories.Commands.CreateCategory;

public sealed record CreateCategoryCommand(
    string Name,
    string? Slug,
    string? Description,
    int DisplayOrder,
    Guid? ParentCategoryId) : ICommand<Result<CategoryDto>>;

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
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

public sealed class CreateCategoryCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<CreateCategoryCommand, Result<CategoryDto>>
{
    public async ValueTask<Result<CategoryDto>> Handle(
        CreateCategoryCommand command,
        CancellationToken cancellationToken)
    {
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

        if (await unitOfWork.Categories.ExistsBySlugAsync(resolvedSlug.Value, cancellationToken: cancellationToken))
        {
            return Error.Conflict(
                "Category.DuplicateSlug",
                $"A category with slug '{resolvedSlug.Value}' already exists.");
        }

        var category = Category.Create(
            command.Name,
            resolvedSlug.Value,
            command.Description,
            command.DisplayOrder,
            command.ParentCategoryId);

        await unitOfWork.Categories.AddAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return category.ToDto();
    }
}
