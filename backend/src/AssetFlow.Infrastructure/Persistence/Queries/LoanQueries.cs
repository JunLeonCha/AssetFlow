using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Lending.Dtos;
using AssetFlow.Application.Lending.Ports;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Inventory;
using AssetFlow.Domain.Lending;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Queries;

/// <summary>
/// Lecture des emprunts. Filtrage, tri et pagination portent sur l'entité <see cref="Loan"/> ; les noms de l'actif
/// et de l'emprunteur sont chargés ensuite en une requête chacun. Cette forme reste traduisible par EF Core.
/// </summary>
internal sealed class LoanQueries(AppDbContext db) : ILoanQueries
{
    public async Task<LoanDto?> GetAsync(Guid organizationId, Guid loanId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var loan = await db.Loans.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.OrganizationId == organizationId && candidate.Id == loanId, cancellationToken);
        if (loan is null)
        {
            return null;
        }

        var names = await LoadNamesAsync([loan], cancellationToken);
        return ToDto(loan, names, now);
    }

    public async Task<PagedResult<LoanDto>> ListAsync(
        Guid organizationId,
        LoanFilter filter,
        PageQuery page,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var loans = Filter(organizationId, filter, now);
        var total = await loans.CountAsync(cancellationToken);
        var rows = await loans
            .OrderByDescending(loan => loan.CheckedOutAt)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        var names = await LoadNamesAsync(rows, cancellationToken);
        var items = rows.Select(loan => ToDto(loan, names, now)).ToList();

        return new PagedResult<LoanDto>(items, page.Page, page.PageSize, total);
    }

    private IQueryable<Loan> Filter(Guid organizationId, LoanFilter filter, DateTimeOffset now)
    {
        var loans = db.Loans.AsNoTracking().Where(loan => loan.OrganizationId == organizationId);

        if (filter.AssetId is { } assetId)
        {
            loans = loans.Where(loan => loan.AssetId == assetId);
        }

        if (filter.BorrowerId is { } borrowerId)
        {
            loans = loans.Where(loan => loan.BorrowerId == borrowerId);
        }

        return filter.Status switch
        {
            LoanStatusFilter.Active => loans.Where(loan => loan.ReturnedAt == null),
            LoanStatusFilter.Overdue => loans.Where(loan => loan.ReturnedAt == null && loan.DueAt != null && loan.DueAt < now),
            LoanStatusFilter.Returned => loans.Where(loan => loan.ReturnedAt != null),
            _ => loans,
        };
    }

    private async Task<LoanNames> LoadNamesAsync(IReadOnlyCollection<Loan> loans, CancellationToken cancellationToken)
    {
        var assetIds = loans.Select(loan => loan.AssetId).Distinct().ToArray();
        var borrowerIds = loans.Select(loan => loan.BorrowerId).Distinct().ToArray();

        var assets = await db.Assets.AsNoTracking()
            .Where(asset => assetIds.Contains(asset.Id))
            .ToDictionaryAsync(asset => asset.Id, cancellationToken);
        var borrowers = await db.Users.AsNoTracking()
            .Where(user => borrowerIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, cancellationToken);

        return new LoanNames(assets, borrowers);
    }

    private static LoanDto ToDto(Loan loan, LoanNames names, DateTimeOffset now)
    {
        var asset = names.Assets[loan.AssetId];
        var borrower = names.Borrowers[loan.BorrowerId];

        return new LoanDto(
            loan.Id,
            loan.AssetId,
            asset.InventoryCode.Value,
            asset.Name.Value,
            loan.BorrowerId,
            borrower.DisplayName.Value,
            loan.CheckedOutAt,
            loan.DueAt,
            loan.ReturnedAt,
            loan.StatusAt(now));
    }

    private sealed record LoanNames(Dictionary<Guid, Asset> Assets, Dictionary<Guid, User> Borrowers);
}
