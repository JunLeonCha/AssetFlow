using AssetFlow.Api.Tests.Support;
using AssetFlow.Domain.Lending;
using AssetFlow.Domain.Reservations;
using AssetFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AssetFlow.Api.Tests;

[Collection(PostgresCollection.Name)]
public class ReservationIntegrationTests(PostgresFixture postgres) : ApiIntegrationTestBase(postgres)
{
    [Fact]
    public async Task A_manager_reserves_an_asset_for_a_collaborator()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0001");

        var response = await CreateReservationAsync(workspace, asset.Id, workspace.MemberId, InDays(10), InDays(14));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var reservation = (await response.Content.ReadFromJsonAsync<ReservationResponse>())!;
        Assert.Equal("ACTIVE", reservation.Status);
        Assert.Equal("Member Test", reservation.BorrowerName);

        var mine = await workspace.Member.GetAsync("/api/v1/me/reservations");
        Assert.Equal(1, (await mine.Content.ReadFromJsonAsync<PageResponse<ReservationResponse>>())!.Total);
    }

    [Fact]
    public async Task Overlapping_reservations_of_one_asset_are_a_conflict()  // RES-02
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0001");
        await CreateReservationAsync(workspace, asset.Id, workspace.MemberId, InDays(10), InDays(14));

        var response = await CreateReservationAsync(workspace, asset.Id, workspace.MemberId, InDays(14), InDays(16));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("RESERVATION_CONFLICT", (await ReadErrorAsync(response)).Code);
    }

    [Fact]
    public async Task Simultaneous_overlapping_reservations_store_exactly_one()  // RES-02 : verrou et contrainte d'exclusion
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0002");

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            CreateReservationAsync(workspace, asset.Id, workspace.MemberId, InDays(20), InDays(22))));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        foreach (var response in responses.Where(response => response.StatusCode != HttpStatusCode.Created))
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("RESERVATION_CONFLICT", (await ReadErrorAsync(response)).Code);
        }
    }

    [Fact]
    public async Task The_database_refuses_overlapping_active_reservations_even_without_the_application_check()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0003");
        (await CreateReservationAsync(workspace, asset.Id, workspace.MemberId, InDays(30), InDays(32))).EnsureSuccessStatusCode();

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Reservations.Add(Reservation.Create(
            Guid.NewGuid(),
            workspace.OrganizationId,
            asset.Id,
            workspace.MemberId,
            workspace.ManagerId,
            ReservationPeriod.Create(InDays(31), InDays(33), InDays(0)),
            DateTimeOffset.UtcNow));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        var postgresError = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal("23P01", postgresError.SqlState);
        Assert.Equal("ex_reservations_asset_period", postgresError.ConstraintName);
    }

    [Fact]
    public async Task Cancelling_keeps_the_reservation_in_the_history()  // RES-04
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0004");
        var reservation = (await (await CreateReservationAsync(workspace, asset.Id, workspace.MemberId, InDays(10), InDays(12)))
            .Content.ReadFromJsonAsync<ReservationResponse>())!;

        var cancelled = await workspace.Manager.PostAsync($"/api/v1/reservations/{reservation.Id}/cancel");
        var twice = await workspace.Manager.PostAsync($"/api/v1/reservations/{reservation.Id}/cancel");
        var history = await workspace.Manager.GetAsync("/api/v1/reservations?status=CANCELLED");

        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);
        Assert.Equal("CANCELLED", (await cancelled.Content.ReadFromJsonAsync<ReservationResponse>())!.Status);
        Assert.Equal("RESERVATION_NOT_ACTIVE", (await ReadErrorAsync(twice)).Code);
        Assert.Equal(1, (await history.Content.ReadFromJsonAsync<PageResponse<ReservationResponse>>())!.Total);
    }

    [Fact]
    public async Task Honouring_a_reservation_lends_the_asset_and_marks_the_reservation_fulfilled()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0005");
        var reservation = (await (await CreateReservationAsync(workspace, asset.Id, workspace.MemberId, InDays(0), InDays(3)))
            .Content.ReadFromJsonAsync<ReservationResponse>())!;

        var lend = await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = asset.Id,
            borrowerId = workspace.MemberId,
            dueAt = DateTimeOffset.UtcNow.AddDays(3),
            reservationId = reservation.Id,
        });
        var fulfilled = await workspace.Manager.GetAsync("/api/v1/reservations?status=FULFILLED");

        Assert.Equal(HttpStatusCode.Created, lend.StatusCode);
        Assert.Equal(1, (await fulfilled.Content.ReadFromJsonAsync<PageResponse<ReservationResponse>>())!.Total);
    }

    [Fact]
    public async Task A_loan_that_would_cover_a_reservation_is_refused()  // RES-05
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0006");
        (await CreateReservationAsync(workspace, asset.Id, workspace.MemberId, InDays(5), InDays(9))).EnsureSuccessStatusCode();

        var response = await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = asset.Id,
            borrowerId = workspace.ManagerId,
            dueAt = DateTimeOffset.UtcNow.AddDays(7),
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("RESERVATION_CONFLICT", (await ReadErrorAsync(response)).Code);
    }

    [Fact]
    public async Task An_asset_with_an_upcoming_reservation_cannot_be_archived()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0007");
        (await CreateReservationAsync(workspace, asset.Id, workspace.MemberId, InDays(5), InDays(9))).EnsureSuccessStatusCode();

        var response = await workspace.Manager.PostAsync($"/api/v1/assets/{asset.Id}/archive");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("ASSET_HAS_RESERVATIONS", (await ReadErrorAsync(response)).Code);
    }

    [Fact]
    public async Task Collaborators_cannot_create_reservations()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0008");

        var response = await CreateReservationAsync(workspace.Member, asset.Id, workspace.MemberId, InDays(5), InDays(6));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static DateOnly InDays(int days) => DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(days));

    private static Task<HttpResponseMessage> CreateReservationAsync(Workspace workspace, Guid assetId, Guid borrowerId, DateOnly startsOn, DateOnly endsOn) =>
        CreateReservationAsync(workspace.Manager, assetId, borrowerId, startsOn, endsOn);

    private static Task<HttpResponseMessage> CreateReservationAsync(TestApi client, Guid assetId, Guid borrowerId, DateOnly startsOn, DateOnly endsOn) =>
        client.PostAsync("/api/v1/reservations", new { assetId, borrowerId, startsOn, endsOn });
}
