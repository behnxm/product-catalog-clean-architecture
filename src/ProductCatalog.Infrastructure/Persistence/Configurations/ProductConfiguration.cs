using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);
        // Primary keys are generated in the domain via Guid.CreateVersion7() before persistence.
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.HasQueryFilter(p => !p.IsRemoved);

        builder.Property(p => p.IsRemoved)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(p => p.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(p => p.CreatedAtUtc)
            .IsRequired();

        builder.Property(p => p.UpdatedAtUtc)
            .IsRequired(false);

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(Product.NameMaxLength);

        builder.Property(p => p.Slug)
            .HasConversion(slug => slug.Value, value => Slug.Create(value))
            .HasMaxLength(Slug.MaxLength)
            .IsRequired();

        builder.Property(p => p.Sku)
            .HasConversion(sku => sku.Value, value => Sku.Create(value))
            .HasMaxLength(Sku.MaxLength)
            .IsRequired();

        builder.Property(p => p.ShortDescription)
            .HasMaxLength(Product.ShortDescriptionMaxLength)
            .IsRequired(false);

        builder.Property(p => p.Description)
            .HasMaxLength(Product.DescriptionMaxLength)
            .IsRequired(false);

        builder.OwnsOne(p => p.BasePrice, priceBuilder =>
        {
            priceBuilder.Property(m => m.Amount)
                .HasColumnName("BasePriceAmount")
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            priceBuilder.Property(m => m.Currency)
                .HasColumnName("BasePriceCurrency")
                .HasConversion<string>()
                .HasMaxLength(3)
                .IsRequired();
        });
        builder.Navigation(p => p.BasePrice).IsRequired();

        builder.Property(p => p.StockQuantity)
            .IsRequired();

        builder.Property(p => p.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        // Restrict avoids SQL Server cascade-path conflicts and prevents accidental hard-cascade deletion.
        builder.HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Metadata.FindNavigation(nameof(Product.OptionGroups))?
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // Filtered unique indexes allow soft-deleted product slugs and SKUs to be reclaimed safely.
        builder.HasIndex(p => p.Slug)
            .IsUnique()
            .HasFilter("[IsRemoved] = 0");

        builder.HasIndex(p => p.Sku)
            .IsUnique()
            .HasFilter("[IsRemoved] = 0");

        builder.HasIndex(p => p.CategoryId);
        builder.HasIndex(p => p.Status);
        builder.HasIndex(p => p.IsActive);
    }
}
