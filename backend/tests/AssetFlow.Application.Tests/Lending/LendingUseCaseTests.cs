using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Lending.Dtos;
using AssetFlow.Application.Lending.UseCases;
using AssetFlow.Application.Inventory.UseCases;
using AssetFlow.Application.Tests.Support;
using AssetFlow.Domain.Common;
using AssetFlow.Domain.Inventory;
using AssetFlow.Domain.Lending;

namespace AssetFlow.Application.Tests.Lending;

public class LendingUseCaseTests
{
    [Fact]
    public async Task A_manager_lends_an_available_asset_to_a_collaborator()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "PC-0001");
        var due = TestWorld.Start.AddDays(7);

        var loan = await world.LendAsset.ExecuteAsync(
            tenant.Manager,
            new LendAssetUseCase.Command(asset.Id, tenant.Member.UserId, due),
            default);

        Assert.Equal(LoanStatus.Active, loan.Status);
        Assert.Equal(due, loan.DueAt);
        var refreshed = await world.GetAsset.ExecuteAsync(tenant.Manager, asset.Id, default);
        Assert.Equal(AssetStatus.Loaned, refreshed.Status);
    }

    [Fact]
    public async Task A_second_loan_on_the_same_asset_is_refused()  // AS-02 / CA-01 (cas séquentiel)
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "PC-0001");
        var command = new LendAssetUseCase.Command(asset.Id, tenant.Member.UserId, null);
        await world.LendAsset.ExecuteAsync(tenant.Manager, command, default);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            world.LendAsset.ExecuteAsync(tenant.Manager, command, default));

        Assert.Equal("ASSET_ALREADY_LOANED", exception.Code);
    }

    [Fact]
    public async Task An_archived_asset_cannot_be_lent()  // CA-03
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "PC-0001", archived: true);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            world.LendAsset.ExecuteAsync(tenant.Manager, new(asset.Id, tenant.Member.UserId, null), default));

        Assert.Equal("ASSET_ARCHIVED", exception.Code);
    }

    [Fact]
    public async Task A_due_date_before_the_loan_is_a_validation_error()  // AS-05
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "PC-0001");

        var exception = await Assert.ThrowsAsync<InvalidValueException>(() =>
            world.LendAsset.ExecuteAsync(
                tenant.Manager,
                new(asset.Id, tenant.Member.UserId, TestWorld.Start.AddDays(-1)),
                default));

        Assert.Equal("dueAt", exception.Field);
    }

    [Fact]
    public async Task A_borrower_from_another_workspace_is_not_found()  // CA-04
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var other = world.AddTenant("Autre atelier");
        var asset = world.AddAsset(tenant, "PC-0001");

        await Assert.ThrowsAsync<NotFoundException>(() =>
            world.LendAsset.ExecuteAsync(tenant.Manager, new(asset.Id, other.Member.UserId, null), default));
    }

    [Fact]
    public async Task An_asset_from_another_workspace_cannot_be_lent()  // CA-04
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var other = world.AddTenant("Autre atelier");
        var foreignAsset = world.AddAsset(other, "PC-9999");

        await Assert.ThrowsAsync<NotFoundException>(() =>
            world.LendAsset.ExecuteAsync(tenant.Manager, new(foreignAsset.Id, tenant.Member.UserId, null), default));
    }

    [Fact]
    public async Task A_collaborator_cannot_lend_an_asset()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "PC-0001");

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            world.LendAsset.ExecuteAsync(tenant.Member, new(asset.Id, tenant.Member.UserId, null), default));
    }

    [Fact]
    public async Task Returning_a_loan_frees_the_asset_and_keeps_the_history()  // CA-02
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "PC-0001");
        var loan = world.AddLoan(tenant, asset, tenant.Member.UserId, dueAt: null);

        var returned = await world.ReturnLoan.ExecuteAsync(tenant.Manager, loan.Id, default);

        Assert.Equal(LoanStatus.Returned, returned.Status);
        Assert.Equal(AssetStatus.Available, (await world.GetAsset.ExecuteAsync(tenant.Manager, asset.Id, default)).Status);
        var history = await world.ListLoans.ExecuteAsync(tenant.Manager, new(LoanStatusFilter.All, asset.Id, null), Page(), default);
        Assert.Equal(1, history.Total);
    }

    [Fact]
    public async Task Returning_twice_is_refused()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "PC-0001");
        var loan = world.AddLoan(tenant, asset, tenant.Member.UserId, dueAt: null);
        await world.ReturnLoan.ExecuteAsync(tenant.Manager, loan.Id, default);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            world.ReturnLoan.ExecuteAsync(tenant.Manager, loan.Id, default));

        Assert.Equal("LOAN_ALREADY_RETURNED", exception.Code);
    }

    [Fact]
    public async Task A_collaborator_cannot_record_a_return()  // AS-04
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "PC-0001");
        var loan = world.AddLoan(tenant, asset, tenant.Member.UserId, dueAt: null);

        await Assert.ThrowsAsync<ForbiddenException>(() => world.ReturnLoan.ExecuteAsync(tenant.Member, loan.Id, default));
    }

    [Fact]
    public async Task A_collaborator_only_sees_their_own_loans()  // CA-04 / persona collaborateur
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var colleague = world.AddPerson(tenant.OrganizationId, Domain.Identity.Role.Member);
        world.AddLoan(tenant, world.AddAsset(tenant, "PC-0001"), tenant.Member.UserId, dueAt: null);
        world.AddLoan(tenant, world.AddAsset(tenant, "PC-0002"), colleague.UserId, dueAt: null);

        var mine = await world.ListMyLoans.ExecuteAsync(tenant.Member, LoanStatusFilter.All, Page(), default);

        Assert.Equal(1, mine.Total);
        Assert.Equal("PC-0001", mine.Items.Single().AssetInventoryCode);
    }

    [Fact]
    public async Task Overdue_filter_lists_open_loans_past_their_due_date()  // AS-06 : calcul à la lecture
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var overdueAsset = world.AddAsset(tenant, "CAM-0001");
        var onTimeAsset = world.AddAsset(tenant, "PC-0001");
        world.AddLoan(tenant, overdueAsset, tenant.Member.UserId, dueAt: TestWorld.Start.AddDays(-2), checkedOutAt: TestWorld.Start.AddDays(-10));
        world.AddLoan(tenant, onTimeAsset, tenant.Member.UserId, dueAt: TestWorld.Start.AddDays(5));

        var overdue = await world.ListLoans.ExecuteAsync(tenant.Manager, new(LoanStatusFilter.Overdue, null, null), Page(), default);

        Assert.Equal(1, overdue.Total);
        Assert.Equal("CAM-0001", overdue.Items.Single().AssetInventoryCode);
        Assert.Equal(LoanStatus.Overdue, overdue.Items.Single().Status);
    }

    private static PageQuery Page() => PageQuery.Create(null, null);
}
