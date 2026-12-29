using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Inventory.Dtos;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Application.Lending.Dtos;
using AssetFlow.Application.Lending.Ports;
using AssetFlow.Domain.Inventory;
using AssetFlow.Domain.Lending;

namespace AssetFlow.Application.Tests.Support;

public sealed class FakeAssetRepository(FakeStore store) : IAssetRepository
{
    public Task<Asset?> GetAsync(Guid organizationId, Guid assetId, CancellationToken cancellationToken) =>
        Task.FromResult(Find(organizationId, assetId));

    public Task<Asset?> GetForUpdateAsync(Guid organizationId, Guid assetId, CancellationToken cancellationToken) =>
        Task.FromResult(Find(organizationId, assetId));

    public Task<bool> InventoryCodeExistsAsync(
        Guid organizationId,
        InventoryCode inventoryCode,
        Guid? excludedAssetId,
        CancellationToken cancellationToken) =>
        Task.FromResult(store.Assets.Values.Any(asset =>
            asset.OrganizationId == organizationId
            && asset.InventoryCode == inventoryCode
            && asset.Id != excludedAssetId));

    public Task AddAsync(Asset asset, CancellationToken cancellationToken)
    {
        store.Assets[asset.Id] = asset;
        return Task.CompletedTask;
    }

    private Asset? Find(Guid organizationId, Guid assetId) =>
        store.Assets.GetValueOrDefault(assetId) is { } asset && asset.OrganizationId == organizationId ? asset : null;
}

public sealed class FakeAssetQueries(FakeStore store) : IAssetQueries
{
    public Task<AssetDto?> GetAsync(Guid organizationId, Guid assetId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var asset = store.Assets.GetValueOrDefault(assetId);
        if (asset is null || asset.OrganizationId != organizationId)
        {
            return Task.FromResult<AssetDto?>(null);
        }

        return Task.FromResult<AssetDto?>(ToDto(asset, now));
    }

    public Task<PagedResult<AssetDto>> ListAsync(
        Guid organizationId,
        AssetListFilter filter,
        PageQuery page,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var matching = store.Assets.Values
            .Where(asset => asset.OrganizationId == organizationId)
            .Select(asset => ToDto(asset, now))
            .Where(dto => filter.Status is null || dto.Status == filter.Status)
            .OrderBy(dto => dto.InventoryCode)
            .ToList();

        var items = matching.Skip(page.Skip).Take(page.PageSize).ToList();
        return Task.FromResult(new PagedResult<AssetDto>(items, page.Page, page.PageSize, matching.Count));
    }

    private AssetDto ToDto(Asset asset, DateTimeOffset now)
    {
        var openLoan = store.Loans.Values.FirstOrDefault(loan => loan.AssetId == asset.Id && loan.IsOpen);
        var currentLoan = openLoan is null
            ? null
            : new AssetLoanInfo(
                openLoan.Id,
                openLoan.BorrowerId,
                store.Users[openLoan.BorrowerId].DisplayName.Value,
                openLoan.CheckedOutAt,
                openLoan.DueAt,
                openLoan.IsOverdueAt(now));

        return new AssetDto(
            asset.Id,
            asset.InventoryCode.Value,
            asset.Name.Value,
            asset.Category?.Value,
            asset.SerialNumber?.Value,
            asset.StatusWith(openLoan is not null),
            asset.ArchivedAt,
            asset.CreatedAt,
            currentLoan);
    }
}

public sealed class FakeLoanRepository(FakeStore store) : ILoanRepository
{
    public Task<Loan?> GetForUpdateAsync(Guid organizationId, Guid loanId, CancellationToken cancellationToken)
    {
        var loan = store.Loans.GetValueOrDefault(loanId);
        return Task.FromResult(loan is not null && loan.OrganizationId == organizationId ? loan : null);
    }

    public Task<Loan?> FindOpenForAssetAsync(Guid organizationId, Guid assetId, CancellationToken cancellationToken) =>
        Task.FromResult(store.Loans.Values.FirstOrDefault(loan =>
            loan.OrganizationId == organizationId && loan.AssetId == assetId && loan.IsOpen));

    public Task AddAsync(Loan loan, CancellationToken cancellationToken)
    {
        store.Loans[loan.Id] = loan;
        return Task.CompletedTask;
    }
}

public sealed class FakeLoanQueries(FakeStore store) : ILoanQueries
{
    public Task<LoanDto?> GetAsync(Guid organizationId, Guid loanId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var loan = store.Loans.GetValueOrDefault(loanId);
        if (loan is null || loan.OrganizationId != organizationId)
        {
            return Task.FromResult<LoanDto?>(null);
        }

        return Task.FromResult<LoanDto?>(ToDto(loan, now));
    }

    public Task<PagedResult<LoanDto>> ListAsync(
        Guid organizationId,
        LoanFilter filter,
        PageQuery page,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var matching = store.Loans.Values
            .Where(loan => loan.OrganizationId == organizationId)
            .Where(loan => filter.AssetId is null || loan.AssetId == filter.AssetId)
            .Where(loan => filter.BorrowerId is null || loan.BorrowerId == filter.BorrowerId)
            .Where(loan => Matches(filter.Status, loan, now))
            .OrderByDescending(loan => loan.CheckedOutAt)
            .Select(loan => ToDto(loan, now))
            .ToList();

        var items = matching.Skip(page.Skip).Take(page.PageSize).ToList();
        return Task.FromResult(new PagedResult<LoanDto>(items, page.Page, page.PageSize, matching.Count));
    }

    private LoanDto ToDto(Loan loan, DateTimeOffset now)
    {
        var asset = store.Assets[loan.AssetId];
        var borrower = store.Users[loan.BorrowerId];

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

    private static bool Matches(LoanStatusFilter status, Loan loan, DateTimeOffset now) => status switch
    {
        LoanStatusFilter.Active => loan.IsOpen,
        LoanStatusFilter.Overdue => loan.IsOverdueAt(now),
        LoanStatusFilter.Returned => !loan.IsOpen,
        _ => true,
    };
}
