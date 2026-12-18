using FluentValidation;
using Mediator;
using ProductCatalog.Application.Features.Products.Dtos;
using ProductCatalog.Application.Features.Products.Mappings;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Application.Features.Products.Commands.CreateProduct;

public sealed record CreateProductCommand(
    string Name,
    string? Slug,
    string Sku,
    string? ShortDescription,
    string? Description,
    decimal BasePrice,
    Currency Currency,
    int StockQuantity,
    Guid CategoryId,
    ProductStatus Status) : ICommand<Result<ProductDetailDto>>;

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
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

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("A valid product status is required.");
    }
}

public sealed class CreateProductCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<CreateProductCommand, Result<ProductDetailDto>>
{
    public async ValueTask<Result<ProductDetailDto>> Handle(
        CreateProductCommand command,
        CancellationToken cancellationToken)
    {
        var category = await unitOfWork.Categories.GetByIdAsync(command.CategoryId, cancellationToken);
        if (category is null)
        {
            return Error.NotFound(
                "Category.NotFound",
                $"Category with ID '{command.CategoryId}' was not found.");
        }

        var resolvedSku = Sku.Create(command.Sku);
        if (await unitOfWork.Products.ExistsBySkuAsync(resolvedSku.Value, cancellationToken: cancellationToken))
        {
            return Error.Conflict(
                "Product.DuplicateSku",
                $"A product with SKU '{resolvedSku.Value}' already exists.");
        }

        var resolvedSlug = string.IsNullOrWhiteSpace(command.Slug)
            ? Slug.Create(command.Name)
            : Slug.Create(command.Slug);

        if (await unitOfWork.Products.ExistsBySlugAsync(resolvedSlug.Value, cancellationToken: cancellationToken))
        {
            return Error.Conflict(
                "Product.DuplicateSlug",
                $"A product with slug '{resolvedSlug.Value}' already exists.");
        }

        var basePrice = Money.Create(command.BasePrice, command.Currency);
        var product = Product.Create(
            command.Name,
            resolvedSlug.Value,
            resolvedSku.Value,
            command.ShortDescription,
            command.Description,
            basePrice,
            command.StockQuantity,
            command.CategoryId,
            command.Status);

        await unitOfWork.Products.AddAsync(product, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return product.ToDetailDto(category);
    }
}
