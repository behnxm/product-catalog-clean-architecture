using FluentValidation;
using Mediator;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.ProductOptionGroups.Commands.DeleteProductOptionGroup;

public sealed record DeleteProductOptionGroupCommand(Guid Id) : ICommand<Result>;

public sealed class DeleteProductOptionGroupCommandValidator : AbstractValidator<DeleteProductOptionGroupCommand>
{
    public DeleteProductOptionGroupCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Option group ID is required.");
    }
}

public sealed class DeleteProductOptionGroupCommandHandler(
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<DeleteProductOptionGroupCommand, Result>
{
    public async ValueTask<Result> Handle(
        DeleteProductOptionGroupCommand command,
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

        group.MarkAsRemovedWithOptions(timeProvider.GetUtcNow().UtcDateTime);
        unitOfWork.ProductOptionGroups.Update(group);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
