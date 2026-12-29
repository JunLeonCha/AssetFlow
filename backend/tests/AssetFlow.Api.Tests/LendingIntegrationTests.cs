using System.Net;
using AssetFlow.Api.Tests.Support;
using AssetFlow.Domain.Lending;
using AssetFlow.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Api.Tests;

[Collection(PostgresCollection.Name)]
public class LendingIntegrationTests(PostgresFixture postgres) : ApiIntegrationTestBase(postgres)
{
    [Fact]
    public async Task A_manager_lends_an_asset_and_it_becomes_loaned()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0001");
        var due = DateTimeOffset.UtcNow.AddDays(7);

        var response = await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = asset.Id,
            borrowerId = workspace.MemberId,
            dueAt = due,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var loan = (await response.Content.ReadFromJsonAsync<LoanResponse>())!;
        Assert.Equal("ACTIVE", loan.Status);
        Assert.Equal("Member Test", loan.BorrowerName);
        Assert.Equal("LOANED", (await GetAssetAsync(workspace.Manager, asset.Id)).Status);
    }

    [Fact]
    public async Task A_second_loan_of_the_same_asset_is_a_conflict()  // AS-02
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0001");
        var body = new { assetId = asset.Id, borrowerId = workspace.MemberId, dueAt = (DateTimeOffset?)null };
        await workspace.Manager.PostAsync("/api/v1/loans", body);

        var response = await workspace.Manager.PostAsync("/api/v1/loans", body);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("ASSET_ALREADY_LOANED", (await ReadErrorAsync(response)).Code);
    }

    [Fact]
    public async Task Returning_a_loan_frees_the_asset_and_keeps_the_history()  // CA-02
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0001");
        var loan = await LendAsync(workspace, asset.Id);

        var returned = await workspace.Manager.PostAsync($"/api/v1/loans/{loan.Id}/return");

        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);
        Assert.Equal("RETURNED", (await returned.Content.ReadFromJsonAsync<LoanResponse>())!.Status);
        Assert.Equal("AVAILABLE", (await GetAssetAsync(workspace.Manager, asset.Id)).Status);

        var history = await workspace.Manager.GetAsync($"/api/v1/loans?assetId={asset.Id}");
        var page = (await history.Content.ReadFromJsonAsync<PageResponse<LoanResponse>>())!;
        Assert.Equal(1, page.Total);
        Assert.NotNull(page.Items.Single().ReturnedAt);
    }

    [Fact]
    public async Task Returning_twice_is_a_conflict()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0001");
        var loan = await LendAsync(workspace, asset.Id);
        await workspace.Manager.PostAsync($"/api/v1/loans/{loan.Id}/return");

        var response = await workspace.Manager.PostAsync($"/api/v1/loans/{loan.Id}/return");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("LOAN_ALREADY_RETURNED", (await ReadErrorAsync(response)).Code);
    }

    [Fact]
    public async Task A_collaborator_cannot_record_a_return()  // AS-04
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0001");
        var loan = await LendAsync(workspace, asset.Id);

        var response = await workspace.Member.PostAsync($"/api/v1/loans/{loan.Id}/return");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("ACTIVE", (await GetLoanAsync(workspace, loan.Id)).Status);
    }

    [Fact]
    public async Task A_due_date_before_the_loan_is_a_validation_error()  // AS-05
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0001");

        var response = await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = asset.Id,
            borrowerId = workspace.MemberId,
            dueAt = DateTimeOffset.UtcNow.AddDays(-1),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await ReadErrorAsync(response);
        Assert.Equal("VALIDATION_ERROR", error.Code);
        Assert.Equal("dueAt", error.Fields!.Keys.Single());
    }

    [Fact]
    public async Task A_collaborator_only_sees_their_own_loans()
    {
        var workspace = await CreateWorkspaceAsync();
        var first = await CreateAssetAsync(workspace.Manager, "PC-0001");
        var second = await CreateAssetAsync(workspace.Manager, "PC-0002");
        await LendAsync(workspace, first.Id);
        await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = second.Id,
            borrowerId = workspace.ManagerId,
            dueAt = (DateTimeOffset?)null,
        });

        var response = await workspace.Member.GetAsync("/api/v1/me/loans");

        var page = (await response.Content.ReadFromJsonAsync<PageResponse<LoanResponse>>())!;
        Assert.Equal(1, page.Total);
        Assert.Equal("PC-0001", page.Items.Single().AssetInventoryCode);
    }

    [Fact]
    public async Task Overdue_loans_are_computed_at_read_time()  // AS-06
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "CAM-0001");
        await InsertLoanAsync(workspace, asset.Id, checkedOutAt: DateTimeOffset.UtcNow.AddDays(-10), dueAt: DateTimeOffset.UtcNow.AddDays(-5));

        var overdue = await workspace.Manager.GetAsync("/api/v1/loans?status=OVERDUE");
        var page = (await overdue.Content.ReadFromJsonAsync<PageResponse<LoanResponse>>())!;
        var flagged = await GetAssetAsync(workspace.Manager, asset.Id);

        Assert.Equal(1, page.Total);
        Assert.Equal("OVERDUE", page.Items.Single().Status);
        Assert.True(flagged.CurrentLoan!.IsOverdue);
    }

    private async Task<LoanResponse> LendAsync(Workspace workspace, Guid assetId)
    {
        var response = await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId,
            borrowerId = workspace.MemberId,
            dueAt = DateTimeOffset.UtcNow.AddDays(7),
        });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<LoanResponse>())!;
    }

    private async Task<LoanResponse> GetLoanAsync(Workspace workspace, Guid loanId)
    {
        var response = await workspace.Manager.GetAsync($"/api/v1/loans?borrowerId={workspace.MemberId}");
        response.EnsureSuccessStatusCode();
        var page = (await response.Content.ReadFromJsonAsync<PageResponse<LoanResponse>>())!;

        return page.Items.Single(loan => loan.Id == loanId);
    }

    /// <summary>Insère directement un emprunt daté dans le passé, pour tester le retard sans manipuler l'horloge.</summary>
    private async Task InsertLoanAsync(Workspace workspace, Guid assetId, DateTimeOffset checkedOutAt, DateTimeOffset dueAt)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Loans.Add(Loan.Start(
            Guid.NewGuid(),
            workspace.OrganizationId,
            assetId,
            workspace.MemberId,
            workspace.ManagerId,
            dueAt,
            checkedOutAt));
        await db.SaveChangesAsync();
    }
}
