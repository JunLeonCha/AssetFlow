using AssetFlow.Domain.Common;
using AssetFlow.Domain.Inventory;

namespace AssetFlow.Domain.Tests.Inventory;

public class AssetTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Register_normalizes_the_inventory_code_and_drops_blank_optional_fields()
    {
        var asset = Asset.Register(
            Guid.NewGuid(),
            Guid.NewGuid(),
            InventoryCode.Create("  pc-0001 "),
            AssetName.Create("Ordinateur"),
            AssetCategory.Create("  Informatique "),
            SerialNumber.Create("   "),
            Now);

        Assert.Equal("PC-0001", asset.InventoryCode.Value);
        Assert.Equal("Informatique", asset.Category?.Value);
        Assert.Null(asset.SerialNumber);
        Assert.Equal(AssetStatus.Available, asset.StatusWith(isOnLoan: false));
    }

    [Fact]
    public void Archive_is_refused_while_the_asset_is_on_loan()  // AS-03
    {
        var asset = NewAsset();

        var exception = Assert.Throws<BusinessRuleViolationException>(() => asset.Archive(isOnLoan: true, Now));

        Assert.Equal("ASSET_ON_LOAN", exception.Code);
        Assert.False(asset.IsArchived);
    }

    [Fact]
    public void Archive_records_the_date_and_marks_the_asset_archived()
    {
        var asset = NewAsset();

        asset.Archive(isOnLoan: false, Now.AddDays(1));

        Assert.True(asset.IsArchived);
        Assert.Equal(Now.AddDays(1), asset.ArchivedAt);
        Assert.Equal(AssetStatus.Archived, asset.StatusWith(isOnLoan: false));
    }

    [Fact]
    public void Archiving_twice_is_a_business_rule_violation()
    {
        var asset = NewAsset();
        asset.Archive(isOnLoan: false, Now);

        var exception = Assert.Throws<BusinessRuleViolationException>(() => asset.Archive(isOnLoan: false, Now));

        Assert.Equal("ASSET_ALREADY_ARCHIVED", exception.Code);
    }

    [Theory]
    [InlineData(false, AssetStatus.Available)]
    [InlineData(true, AssetStatus.Loaned)]
    public void Status_is_derived_from_the_loan_state(bool isOnLoan, AssetStatus expected)
    {
        Assert.Equal(expected, NewAsset().StatusWith(isOnLoan));
    }

    [Fact]
    public void Change_details_can_correct_an_archived_asset()
    {
        var asset = NewAsset();
        asset.Archive(isOnLoan: false, Now);

        asset.ChangeDetails(InventoryCode.Create("PC-0002"), AssetName.Create("Portable"), null, null);

        Assert.Equal("PC-0002", asset.InventoryCode.Value);
        Assert.True(asset.IsArchived);
    }

    private static Asset NewAsset() => Asset.Register(
        Guid.NewGuid(),
        Guid.NewGuid(),
        InventoryCode.Create("PC-0001"),
        AssetName.Create("Ordinateur portable"),
        category: null,
        serialNumber: null,
        Now);
}
