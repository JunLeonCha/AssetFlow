using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Inventory.UseCases;
using AssetFlow.Application.Lending.Dtos;
using AssetFlow.Application.Lending.UseCases;
using AssetFlow.Application.Reservations.Dtos;
using AssetFlow.Application.Reservations.UseCases;
using AssetFlow.Application.Tests.Support;
using AssetFlow.Domain.Common;
using AssetFlow.Domain.Lending;
using AssetFlow.Domain.Notifications;
using AssetFlow.Domain.Reservations;

namespace AssetFlow.Application.Tests.Reservations;

public class ReservationUseCaseTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(TestWorld.Start.UtcDateTime);

    [Fact]
    public async Task A_manager_reserves_an_asset_and_the_borrower_is_notified()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");

        var reservation = await world.CreateReservation.ExecuteAsync(
            tenant.Manager,
            new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(10), Today.AddDays(14)),
            default);

        Assert.Equal(ReservationStatus.Active, reservation.Status);
        Assert.Equal("TAB-0001", reservation.AssetInventoryCode);
        var notification = Assert.Single(world.Store.Notifications);
        Assert.Equal(NotificationKind.ReservationCreated, notification.Kind);
        Assert.Equal(tenant.Member.UserId, notification.RecipientId);
    }

    [Fact]
    public async Task Overlapping_periods_for_one_asset_are_refused()  // RES-02
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");
        await world.CreateReservation.ExecuteAsync(
            tenant.Manager,
            new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(10), Today.AddDays(14)),
            default);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            world.CreateReservation.ExecuteAsync(
                tenant.Manager,
                new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(14), Today.AddDays(16)),
                default));

        Assert.Equal("RESERVATION_CONFLICT", exception.Code);
    }

    [Fact]
    public async Task A_reservation_cannot_start_in_the_past()  // RES-01
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");

        var exception = await Assert.ThrowsAsync<InvalidValueException>(() =>
            world.CreateReservation.ExecuteAsync(
                tenant.Manager,
                new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(-1), Today.AddDays(2)),
                default));

        Assert.Equal("startsOn", exception.Field);
    }

    [Fact]
    public async Task A_reservation_longer_than_a_year_is_refused()  // RES-01
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");

        var exception = await Assert.ThrowsAsync<InvalidValueException>(() =>
            world.CreateReservation.ExecuteAsync(
                tenant.Manager,
                new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(1), Today.AddDays(400)),
                default));

        Assert.Equal("endsOn", exception.Field);
    }

    [Fact]
    public async Task An_archived_asset_cannot_be_reserved()  // RES-03
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "ECH-0001", archived: true);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            world.CreateReservation.ExecuteAsync(
                tenant.Manager,
                new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(3), Today.AddDays(5)),
                default));

        Assert.Equal("ASSET_ARCHIVED", exception.Code);
    }

    [Fact]
    public async Task A_collaborator_cannot_create_a_reservation()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            world.CreateReservation.ExecuteAsync(
                tenant.Member,
                new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(3), Today.AddDays(5)),
                default));
    }

    [Fact]
    public async Task Cancelling_keeps_the_history_and_notifies_the_borrower_once()  // RES-04
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");
        var created = await world.CreateReservation.ExecuteAsync(
            tenant.Manager,
            new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(10), Today.AddDays(14)),
            default);

        var cancelled = await world.CancelReservation.ExecuteAsync(tenant.Manager, created.Id, default);
        var twice = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            world.CancelReservation.ExecuteAsync(tenant.Manager, created.Id, default));

        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
        Assert.Equal("RESERVATION_NOT_ACTIVE", twice.Code);
        var history = await world.ListReservations.ExecuteAsync(
            tenant.Manager,
            new ReservationFilter(ReservationStatusFilter.Cancelled, null, null),
            PageQuery.Create(null, null),
            default);
        Assert.Equal(1, history.Total);
        Assert.Contains(world.Store.Notifications, notification => notification.Kind == NotificationKind.ReservationCancelled);
    }

    [Fact]
    public async Task An_asset_with_an_upcoming_reservation_cannot_be_archived()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");
        await world.CreateReservation.ExecuteAsync(
            tenant.Manager,
            new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(10), Today.AddDays(14)),
            default);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            world.ArchiveAsset.ExecuteAsync(tenant.Manager, asset.Id, default));

        Assert.Equal("ASSET_HAS_RESERVATIONS", exception.Code);
    }

    [Fact]
    public async Task A_collaborator_only_sees_their_own_reservations()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var colleague = world.AddPerson(tenant.OrganizationId, AssetFlow.Domain.Identity.Role.Member);
        var first = world.AddAsset(tenant, "TAB-0001");
        var second = world.AddAsset(tenant, "PRJ-0001");
        await world.CreateReservation.ExecuteAsync(
            tenant.Manager,
            new CreateReservationUseCase.Command(first.Id, tenant.Member.UserId, Today.AddDays(10), Today.AddDays(12)),
            default);
        await world.CreateReservation.ExecuteAsync(
            tenant.Manager,
            new CreateReservationUseCase.Command(second.Id, colleague.UserId, Today.AddDays(10), Today.AddDays(12)),
            default);

        var mine = await world.ListMyReservations.ExecuteAsync(tenant.Member, ReservationStatusFilter.All, PageQuery.Create(null, null), default);

        Assert.Equal(1, mine.Total);
        Assert.Equal("TAB-0001", mine.Items.Single().AssetInventoryCode);
    }

    [Fact]
    public async Task Honouring_a_reservation_fulfils_it_and_notifies_the_borrower()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");
        var reservation = await world.CreateReservation.ExecuteAsync(
            tenant.Manager,
            new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today, Today.AddDays(4)),
            default);

        var loan = await world.LendAsset.ExecuteAsync(
            tenant.Manager,
            new LendAssetUseCase.Command(asset.Id, tenant.Member.UserId, TestWorld.Start.AddDays(4), reservation.Id),
            default);

        var fulfilled = await world.ListReservations.ExecuteAsync(
            tenant.Manager,
            new ReservationFilter(ReservationStatusFilter.Fulfilled, null, null),
            PageQuery.Create(null, null),
            default);
        Assert.Equal(loan.Id, fulfilled.Items.Single().FulfilledByLoanId);
        Assert.Contains(world.Store.Notifications, notification => notification.Kind == NotificationKind.LoanStarted);
    }

    [Fact]
    public async Task A_loan_cannot_cover_a_reservation_of_another_period()  // RES-05
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");
        await world.CreateReservation.ExecuteAsync(
            tenant.Manager,
            new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(5), Today.AddDays(9)),
            default);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            world.LendAsset.ExecuteAsync(
                tenant.Manager,
                new LendAssetUseCase.Command(asset.Id, tenant.Manager.UserId, TestWorld.Start.AddDays(7)),
                default));

        Assert.Equal("RESERVATION_CONFLICT", exception.Code);
    }

    [Fact]
    public async Task A_loan_due_before_the_reservation_starts_is_allowed()  // RES-05 : pas de chevauchement
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");
        await world.CreateReservation.ExecuteAsync(
            tenant.Manager,
            new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(5), Today.AddDays(9)),
            default);

        var loan = await world.LendAsset.ExecuteAsync(
            tenant.Manager,
            new LendAssetUseCase.Command(asset.Id, tenant.Manager.UserId, TestWorld.Start.AddDays(3)),
            default);

        Assert.Equal(LoanStatus.Active, loan.Status);
    }

    [Fact]
    public async Task A_loan_without_due_date_conflicts_with_any_future_reservation()  // RES-05
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");
        await world.CreateReservation.ExecuteAsync(
            tenant.Manager,
            new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today.AddDays(60), Today.AddDays(62)),
            default);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            world.LendAsset.ExecuteAsync(
                tenant.Manager,
                new LendAssetUseCase.Command(asset.Id, tenant.Manager.UserId, DueAt: null),
                default));

        Assert.Equal("RESERVATION_CONFLICT", exception.Code);
    }

    [Fact]
    public async Task A_reservation_can_only_be_honoured_for_its_borrower()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "TAB-0001");
        var reservation = await world.CreateReservation.ExecuteAsync(
            tenant.Manager,
            new CreateReservationUseCase.Command(asset.Id, tenant.Member.UserId, Today, Today.AddDays(4)),
            default);

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            world.LendAsset.ExecuteAsync(
                tenant.Manager,
                new LendAssetUseCase.Command(asset.Id, tenant.Manager.UserId, TestWorld.Start.AddDays(4), reservation.Id),
                default));

        Assert.Equal("RESERVATION_BORROWER_MISMATCH", exception.Code);
    }
}
