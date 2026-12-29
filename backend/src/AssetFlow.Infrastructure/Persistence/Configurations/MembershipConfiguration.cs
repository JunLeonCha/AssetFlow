using AssetFlow.Domain.Identity;
using AssetFlow.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Persistence.Configurations;

internal sealed class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> builder)
    {
        builder.ToTable("memberships", table =>
        {
            table.HasCheckConstraint("ck_memberships_role", "role IN ('MEMBER', 'MANAGER', 'ADMIN')");
        });

        builder.HasKey(membership => new { membership.OrganizationId, membership.UserId });

        builder.Property(membership => membership.Role)
            .HasConversion(new RoleConverter())
            .HasMaxLength(16);

        // Un utilisateur ne peut appartenir qu'à un seul espace (décision documentée dans CLAUDE.md).
        builder.HasIndex(membership => membership.UserId)
            .IsUnique()
            .HasDatabaseName("ux_memberships_user_id");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(membership => membership.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
