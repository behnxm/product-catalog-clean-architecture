using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Infrastructure.Persistence.Configurations;

public sealed class ProductOptionGroupConfiguration : IEntityTypeConfiguration<ProductOptionGroup>
{
    public void Configure(EntityTypeBuilder<ProductOptionGroup> builder)
    {
        builder.ToTable("ProductOptionGroups");

        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();

        builder.HasQueryFilter(g => !g.IsRemoved);

        builder.Property(g => g.IsRemoved)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(g => g.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(g => g.CreatedAtUtc)
            .IsRequired();

        builder.Property(g => g.UpdatedAtUtc)
            .IsRequired(false);

        builder.Property(g => g.Name)
            .IsRequired()
            .HasMaxLength(ProductOptionGroup.NameMaxLength);

        builder.Property(g => g.Description)
            .HasMaxLength(ProductOptionGroup.DescriptionMaxLength)
            .IsRequired(false);

        builder.Property(g => g.SelectionType)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(g => g.IsRequired)
            .IsRequired();

        builder.Property(g => g.DisplayOrder)
            .IsRequired()
            .HasDefaultValue(0);

        builder.HasOne(g => g.Product)
            .WithMany(p => p.OptionGroups)
            .HasForeignKey(g => g.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Metadata.FindNavigation(nameof(ProductOptionGroup.Options))?
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // Filtered unique index scopes group-name uniqueness to non-removed rows per product.
        builder.HasIndex(g => new { g.ProductId, g.Name })
            .IsUnique()
            .HasFilter("[IsRemoved] = 0");

        builder.HasIndex(g => g.ProductId);
        builder.HasIndex(g => g.IsActive);
    }
}
