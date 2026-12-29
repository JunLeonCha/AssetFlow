using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Persistence.Configurations;

internal sealed class AssetConfiguration : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> builder)
    {
        builder.ToTable("assets");
        builder.HasKey(asset => asset.Id);

        // Clé alternative utilisée comme cible des clés étrangères composites des emprunts :
        // un emprunt ne peut référencer qu'un actif de SON organisation (tenant vérifié par la base).
        builder.HasAlternateKey(asset => new { asset.OrganizationId, asset.Id })
            .HasName("ux_assets_organization_id_id");

        builder.Property(asset => asset.InventoryCode)
            .HasConversion(code => code.Value, value => InventoryCode.Create(value))
            .HasMaxLength(64);

        builder.HasIndex(asset => new { asset.OrganizationId, asset.InventoryCode })
            .IsUnique()
            .HasDatabaseName("ux_assets_organization_inventory_code");

        builder.Property(asset => asset.Name)
            .HasConversion(name => name.Value, value => AssetName.Create(value))
            .HasMaxLength(160);

        builder.Property(asset => asset.Category)
            .HasConversion(
                category => category == null ? null : category.Value,
                value => AssetCategory.Create(value))
            .HasMaxLength(60);

        builder.Property(asset => asset.SerialNumber)
            .HasConversion(
                serial => serial == null ? null : serial.Value,
                value => SerialNumber.Create(value))
            .HasMaxLength(128);

        builder.Property(asset => asset.ArchivedAt);
        builder.Property(asset => asset.CreatedAt);

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(asset => asset.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
