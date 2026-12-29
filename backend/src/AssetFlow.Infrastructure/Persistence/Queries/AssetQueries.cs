using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Inventory.Dtos;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Queries;

internal sealed class AssetQueries(AppDbContext db) : IAssetQueries
{
    public async Task<AssetDto?> GetAsync(Guid organizationId, Guid assetId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var asset = await db.Assets.AsNoTracking()
            .FirstOrDefaultAsync(a => a.OrganizationId == organizationId && a.Id == assetId, cancellationToken);
        if (asset is null)
        {
            return null;
        }

        var currentLoans = await LoadCurrentLoansAsync([asset.Id], now, cancellationToken);
        return ToDto(asset, currentLoans.GetValueOrDefault(asset.Id));
    }

    public async Task<PagedResult<AssetDto>> ListAsync(
        Guid organizationId,
        AssetListFilter filter,
        PageQuery page,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var assets = FilterAssets(organizationId, filter);
        var total = await assets.CountAsync(cancellationToken);
        var rows = await assets
            .OrderBy(asset => asset.InventoryCode)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        var currentLoans = await LoadCurrentLoansAsync(rows.Select(asset => asset.Id).ToArray(), now, cancellationToken);
        var items = rows.Select(asset => ToDto(asset, currentLoans.GetValueOrDefault(asset.Id))).ToList();

        return new PagedResult<AssetDto>(items, page.Page, page.PageSize, total);
    }

    /// <summary>
    /// Filtre le catalogue. La recherche libre et la catégorie passent par SQL paramétré, car les textes sont des
    /// value objects convertis que LINQ ne sait pas comparer. L'état (archivé, prêté) reste en LINQ.
    /// </summary>
    private IQueryable<Asset> FilterAssets(Guid organizationId, AssetListFilter filter)
    {
        var search = string.IsNullOrWhiteSpace(filter.Search) ? null : $"%{EscapeLike(filter.Search.Trim())}%";
        var category = AssetCategory.Create(filter.Category)?.Value;

        // Les paramètres facultatifs sont castés en text : PostgreSQL ne peut pas deviner le type d'un NULL seul.
        IQueryable<Asset> assets = db.Assets
            .FromSqlInterpolated($"""
                SELECT * FROM assets a
                WHERE a.organization_id = {organizationId}
                  AND ({search}::text IS NULL
                       OR a.inventory_code ILIKE {search}::text
                       OR a.name ILIKE {search}::text
                       OR a.category ILIKE {search}::text
                       OR EXISTS (
                            SELECT 1 FROM loans l
                            JOIN users u ON u.id = l.borrower_id
                            WHERE l.asset_id = a.id AND l.returned_at IS NULL AND u.display_name ILIKE {search}::text))
                  AND ({category}::text IS NULL OR a.category = {category}::text)
                """)
            .AsNoTracking();

        if (filter.Status is not { } status)
        {
            return assets;
        }

        return status switch
        {
            AssetStatus.Archived => assets.Where(a => a.ArchivedAt != null),
            AssetStatus.Loaned => assets.Where(a =>
                a.ArchivedAt == null && db.Loans.Any(l => l.AssetId == a.Id && l.ReturnedAt == null)),
            AssetStatus.Available => assets.Where(a =>
                a.ArchivedAt == null && !db.Loans.Any(l => l.AssetId == a.Id && l.ReturnedAt == null)),
            _ => assets,
        };
    }

    private async Task<Dictionary<Guid, AssetLoanInfo>> LoadCurrentLoansAsync(
        IReadOnlyCollection<Guid> assetIds,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (assetIds.Count == 0)
        {
            return new Dictionary<Guid, AssetLoanInfo>();
        }

        var rows = await db.Loans.AsNoTracking()
            .Where(loan => assetIds.Contains(loan.AssetId) && loan.ReturnedAt == null)
            .Join(
                db.Users.AsNoTracking(),
                loan => loan.BorrowerId,
                user => user.Id,
                (loan, user) => new { Loan = loan, BorrowerName = user.DisplayName })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            row => row.Loan.AssetId,
            row => new AssetLoanInfo(
                row.Loan.Id,
                row.Loan.BorrowerId,
                row.BorrowerName.Value,
                row.Loan.CheckedOutAt,
                row.Loan.DueAt,
                row.Loan.IsOverdueAt(now)));
    }

    private static AssetDto ToDto(Asset asset, AssetLoanInfo? currentLoan) => new(
        asset.Id,
        asset.InventoryCode.Value,
        asset.Name.Value,
        asset.Category?.Value,
        asset.SerialNumber?.Value,
        asset.StatusWith(currentLoan is not null),
        asset.ArchivedAt,
        asset.CreatedAt,
        currentLoan);

    /// <summary>Échappe les caractères joker de LIKE pour qu'une recherche « 50% » reste littérale.</summary>
    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
