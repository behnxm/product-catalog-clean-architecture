using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Api.Contracts.Products;

/// <summary>Request payload for transitioning a product lifecycle status.</summary>
public sealed record UpdateProductStatusRequest(ProductStatus Status);
