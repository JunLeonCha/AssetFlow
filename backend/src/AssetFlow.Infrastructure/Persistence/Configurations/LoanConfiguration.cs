using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Inventory;
using AssetFlow.Domain.Lending;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Persistence.Configurations;

internal sealed class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("loans", table =>
        {
            table.HasCheckConstraint(
                "ck_loans_due_after_checkout",
                "due_at IS NULL OR due_at >= checked_out_at");
            table.HasCheckConstraint(
                "ck_loans_returned_after_checkout",
                "returned_at IS NULL OR returned_at >= checked_out_at");
        });

        builder.HasKey(loan => loan.Id);

        // Clé alternative cible des clés composites des réservations honorées par un prêt.
        builder.HasAlternateKey(loan => new { loan.OrganizationId, loan.Id })
            .HasName("ux_loans_organization_id_id");

        // Clés composites : l'actif et les personnes doivent appartenir à la même organisation que l'emprunt.
        builder.HasOne<Asset>()
            .WithMany()
            .HasForeignKey(loan => new { loan.OrganizationId, loan.AssetId })
            .HasPrincipalKey(asset => new { asset.OrganizationId, asset.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Membership>()
            .WithMany()
            .HasForeignKey(loan => new { loan.OrganizationId, loan.BorrowerId })
            .HasPrincipalKey(membership => new { membership.OrganizationId, membership.UserId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Membership>()
            .WithMany()
            .HasForeignKey(loan => new { loan.OrganizationId, loan.IssuedById })
            .HasPrincipalKey(membership => new { membership.OrganizationId, membership.UserId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Membership>()
            .WithMany()
            .HasForeignKey(loan => new { loan.OrganizationId, loan.ReturnedById })
            .HasPrincipalKey(membership => new { membership.OrganizationId, membership.UserId })
            .OnDelete(DeleteBehavior.Restrict);

        // AS-02 : invariant final. Un seul emprunt ouvert par actif, même si deux instances de l'API se disputent.
        builder.HasIndex(loan => loan.AssetId)
            .IsUnique()
            .HasFilter("returned_at IS NULL")
            .HasDatabaseName("one_open_loan_per_asset");

        builder.HasIndex(loan => new { loan.OrganizationId, loan.BorrowerId, loan.ReturnedAt })
            .HasDatabaseName("loan_by_borrower");

        builder.HasIndex(loan => new { loan.OrganizationId, loan.AssetId, loan.CheckedOutAt })
            .HasDatabaseName("ix_loans_organization_asset_checked_out_at");

        builder.Property(loan => loan.CheckedOutAt);
        builder.Property(loan => loan.DueAt);
        builder.Property(loan => loan.ReturnedAt);
    }
}
