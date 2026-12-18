using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Infrastructure.Persistence.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        ProductCatalogDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        if (await dbContext.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        var electronics = Category.Create(
            name: "Electronics",
            slug: "electronics",
            description: "Consumer and professional computing hardware and peripherals.",
            displayOrder: 1);

        var laptops = Category.Create(
            name: "Laptops",
            slug: "laptops",
            description: "High-performance workstations and ultraportable laptops.",
            displayOrder: 2,
            parentCategoryId: electronics.Id);

        var accessories = Category.Create(
            name: "Accessories",
            slug: "accessories",
            description: "Keyboards, docks, cables, and desktop accessories.",
            displayOrder: 3,
            parentCategoryId: electronics.Id);

        var proBook = Product.Create(
            name: "ProBook 16 Workstation",
            slug: "probook-16-workstation",
            sku: "PROBOOK-16-WS",
            shortDescription: "16-inch aluminum mobile workstation built for engineering workloads.",
            description: "Featuring a 16-inch color-calibrated display, multi-core workstation processor, dual Thunderbolt 5 ports, and configurable ECC memory and NVMe storage.",
            basePrice: Money.Create(1899.00m, Currency.USD),
            stockQuantity: 25,
            categoryId: laptops.Id,
            status: ProductStatus.Published);

        var memoryGroup = ProductOptionGroup.Create(
            productId: proBook.Id,
            name: "Memory",
            description: "Select installed unified DDR5 memory capacity.",
            selectionType: OptionSelectionType.SingleSelect,
            isRequired: true,
            displayOrder: 1);

        var storageGroup = ProductOptionGroup.Create(
            productId: proBook.Id,
            name: "Storage",
            description: "Select primary PCIe Gen 5 NVMe solid-state drive capacity.",
            selectionType: OptionSelectionType.SingleSelect,
            isRequired: true,
            displayOrder: 2);

        var proBookOptions = new[]
        {
            ProductOption.Create(memoryGroup.Id, "16 GB DDR5", "16GB", "16G", Money.Zero(Currency.USD), 25, isDefault: true, displayOrder: 1),
            ProductOption.Create(memoryGroup.Id, "32 GB DDR5", "32GB", "32G", Money.Create(200.00m, Currency.USD), 18, isDefault: false, displayOrder: 2),
            ProductOption.Create(memoryGroup.Id, "64 GB DDR5", "64GB", "64G", Money.Create(500.00m, Currency.USD), 10, isDefault: false, displayOrder: 3),
            ProductOption.Create(storageGroup.Id, "512 GB NVMe SSD", "512GB", "512SSD", Money.Zero(Currency.USD), 25, isDefault: true, displayOrder: 1),
            ProductOption.Create(storageGroup.Id, "1 TB NVMe SSD", "1TB", "1TBSSD", Money.Create(150.00m, Currency.USD), 20, isDefault: false, displayOrder: 2),
            ProductOption.Create(storageGroup.Id, "2 TB NVMe SSD", "2TB", "2TBSSD", Money.Create(350.00m, Currency.USD), 12, isDefault: false, displayOrder: 3)
        };

        var keyboard = Product.Create(
            name: "Mechanical Wireless Keyboard",
            slug: "mechanical-wireless-keyboard",
            sku: "MECH-KB-WL01",
            shortDescription: "Hot-swappable 75% anodized aluminum wireless mechanical keyboard.",
            description: "Tri-mode wireless mechanical keyboard with gasket mount, PBT double-shot keycaps, QMK/VIA programmability, and 4000 mAh battery.",
            basePrice: Money.Create(149.00m, Currency.USD),
            stockQuantity: 60,
            categoryId: accessories.Id,
            status: ProductStatus.Published);

        var switchGroup = ProductOptionGroup.Create(
            productId: keyboard.Id,
            name: "Switch Type",
            description: "Choose factory-lubed mechanical switch feel.",
            selectionType: OptionSelectionType.SingleSelect,
            isRequired: true,
            displayOrder: 1);

        var addOnsGroup = ProductOptionGroup.Create(
            productId: keyboard.Id,
            name: "Add-ons",
            description: "Optional desk accessories bundled with your keyboard.",
            selectionType: OptionSelectionType.MultiSelect,
            isRequired: false,
            displayOrder: 2);

        var keyboardOptions = new[]
        {
            ProductOption.Create(switchGroup.Id, "Tactile Brown", "Brown", "BRN", Money.Zero(Currency.USD), 30, isDefault: true, displayOrder: 1),
            ProductOption.Create(switchGroup.Id, "Linear Red", "Red", "RED", Money.Zero(Currency.USD), 20, isDefault: false, displayOrder: 2),
            ProductOption.Create(switchGroup.Id, "Silent Tactile", "Silent", "SLN", Money.Create(15.00m, Currency.USD), 15, isDefault: false, displayOrder: 3),
            ProductOption.Create(addOnsGroup.Id, "Ergonomic Walnut Wrist Rest", "WristRest", "WRST", Money.Create(25.00m, Currency.USD), 40, isDefault: false, displayOrder: 1),
            ProductOption.Create(addOnsGroup.Id, "Aviator Coiled USB-C Cable", "CoiledCable", "CBL", Money.Create(19.00m, Currency.USD), 50, isDefault: false, displayOrder: 2)
        };

        await dbContext.Categories.AddRangeAsync([electronics, laptops, accessories], cancellationToken);
        await dbContext.Products.AddRangeAsync([proBook, keyboard], cancellationToken);
        await dbContext.ProductOptionGroups.AddRangeAsync(
            [memoryGroup, storageGroup, switchGroup, addOnsGroup],
            cancellationToken);
        await dbContext.ProductOptions.AddRangeAsync(proBookOptions, cancellationToken);
        await dbContext.ProductOptions.AddRangeAsync(keyboardOptions, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
