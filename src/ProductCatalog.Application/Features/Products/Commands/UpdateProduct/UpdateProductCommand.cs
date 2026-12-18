using FluentValidation;
using Mediator;
using ProductCatalog.Application.Features.Products.Dtos;
using ProductCatalog.Application.Features.Products.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Application.Features.Products.Commands.UpdateProduct;

public sealed record UpdateProductCommand(
    Guid Id,
    string Name,
    string? Slug,
    string Sku,
    string? ShortDescription,
    string? Description,
    decimal BasePrice,
    Currency Currency,
    int StockQuantity,
    Guid CategoryId) : ICommand<Result<ProductDetailDto>>;

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Product ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Product name is required.")
            .MaximumLength(Product.NameMaxLength);

        RuleFor(x => x.Slug)
            .MaximumLength(Slug.MaxLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Slug));

        RuleFor(x => x.Sku)
            .NotEmpty().WithMessage("SKU is required.")
            .MinimumLength(Sku.MinLength)
            .MaximumLength(Sku.MaxLength)
            .Matches("^[A-Za-z0-9-]+$").WithMessage("SKU may only contain letters, digits, and hyphens.");

        RuleFor(x => x.ShortDescription)
            .MaximumLength(Product.ShortDescriptionMaxLength)
            .When(x => x.ShortDescription is not null);

        RuleFor(x => x.Description)
            .MaximumLength(Product.DescriptionMaxLength)
            .When(x => x.Description is not null);

        RuleFor(x => x.BasePrice)
            .GreaterThanOrEqualTo(0m).WithMessage("Base price cannot be negative.");

        RuleFor(x => x.Currency)
            .IsInEnum().WithMessage("A valid currency is required.");

        RuleFor(x => x.StockQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("Stock quantity cannot be negative.");

        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Category ID is required.");
    }
}

public sealed class UpdateProductCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateProductCommand, Result<ProductDetailDto>>
{
    public async ValueTask<Result<ProductDetailDto>> Handle(
        UpdateProductCommand command,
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

        var category = await unitOfWork.Categories.GetByIdAsync(command.CategoryId, cancellationToken);
        if (category is null)
        {
            return Error.NotFound(
                "Category.NotFound",
                $"Category with ID '{command.CategoryId}' was not found.");
        }

        var resolvedSku = Sku.Create(command.Sku);
        if (await unitOfWork.Products.ExistsBySkuAsync(
                resolvedSku.Value,
                excludeId: product.Id,
                cancellationToken: cancellationToken))
        {
            return Error.Conflict(
                "Product.DuplicateSku",
                $"A product with SKU '{resolvedSku.Value}' already exists.");
        }

        var resolvedSlug = string.IsNullOrWhiteSpace(command.Slug)
            ? Slug.Create(command.Name)
            : Slug.Create(command.Slug);

        if (await unitOfWork.Products.ExistsBySlugAsync(
                resolvedSlug.Value,
                excludeId: product.Id,
                cancellationToken: cancellationToken))
        {
            return Error.Conflict(
                "Product.DuplicateSlug",
                $"A product with slug '{resolvedSlug.Value}' already exists.");
        }

        var basePrice = Money.Create(command.BasePrice, command.Currency);
        product.Update(
            command.Name,
            resolvedSlug.Value,
            resolvedSku.Value,
            command.ShortDescription,
            command.Description,
            basePrice,
            command.StockQuantity,
            command.CategoryId);

        unitOfWork.Products.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return product.ToDetailDto(category);
    }
}
