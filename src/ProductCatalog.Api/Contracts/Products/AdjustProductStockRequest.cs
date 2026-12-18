namespace ProductCatalog.Api.Contracts.Products;

/// <summary>Request payload for incrementing or decrementing product inventory.</summary>
public sealed record AdjustProductStockRequest(int QuantityDelta);
