using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReservationsAndNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Permet d'indexer l'égalité sur un uuid dans une contrainte d'exclusion GiST (fourni avec PostgreSQL).
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");

            migrationBuilder.AddUniqueConstraint(
                name: "ux_loans_organization_id_id",
                table: "loans",
                columns: new[] { "organization_id", "id" });

            migrationBuilder.CreateTable(
                name: "notifications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recipient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    message = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    dedupe_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notifications", x => x.id);
                    table.ForeignKey(
                        name: "fk_notifications_memberships_organization_id_recipient_id",
                        columns: x => new { x.organization_id, x.recipient_id },
                        principalTable: "memberships",
                        principalColumns: new[] { "organization_id", "user_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "reservations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    asset_id = table.Column<Guid>(type: "uuid", nullable: false),
                    borrower_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                    starts_on = table.Column<DateOnly>(type: "date", nullable: false),
                    ends_on = table.Column<DateOnly>(type: "date", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    fulfilled_by_loan_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reservations", x => x.id);
                    table.CheckConstraint("ck_reservations_period", "ends_on >= starts_on");
                    table.ForeignKey(
                        name: "fk_reservations_assets_organization_id_asset_id",
                        columns: x => new { x.organization_id, x.asset_id },
                        principalTable: "assets",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reservations_loans_organization_id_fulfilled_by_loan_id",
                        columns: x => new { x.organization_id, x.fulfilled_by_loan_id },
                        principalTable: "loans",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reservations_memberships_organization_id_borrower_id",
                        columns: x => new { x.organization_id, x.borrower_id },
                        principalTable: "memberships",
                        principalColumns: new[] { "organization_id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reservations_memberships_organization_id_created_by_id",
                        columns: x => new { x.organization_id, x.created_by_id },
                        principalTable: "memberships",
                        principalColumns: new[] { "organization_id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            // RES-02 : deux réservations non annulées d'un même actif ne peuvent pas se chevaucher (bornes incluses).
            // Contrainte absente du modèle EF : elle est donc ajoutée en SQL brut, comme l'index partiel des prêts.
            migrationBuilder.Sql(
                "ALTER TABLE reservations ADD CONSTRAINT ex_reservations_asset_period " +
                "EXCLUDE USING gist (asset_id WITH =, daterange(starts_on, ends_on, '[]') WITH &&) " +
                "WHERE (cancelled_at IS NULL);");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_recipient_read_created",
                table: "notifications",
                columns: new[] { "organization_id", "recipient_id", "read_at", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ux_notifications_dedupe_key",
                table: "notifications",
                column: "dedupe_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_reservations_organization_asset_ends_on",
                table: "reservations",
                columns: new[] { "organization_id", "asset_id", "ends_on" });

            migrationBuilder.CreateIndex(
                name: "ix_reservations_organization_borrower_ends_on",
                table: "reservations",
                columns: new[] { "organization_id", "borrower_id", "ends_on" });

            migrationBuilder.CreateIndex(
                name: "ix_reservations_organization_id_created_by_id",
                table: "reservations",
                columns: new[] { "organization_id", "created_by_id" });

            migrationBuilder.CreateIndex(
                name: "ix_reservations_organization_id_fulfilled_by_loan_id",
                table: "reservations",
                columns: new[] { "organization_id", "fulfilled_by_loan_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "notifications");

            migrationBuilder.DropTable(
                name: "reservations");

            migrationBuilder.DropUniqueConstraint(
                name: "ux_loans_organization_id_id",
                table: "loans");
        }
    }
}
