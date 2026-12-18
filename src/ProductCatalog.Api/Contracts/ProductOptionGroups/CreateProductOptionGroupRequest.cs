using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Api.Contracts.ProductOptionGroups;

/// <summary>Request payload for adding an option group to a product.</summary>
public sealed record CreateProductOptionGroupRequest(
    string Name,
    string? Description = null,
    OptionSelectionType SelectionType = OptionSelectionType.SingleSelect,
    bool IsRequired = false,
    int DisplayOrder = 0);
