using System.Net;
using AssetFlow.Api.Tests.Support;

namespace AssetFlow.Api.Tests;

[Collection(PostgresCollection.Name)]
public class InventoryIntegrationTests(PostgresFixture postgres) : ApiIntegrationTestBase(postgres)
{
    [Fact]
    public async Task A_manager_registers_an_asset_that_starts_available()
    {
        var workspace = await CreateWorkspaceAsync();

        var response = await workspace.Manager.PostAsync("/api/v1/assets", new
        {
            inventoryCode = "pc-0001",
            name = "Ordinateur portable",
            category = "Informatique",
            serialNumber = "SN-1",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var asset = (await response.Content.ReadFromJsonAsync<AssetResponse>())!;
        Assert.Equal("PC-0001", asset.InventoryCode);
        Assert.Equal("AVAILABLE", asset.Status);
        Assert.Null(asset.CurrentLoan);
        Assert.Equal($"/api/v1/assets/{asset.Id}", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task A_duplicate_inventory_code_in_the_same_workspace_is_a_conflict()  // AS-07
    {
        var workspace = await CreateWorkspaceAsync();
        await CreateAssetAsync(workspace.Manager, "PC-0001");

        var response = await workspace.Manager.PostAsync("/api/v1/assets", new
        {
            inventoryCode = "PC-0001",
            name = "Autre",
            category = (string?)null,
            serialNumber = (string?)null,
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("INVENTORY_CODE_TAKEN", (await ReadErrorAsync(response)).Code);
    }

    [Fact]
    public async Task Invalid_input_is_reported_on_the_offending_field()
    {
        var workspace = await CreateWorkspaceAsync();

        var response = await workspace.Manager.PostAsync("/api/v1/assets", new
        {
            inventoryCode = "PC 0001",
            name = "Ordinateur",
            category = (string?)null,
            serialNumber = (string?)null,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await ReadErrorAsync(response);
        Assert.Equal("VALIDATION_ERROR", error.Code);
        Assert.Contains("inventoryCode", error.Fields!.Keys);
    }

    [Fact]
    public async Task A_collaborator_cannot_read_the_inventory()  // CA-04
    {
        var workspace = await CreateWorkspaceAsync();
        await CreateAssetAsync(workspace.Manager, "PC-0001");

        var response = await workspace.Member.GetAsync("/api/v1/assets");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("FORBIDDEN", (await ReadErrorAsync(response)).Code);
    }

    [Fact]
    public async Task The_catalogue_is_paginated_and_refuses_oversized_pages()
    {
        var workspace = await CreateWorkspaceAsync();
        for (var index = 1; index <= 3; index++)
        {
            await CreateAssetAsync(workspace.Manager, $"PC-000{index}");
        }

        var firstPage = await workspace.Manager.GetAsync("/api/v1/assets?page=1&pageSize=2");
        var oversized = await workspace.Manager.GetAsync("/api/v1/assets?pageSize=500");

        var page = (await firstPage.Content.ReadFromJsonAsync<PageResponse<AssetResponse>>())!;
        Assert.Equal(2, page.Items.Count);
        Assert.Equal(3, page.Total);
        Assert.Equal(HttpStatusCode.BadRequest, oversized.StatusCode);
        Assert.Contains("pageSize", (await ReadErrorAsync(oversized)).Fields!.Keys);
    }

    [Fact]
    public async Task Search_matches_the_name_of_the_current_holder()
    {
        var workspace = await CreateWorkspaceAsync();
        var loaned = await CreateAssetAsync(workspace.Manager, "PC-0001");
        await CreateAssetAsync(workspace.Manager, "PC-0002");
        await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = loaned.Id,
            borrowerId = workspace.MemberId,
            dueAt = (DateTimeOffset?)null,
        });

        var response = await workspace.Manager.GetAsync("/api/v1/assets?search=Member%20Test");

        var page = (await response.Content.ReadFromJsonAsync<PageResponse<AssetResponse>>())!;
        Assert.Equal(1, page.Total);
        Assert.Equal("PC-0001", page.Items.Single().InventoryCode);
    }

    [Fact]
    public async Task Search_treats_wildcard_characters_literally()
    {
        var workspace = await CreateWorkspaceAsync();
        await CreateAssetAsync(workspace.Manager, "PC-0001", name: "Ordinateur");

        var response = await workspace.Manager.GetAsync("/api/v1/assets?search=%25");

        var page = (await response.Content.ReadFromJsonAsync<PageResponse<AssetResponse>>())!;
        Assert.Equal(0, page.Total);
    }

    [Fact]
    public async Task An_archived_asset_is_listed_as_archived_and_cannot_be_lent()  // CA-03
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "ECH-0001");

        var archived = await workspace.Manager.PostAsync($"/api/v1/assets/{asset.Id}/archive");
        var lend = await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = asset.Id,
            borrowerId = workspace.MemberId,
            dueAt = (DateTimeOffset?)null,
        });
        var list = await workspace.Manager.GetAsync("/api/v1/assets?status=ARCHIVED");

        Assert.Equal(HttpStatusCode.OK, archived.StatusCode);
        Assert.Equal("ARCHIVED", (await archived.Content.ReadFromJsonAsync<AssetResponse>())!.Status);
        Assert.Equal("ASSET_ARCHIVED", (await ReadErrorAsync(lend)).Code);
        Assert.Equal(1, (await list.Content.ReadFromJsonAsync<PageResponse<AssetResponse>>())!.Total);
    }

    [Fact]
    public async Task An_asset_on_loan_cannot_be_archived()  // AS-03
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0001");
        await workspace.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = asset.Id,
            borrowerId = workspace.MemberId,
            dueAt = (DateTimeOffset?)null,
        });

        var response = await workspace.Manager.PostAsync($"/api/v1/assets/{asset.Id}/archive");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("ASSET_ON_LOAN", (await ReadErrorAsync(response)).Code);
    }

    [Fact]
    public async Task Metadata_can_be_partially_updated()
    {
        var workspace = await CreateWorkspaceAsync();
        var asset = await CreateAssetAsync(workspace.Manager, "PC-0001");

        var response = await workspace.Manager.PatchAsync($"/api/v1/assets/{asset.Id}", new
        {
            name = "Ordinateur portable 14 pouces",
            category = "",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<AssetResponse>())!;
        Assert.Equal("Ordinateur portable 14 pouces", updated.Name);
        Assert.Null(updated.Category);
        Assert.Equal("PC-0001", updated.InventoryCode);
    }
}
