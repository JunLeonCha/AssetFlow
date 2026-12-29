using AssetFlow.Api.Tests.Support;
using AssetFlow.Application.Notifications.UseCases;
using AssetFlow.Domain.Lending;
using AssetFlow.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Api.Tests;

[Collection(PostgresCollection.Name)]
public class NotificationAndLabelIntegrationTests(PostgresFixture postgres) : ApiIntegrationTestBase(postgres)
{
    [Fact]
    public async Task A_collaborator_is_notified_of_a_reservation_and_can_mark_it_read()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0101");
        await workspace.Manager.PostAsync("/api/v1/reservations", new
        {
            assetId = asset.Id,
            borrowerId = workspace.MemberId,
            startsOn = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(10)),
            endsOn = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(12)),
        });

        var count = (await (await workspace.Member.GetAsync("/api/v1/me/notifications/unread-count"))
            .Content.ReadFromJsonAsync<UnreadCountResponse>())!.Count;
        var unread = (await (await workspace.Member.GetAsync("/api/v1/me/notifications?unread=true"))
            .Content.ReadFromJsonAsync<PageResponse<NotificationResponse>>())!;
        var read = await workspace.Member.PostAsync($"/api/v1/me/notifications/{unread.Items.Single().Id}/read");
        var countAfter = (await (await workspace.Member.GetAsync("/api/v1/me/notifications/unread-count"))
            .Content.ReadFromJsonAsync<UnreadCountResponse>())!.Count;

        Assert.Equal(1, count);
        Assert.Equal("RESERVATION_CREATED", unread.Items.Single().Kind);
        Assert.Equal(HttpStatusCode.NoContent, read.StatusCode);
        Assert.Equal(0, countAfter);
    }

    [Fact]
    public async Task Each_user_only_reads_their_own_notifications()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0102");
        await workspace.Manager.PostAsync("/api/v1/reservations", new
        {
            assetId = asset.Id,
            borrowerId = workspace.MemberId,
            startsOn = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(10)),
            endsOn = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(12)),
        });
        var memberNotification = (await (await workspace.Member.GetAsync("/api/v1/me/notifications"))
            .Content.ReadFromJsonAsync<PageResponse<NotificationResponse>>())!.Items.Single();

        var managerCount = (await (await workspace.Manager.GetAsync("/api/v1/me/notifications/unread-count"))
            .Content.ReadFromJsonAsync<UnreadCountResponse>())!.Count;
        var foreignRead = await workspace.Manager.PostAsync($"/api/v1/me/notifications/{memberNotification.Id}/read");

        Assert.Equal(0, managerCount);
        Assert.Equal(HttpStatusCode.NotFound, foreignRead.StatusCode);
    }

    [Fact]
    public async Task Read_all_clears_the_unread_count()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "TAB-0103");
        for (var index = 0; index < 2; index++)
        {
            var from = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(20 + index * 10));
            await workspace.Manager.PostAsync("/api/v1/reservations", new { assetId = asset.Id, borrowerId = workspace.MemberId, startsOn = from, endsOn = from.AddDays(1) });
        }

        var before = (await (await workspace.Member.GetAsync("/api/v1/me/notifications/unread-count"))
            .Content.ReadFromJsonAsync<UnreadCountResponse>())!.Count;
        await workspace.Member.PostAsync("/api/v1/me/notifications/read-all");
        var after = (await (await workspace.Member.GetAsync("/api/v1/me/notifications/unread-count"))
            .Content.ReadFromJsonAsync<UnreadCountResponse>())!.Count;

        Assert.Equal(2, before);
        Assert.Equal(0, after);
    }

    [Fact]
    public async Task Overdue_loans_generate_one_notification_per_recipient_however_often_the_job_runs()  // idempotence
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "CAM-0101");
        await InsertLoanAsync(workspace, asset.Id, checkedOutAt: DateTimeOffset.UtcNow.AddDays(-10), dueAt: DateTimeOffset.UtcNow.AddDays(-5));

        using var scope = Factory.Services.CreateScope();
        var generate = scope.ServiceProvider.GetRequiredService<GenerateDueNotificationsUseCase>();
        await generate.ExecuteAsync(default);
        await generate.ExecuteAsync(default);

        var borrower = (await (await workspace.Member.GetAsync("/api/v1/me/notifications"))
            .Content.ReadFromJsonAsync<PageResponse<NotificationResponse>>())!;
        var manager = (await (await workspace.Manager.GetAsync("/api/v1/me/notifications"))
            .Content.ReadFromJsonAsync<PageResponse<NotificationResponse>>())!;

        Assert.Equal(1, borrower.Items.Count(notification => notification.Kind == "LOAN_OVERDUE"));
        Assert.Equal(1, manager.Items.Count(notification => notification.Kind == "LOAN_OVERDUE"));
    }

    [Fact]
    public async Task Managers_get_the_qr_code_of_an_asset_as_svg()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0201");

        var response = await workspace.Manager.GetAsync($"/api/v1/assets/{asset.Id}/qr.svg");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/svg+xml", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<svg", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Collaborators_cannot_get_asset_labels()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0202");

        var response = await workspace.Member.GetAsync($"/api/v1/assets/{asset.Id}/qr.svg");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task InsertLoanAsync(Workspace workspace, Guid assetId, DateTimeOffset checkedOutAt, DateTimeOffset dueAt)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Loans.Add(Loan.Start(Guid.NewGuid(), workspace.OrganizationId, assetId, workspace.MemberId, workspace.ManagerId, dueAt, checkedOutAt));
        await db.SaveChangesAsync();
    }
}
