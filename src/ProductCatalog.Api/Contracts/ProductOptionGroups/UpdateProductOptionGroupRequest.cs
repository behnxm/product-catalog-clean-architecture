using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Api.Contracts.ProductOptionGroups;

/// <summary>Request payload for updating an existing product option group.</summary>
public sealed record UpdateProductOptionGroupRequest(
    string Name,
    string? Description,
    OptionSelectionType SelectionType,
    bool IsRequired,
    int DisplayOrder,
    bool IsActive);
