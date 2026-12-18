using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProductCatalog.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261217172302_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Categories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Slug = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                DisplayOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                ParentCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsRemoved = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Categories", x => x.Id);
                table.ForeignKey(
                    name: "FK_Categories_Categories_ParentCategoryId",
                    column: x => x.ParentCategoryId,
                    principalTable: "Categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Products",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Slug = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Sku = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                ShortDescription = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                BasePriceAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                BasePriceCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                StockQuantity = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsRemoved = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Products", x => x.Id);
                table.ForeignKey(
                    name: "FK_Products_Categories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "Categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ProductOptionGroups",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                SelectionType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                IsRequired = table.Column<bool>(type: "bit", nullable: false),
                DisplayOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                IsRemoved = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductOptionGroups", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProductOptionGroups_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ProductOptions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProductOptionGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Value = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                SkuSuffix = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                PriceAdjustmentAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                PriceAdjustmentCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                StockQuantity = table.Column<int>(type: "int", nullable: false),
                IsDefault = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                DisplayOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                IsRemoved = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductOptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProductOptions_ProductOptionGroups_ProductOptionGroupId",
                    column: x => x.ProductOptionGroupId,
                    principalTable: "ProductOptionGroups",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Categories_IsActive",
            table: "Categories",
            column: "IsActive");

        migrationBuilder.CreateIndex(
            name: "IX_Categories_ParentCategoryId",
            table: "Categories",
            column: "ParentCategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_Categories_Slug",
            table: "Categories",
            column: "Slug",
            unique: true,
            filter: "[IsRemoved] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_ProductOptionGroups_IsActive",
            table: "ProductOptionGroups",
            column: "IsActive");

        migrationBuilder.CreateIndex(
            name: "IX_ProductOptionGroups_ProductId",
            table: "ProductOptionGroups",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_ProductOptionGroups_ProductId_Name",
            table: "ProductOptionGroups",
            columns: new[] { "ProductId", "Name" },
            unique: true,
            filter: "[IsRemoved] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_ProductOptions_IsActive",
            table: "ProductOptions",
            column: "IsActive");

        migrationBuilder.CreateIndex(
            name: "IX_ProductOptions_ProductOptionGroupId",
            table: "ProductOptions",
            column: "ProductOptionGroupId");

        migrationBuilder.CreateIndex(
            name: "IX_ProductOptions_ProductOptionGroupId_Name",
            table: "ProductOptions",
            columns: new[] { "ProductOptionGroupId", "Name" },
            unique: true,
            filter: "[IsRemoved] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Products_CategoryId",
            table: "Products",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_Products_IsActive",
            table: "Products",
            column: "IsActive");

        migrationBuilder.CreateIndex(
            name: "IX_Products_Sku",
            table: "Products",
            column: "Sku",
            unique: true,
            filter: "[IsRemoved] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Products_Slug",
            table: "Products",
            column: "Slug",
            unique: true,
            filter: "[IsRemoved] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Products_Status",
            table: "Products",
            column: "Status");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ProductOptions");

        migrationBuilder.DropTable(
            name: "ProductOptionGroups");

        migrationBuilder.DropTable(
            name: "Products");

        migrationBuilder.DropTable(
            name: "Categories");
    }
}
