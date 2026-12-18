using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Infrastructure.Persistence.Configurations;

public sealed class ProductOptionConfiguration : IEntityTypeConfiguration<ProductOption>
{
    public void Configure(EntityTypeBuilder<ProductOption> builder)
    {
        builder.ToTable("ProductOptions");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.HasQueryFilter(o => !o.IsRemoved);

        builder.Property(o => o.IsRemoved)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(o => o.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(o => o.CreatedAtUtc)
            .IsRequired();

        builder.Property(o => o.UpdatedAtUtc)
            .IsRequired(false);

        builder.Property(o => o.Name)
            .IsRequired()
            .HasMaxLength(ProductOption.NameMaxLength);

        builder.Property(o => o.Value)
            .HasMaxLength(ProductOption.ValueMaxLength)
            .IsRequired(false);

        builder.Property(o => o.SkuSuffix)
            .HasMaxLength(ProductOption.SkuSuffixMaxLength)
            .IsRequired(false);

        builder.OwnsOne(o => o.PriceAdjustment, priceBuilder =>
        {
            priceBuilder.Property(m => m.Amount)
                .HasColumnName("PriceAdjustmentAmount")
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            priceBuilder.Property(m => m.Currency)
                .HasColumnName("PriceAdjustmentCurrency")
                .HasConversion<string>()
                .HasMaxLength(3)
                .IsRequired();
        });
        builder.Navigation(o => o.PriceAdjustment).IsRequired();

        builder.Property(o => o.StockQuantity)
            .IsRequired();

        builder.Property(o => o.IsDefault)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(o => o.DisplayOrder)
            .IsRequired()
            .HasDefaultValue(0);

        builder.HasOne(o => o.OptionGroup)
            .WithMany(g => g.Options)
            .HasForeignKey(o => o.ProductOptionGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        // Filtered unique index scopes option-name uniqueness to active rows within each group.
        builder.HasIndex(o => new { o.ProductOptionGroupId, o.Name })
            .IsUnique()
            .HasFilter("[IsRemoved] = 0");

        builder.HasIndex(o => o.ProductOptionGroupId);
        builder.HasIndex(o => o.IsActive);
    }
}
