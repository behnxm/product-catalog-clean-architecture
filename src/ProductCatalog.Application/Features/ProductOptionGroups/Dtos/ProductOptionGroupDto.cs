using ProductCatalog.Application.Features.ProductOptions.Dtos;
using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Application.Features.ProductOptionGroups.Dtos;

public sealed record ProductOptionGroupDto(
    Guid Id,
    Guid ProductId,
    string Name,
    string? Description,
    OptionSelectionType SelectionType,
    bool IsRequired,
    int DisplayOrder,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    IReadOnlyList<ProductOptionDto> Options);
