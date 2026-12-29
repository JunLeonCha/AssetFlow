using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Inventory;
using AssetFlow.Domain.Lending;
using AssetFlow.Domain.Reservations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Persistence.Configurations;

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("reservations", table =>
        {
            table.HasCheckConstraint("ck_reservations_period", "ends_on >= starts_on");
        });

        builder.HasKey(reservation => reservation.Id);

        // Clés composites : actif, emprunteur, auteur et prêt honoré appartiennent tous à la même organisation.
        builder.HasOne<Asset>()
            .WithMany()
            .HasForeignKey(reservation => new { reservation.OrganizationId, reservation.AssetId })
            .HasPrincipalKey(asset => new { asset.OrganizationId, asset.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Membership>()
            .WithMany()
            .HasForeignKey(reservation => new { reservation.OrganizationId, reservation.BorrowerId })
            .HasPrincipalKey(membership => new { membership.OrganizationId, membership.UserId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Membership>()
            .WithMany()
            .HasForeignKey(reservation => new { reservation.OrganizationId, reservation.CreatedById })
            .HasPrincipalKey(membership => new { membership.OrganizationId, membership.UserId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Loan>()
            .WithMany()
            .HasForeignKey(reservation => new { reservation.OrganizationId, reservation.FulfilledByLoanId })
            .HasPrincipalKey(loan => new { loan.OrganizationId, loan.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // La contrainte d'exclusion (RES-02) n'existe pas dans le modèle EF : elle est ajoutée en SQL brut dans la migration.
        builder.HasIndex(reservation => new { reservation.OrganizationId, reservation.BorrowerId, reservation.EndsOn })
            .HasDatabaseName("ix_reservations_organization_borrower_ends_on");

        builder.HasIndex(reservation => new { reservation.OrganizationId, reservation.AssetId, reservation.EndsOn })
            .HasDatabaseName("ix_reservations_organization_asset_ends_on");

        builder.Property(reservation => reservation.StartsOn);
        builder.Property(reservation => reservation.EndsOn);
        builder.Property(reservation => reservation.CreatedAt);
        builder.Property(reservation => reservation.CancelledAt);
        builder.Property(reservation => reservation.FulfilledByLoanId);
    }
}
