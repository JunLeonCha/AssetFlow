using System.Net;
using AssetFlow.Api.Tests.Support;

namespace AssetFlow.Api.Tests;

/// <summary>
/// Requêtes simultanées sur PostgreSQL réel. Ces tests valident les verrous FOR UPDATE et l'index unique partiel,
/// pas seulement la logique métier.
/// </summary>
[Collection(PostgresCollection.Name)]
public class ConcurrencyIntegrationTests(PostgresFixture postgres) : ApiIntegrationTestBase(postgres)
{
    [Fact]
    public async Task Ten_simultaneous_loans_of_one_asset_create_exactly_one_loan()  // CA-01
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "CONC-0001");

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            workspace.Manager.PostAsync("/api/v1/loans", new
            {
                assetId = asset.Id,
                borrowerId = workspace.MemberId,
                dueAt = (DateTimeOffset?)null,
            })));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);

        var losers = responses.Where(response => response.StatusCode != HttpStatusCode.Created).ToList();
        Assert.Equal(9, losers.Count);
        foreach (var response in losers)
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("ASSET_ALREADY_LOANED", (await ReadErrorAsync(response)).Code);
        }

        Assert.Equal("LOANED", (await GetAssetAsync(workspace.Manager, asset.Id)).Status);
    }

    [Fact]
    public async Task Archiving_and_lending_the_same_asset_at_once_leaves_a_consistent_state()  // AS-03 / AS-02
    {
        var workspace = await CreateWorkspaceAsync();

        for (var round = 0; round < 5; round++)
        {
            var asset = await CreateAssetAsync(workspace.Manager, $"RACE-{round:D4}");

            var lend = workspace.Manager.PostAsync("/api/v1/loans", new
            {
                assetId = asset.Id,
                borrowerId = workspace.MemberId,
                dueAt = (DateTimeOffset?)null,
            });
            var archive = workspace.Manager.PostAsync($"/api/v1/assets/{asset.Id}/archive");
            var (lendResponse, archiveResponse) = (await lend, await archive);

            // Exactement une des deux opérations gagne : l'autre voit l'état commis par la première.
            Assert.True(lendResponse.IsSuccessStatusCode ^ archiveResponse.IsSuccessStatusCode, $"round {round}");

            var current = await GetAssetAsync(workspace.Manager, asset.Id);
            if (lendResponse.IsSuccessStatusCode)
            {
                Assert.Equal("LOANED", current.Status);
                Assert.Equal("ASSET_ON_LOAN", (await ReadErrorAsync(archiveResponse)).Code);
            }
            else
            {
                Assert.Equal("ARCHIVED", current.Status);
                Assert.Equal("ASSET_ARCHIVED", (await ReadErrorAsync(lendResponse)).Code);
            }
        }
    }

    [Fact]
    public async Task Simultaneous_returns_of_one_loan_close_it_only_once()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "RET-0001");
        var lend = await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = asset.Id,
            borrowerId = workspace.MemberId,
            dueAt = (DateTimeOffset?)null,
        });
        var loanId = (await lend.Content.ReadFromJsonAsync<LoanResponse>())!.Id;

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            workspace.Manager.PostAsync($"/api/v1/loans/{loanId}/return")));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        foreach (var response in responses.Where(response => response.StatusCode != HttpStatusCode.OK))
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("LOAN_ALREADY_RETURNED", (await ReadErrorAsync(response)).Code);
        }
    }

    [Fact]
    public async Task Simultaneous_creations_with_one_inventory_code_store_exactly_one_asset()  // AS-07
    {
        var workspace = await CreateWorkspaceAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            workspace.Manager.PostAsync("/api/v1/assets", new
            {
                inventoryCode = "DUP-0001",
                name = "Doublon",
                category = (string?)null,
                serialNumber = (string?)null,
            })));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        foreach (var response in responses.Where(response => response.StatusCode != HttpStatusCode.Created))
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("INVENTORY_CODE_TAKEN", (await ReadErrorAsync(response)).Code);
        }
    }
}
