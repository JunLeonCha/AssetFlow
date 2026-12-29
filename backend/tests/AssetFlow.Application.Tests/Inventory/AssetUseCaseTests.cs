using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Inventory.Dtos;
using AssetFlow.Application.Inventory.UseCases;
using AssetFlow.Application.Tests.Support;
using AssetFlow.Domain.Common;
using AssetFlow.Domain.Inventory;

namespace AssetFlow.Application.Tests.Inventory;

public class AssetUseCaseTests
{
    [Fact]
    public async Task A_manager_registers_an_asset_with_a_normalized_code()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");

        var asset = await world.CreateAsset.ExecuteAsync(
            tenant.Manager,
            new CreateAssetUseCase.Command(" pc-0001 ", "Ordinateur portable", "Informatique", ""),
            default);

        Assert.Equal("PC-0001", asset.InventoryCode);
        Assert.Equal(AssetStatus.Available, asset.Status);
        Assert.Null(asset.SerialNumber);
    }

    [Fact]
    public async Task A_collaborator_cannot_register_or_read_the_inventory()  // CA-04
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");

        await Assert.ThrowsAsync<ForbiddenException>(() => world.CreateAsset.ExecuteAsync(
            tenant.Member,
            new CreateAssetUseCase.Command("PC-0001", "Ordinateur", null, null),
            default));
        await Assert.ThrowsAsync<ForbiddenException>(() => world.ListAssets.ExecuteAsync(tenant.Member, Filter(), Page(), default));
    }

    [Fact]
    public async Task Inventory_codes_are_unique_within_a_workspace_only()  // AS-07
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var other = world.AddTenant("Autre atelier");
        var command = new CreateAssetUseCase.Command("PC-0001", "Ordinateur", null, null);
        await world.CreateAsset.ExecuteAsync(tenant.Manager, command, default);

        var duplicate = await Assert.ThrowsAsync<ConflictException>(() =>
            world.CreateAsset.ExecuteAsync(tenant.Manager, command, default));
        var otherWorkspace = await world.CreateAsset.ExecuteAsync(other.Manager, command, default);

        Assert.Equal("INVENTORY_CODE_TAKEN", duplicate.Code);
        Assert.Equal("PC-0001", otherWorkspace.InventoryCode);
    }

    [Fact]
    public async Task Updating_to_a_code_already_used_is_refused_but_keeping_the_same_code_is_fine()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        await world.CreateAsset.ExecuteAsync(tenant.Manager, new("PC-0001", "Ordinateur", null, null), default);
        var second = await world.CreateAsset.ExecuteAsync(tenant.Manager, new("PC-0002", "Écran", null, null), default);

        var conflict = await Assert.ThrowsAsync<ConflictException>(() =>
            world.UpdateAsset.ExecuteAsync(tenant.Manager, second.Id, new(" pc-0001", null, null, null), default));
        var unchanged = await world.UpdateAsset.ExecuteAsync(tenant.Manager, second.Id, new("PC-0002", "Écran 27", null, null), default);

        Assert.Equal("INVENTORY_CODE_TAKEN", conflict.Code);
        Assert.Equal("Écran 27", unchanged.Name);
    }

    [Fact]
    public async Task A_partial_update_keeps_the_fields_that_were_not_sent()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var created = await world.CreateAsset.ExecuteAsync(
            tenant.Manager,
            new("PC-0001", "Ordinateur", "Informatique", "SN-1"),
            default);

        var updated = await world.UpdateAsset.ExecuteAsync(
            tenant.Manager,
            created.Id,
            new(null, "Ordinateur portable", "", null),
            default);

        Assert.Equal("Ordinateur portable", updated.Name);
        Assert.Null(updated.Category);
        Assert.Equal("SN-1", updated.SerialNumber);
    }

    [Fact]
    public async Task An_asset_on_loan_cannot_be_archived()  // AS-03
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "PC-0001");
        world.AddLoan(tenant, asset, tenant.Member.UserId, dueAt: null);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            world.ArchiveAsset.ExecuteAsync(tenant.Manager, asset.Id, default));

        Assert.Equal("ASSET_ON_LOAN", exception.Code);
    }

    [Fact]
    public async Task An_available_asset_is_archived_and_cannot_be_archived_twice()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var asset = world.AddAsset(tenant, "PC-0001");

        var archived = await world.ArchiveAsset.ExecuteAsync(tenant.Manager, asset.Id, default);
        var twice = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            world.ArchiveAsset.ExecuteAsync(tenant.Manager, asset.Id, default));

        Assert.Equal(AssetStatus.Archived, archived.Status);
        Assert.Equal("ASSET_ALREADY_ARCHIVED", twice.Code);
    }

    [Fact]
    public async Task An_asset_from_another_workspace_is_not_found()  // CA-04 / 404 hors tenant
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var other = world.AddTenant("Autre atelier");
        var foreignAsset = world.AddAsset(other, "PC-9999");

        await Assert.ThrowsAsync<NotFoundException>(() => world.GetAsset.ExecuteAsync(tenant.Manager, foreignAsset.Id, default));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            world.ArchiveAsset.ExecuteAsync(tenant.Manager, foreignAsset.Id, default));
    }

    [Fact]
    public async Task The_catalogue_can_be_filtered_by_status()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        world.AddAsset(tenant, "PC-0001");
        world.AddAsset(tenant, "PC-0002", archived: true);

        var archived = await world.ListAssets.ExecuteAsync(
            tenant.Manager,
            new AssetListFilter(null, AssetStatus.Archived, null),
            Page(),
            default);

        Assert.Equal(1, archived.Total);
        Assert.Equal("PC-0002", archived.Items.Single().InventoryCode);
    }

    private static AssetListFilter Filter() => new(null, null, null);

    private static PageQuery Page() => PageQuery.Create(null, null);
}
