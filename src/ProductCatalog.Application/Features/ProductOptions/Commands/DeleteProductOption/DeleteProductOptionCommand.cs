using FluentValidation;
using Mediator;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.ProductOptions.Commands.DeleteProductOption;

public sealed record DeleteProductOptionCommand(Guid Id) : ICommand<Result>;

public sealed class DeleteProductOptionCommandValidator : AbstractValidator<DeleteProductOptionCommand>
{
    public DeleteProductOptionCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Product option ID is required.");
    }
}

public sealed class DeleteProductOptionCommandHandler(
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<DeleteProductOptionCommand, Result>
{
    public async ValueTask<Result> Handle(
        DeleteProductOptionCommand command,
        CancellationToken cancellationToken)
    {
        var option = await unitOfWork.ProductOptions.GetByIdAsync(command.Id, cancellationToken);
        if (option is null)
        {
            return Error.NotFound(
                "ProductOption.NotFound",
                $"Product option with ID '{command.Id}' was not found.");
        }

        option.MarkAsRemoved(timeProvider.GetUtcNow().UtcDateTime);
        unitOfWork.ProductOptions.Update(option);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
