namespace ProductCatalog.Api.Contracts.Categories;

/// <summary>Request payload for activating or deactivating a category.</summary>
public sealed record ToggleCategoryStatusRequest(bool IsActive);
