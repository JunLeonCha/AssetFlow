using AssetFlow.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Persistence.Configurations;

internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("organizations");
        builder.HasKey(organization => organization.Id);

        builder.Property(organization => organization.Name)
            .HasConversion(name => name.Value, value => WorkspaceName.Create(value))
            .HasMaxLength(120);

        builder.HasMany(organization => organization.Memberships)
            .WithOne()
            .HasForeignKey(membership => membership.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(organization => organization.Memberships)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
