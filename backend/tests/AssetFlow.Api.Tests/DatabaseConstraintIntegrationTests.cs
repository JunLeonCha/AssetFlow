using AssetFlow.Api.Tests.Support;
using AssetFlow.Domain.Lending;
using AssetFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AssetFlow.Api.Tests;

/// <summary>
/// Filet de sécurité final : la base refuse ce que le code applicatif ne doit jamais laisser passer,
/// même si la règle métier était contournée (écriture directe, autre instance de l'API, bug futur).
/// </summary>
[Collection(PostgresCollection.Name)]
public class DatabaseConstraintIntegrationTests(PostgresFixture postgres) : ApiIntegrationTestBase(postgres)
{
    [Fact]
    public async Task The_partial_unique_index_refuses_a_second_open_loan_for_one_asset()  // AS-02
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0001");
        var first = await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = asset.Id,
            borrowerId = workspace.MemberId,
            dueAt = (DateTimeOffset?)null,
        });
        first.EnsureSuccessStatusCode();

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Loans.Add(Loan.Start(
            Guid.NewGuid(),
            workspace.OrganizationId,
            asset.Id,
            workspace.MemberId,
            workspace.ManagerId,
            dueAt: null,
            DateTimeOffset.UtcNow));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        var postgresError = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal("one_open_loan_per_asset", postgresError.ConstraintName);
    }

    [Fact]
    public async Task A_returned_loan_does_not_block_a_new_loan_on_the_same_asset()  // CA-02 : l'historique ne bloque rien
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0001");
        var first = (await (await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = asset.Id,
            borrowerId = workspace.MemberId,
            dueAt = (DateTimeOffset?)null,
        })).Content.ReadFromJsonAsync<LoanResponse>())!;
        await workspace.Manager.PostAsync($"/api/v1/loans/{first.Id}/return");

        var second = await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = asset.Id,
            borrowerId = workspace.MemberId,
            dueAt = (DateTimeOffset?)null,
        });

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
    }
}
