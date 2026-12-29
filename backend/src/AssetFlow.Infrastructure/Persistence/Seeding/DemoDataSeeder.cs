using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Inventory;
using AssetFlow.Domain.Lending;
using AssetFlow.Domain.Reservations;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Seeding;

/// <summary>
/// Jeu de données synthétique pour la démonstration : un espace, cinq comptes, un catalogue et des prêts
/// (dont un en retard et un retourné). Les adresses en <c>.test</c> et le mot de passe ne servent qu'en local.
/// Exécuté uniquement sur demande explicite (<c>--seed-demo</c>).
/// </summary>
public sealed class DemoDataSeeder(AppDbContext db, IPasswordHasher passwordHasher, IClock clock)
{
    public const string DemoPassword = "Demo-AssetFlow-2026";

    private const string AdminEmail = "admin@demo.assetflow.test";
    private const string ManagerEmail = "gestion@demo.assetflow.test";
    private const string AliceEmail = "alice@demo.assetflow.test";
    private const string BobEmail = "bob@demo.assetflow.test";
    private const string ChloeEmail = "chloe@demo.assetflow.test";

    /// <returns>true si le jeu de données a été inséré, false s'il était déjà présent.</returns>
    public async Task<bool> SeedAsync(CancellationToken cancellationToken)
    {
        var alreadySeeded = await db.Users
            .FromSqlInterpolated($"SELECT * FROM users WHERE email = {AdminEmail}")
            .AnyAsync(cancellationToken);
        if (alreadySeeded)
        {
            return false;
        }

        var now = clock.UtcNow;
        var createdAt = now.AddDays(-90);
        var passwordHash = passwordHasher.Hash(DemoPassword);

        var organization = new Organization(
            Guid.CreateVersion7(),
            WorkspaceName.Create("Démo — Atelier Lumière"),
            createdAt);

        var userIds = new Dictionary<string, Guid>();
        foreach (var (email, displayName, role) in People())
        {
            var userId = Guid.CreateVersion7();
            userIds[email] = userId;
            organization.AddMember(userId, role, createdAt);
            db.Users.Add(new User(
                userId,
                Email.Create(email),
                DisplayName.Create(displayName),
                passwordHash,
                createdAt));
        }

        db.Organizations.Add(organization);

        var assets = new Dictionary<string, Asset>();
        foreach (var (code, name, category, serialNumber) in Catalog())
        {
            var asset = Asset.Register(
                Guid.CreateVersion7(),
                organization.Id,
                InventoryCode.Create(code),
                AssetName.Create(name),
                AssetCategory.Create(category),
                SerialNumber.Create(serialNumber),
                createdAt);
            assets[code] = asset;
            db.Assets.Add(asset);
        }

        assets["ECH-0001"].Archive(isOnLoan: false, now.AddDays(-60));

        var manager = userIds[ManagerEmail];
        void Lend(string code, string borrowerEmail, DateTimeOffset checkedOut, DateTimeOffset? dueAt, DateTimeOffset? returnedAt = null)
        {
            var loan = Loan.Start(
                Guid.CreateVersion7(),
                organization.Id,
                assets[code].Id,
                userIds[borrowerEmail],
                manager,
                dueAt,
                checkedOut);

            if (returnedAt is { } returned)
            {
                loan.Return(manager, returned);
            }

            db.Loans.Add(loan);
        }

        Lend("PC-0001", AliceEmail, now.AddDays(-3), now.AddDays(11));
        Lend("SCR-0001", ChloeEmail, now.AddDays(-1), now.AddDays(6));
        Lend("CAM-0001", BobEmail, now.AddDays(-20), now.AddDays(-5));
        Lend("DRL-0001", ChloeEmail, now.AddDays(-30), now.AddDays(-20), returnedAt: now.AddDays(-22));
        Lend("PC-0002", AliceEmail, now.AddDays(-40), now.AddDays(-30), returnedAt: now.AddDays(-33));

        // Réservation à venir pour la démonstration de V2 (le collaborateur reçoit une notification à la création).
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        db.Reservations.Add(Reservation.Create(
            Guid.CreateVersion7(),
            organization.Id,
            assets["TAB-0001"].Id,
            userIds[ChloeEmail],
            manager,
            ReservationPeriod.Create(today.AddDays(10), today.AddDays(14), today),
            now));

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static IEnumerable<(string Email, string DisplayName, Role Role)> People() =>
    [
        (AdminEmail, "Camille Admin", Role.Admin),
        (ManagerEmail, "Mathieu Gestion", Role.Manager),
        (AliceEmail, "Alice Martin", Role.Member),
        (BobEmail, "Bob Durand", Role.Member),
        (ChloeEmail, "Chloé Petit", Role.Member),
    ];

    private static IEnumerable<(string Code, string Name, string? Category, string? SerialNumber)> Catalog() =>
    [
        ("PC-0001", "Ordinateur portable 14 pouces", "Informatique", "LX14-0001"),
        ("PC-0002", "Ordinateur portable 14 pouces", "Informatique", "LX14-0002"),
        ("SCR-0001", "Écran 27 pouces", "Informatique", "DL27-7781"),
        ("TAB-0001", "Tablette tactile 10 pouces", "Informatique", null),
        ("PRJ-0001", "Vidéoprojecteur portable", "Audiovisuel", "VP-992"),
        ("CAM-0001", "Caméra vidéo HD", "Audiovisuel", null),
        ("DRL-0001", "Perceuse-visseuse sans fil", "Outillage", null),
        ("ECH-0001", "Échelle 3 plans", "Outillage", null),
    ];
}
