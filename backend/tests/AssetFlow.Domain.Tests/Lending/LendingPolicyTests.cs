using AssetFlow.Domain.Common;
using AssetFlow.Domain.Inventory;
using AssetFlow.Domain.Lending;

namespace AssetFlow.Domain.Tests.Lending;

public class LendingPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Available_asset_can_be_lent()
    {
        var asset = NewAsset();

        LendingPolicy.EnsureCanLend(asset, openLoan: null);
    }

    [Fact]
    public void Archived_asset_cannot_be_lent()  // CA-03
    {
        var asset = NewAsset();
        asset.Archive(isOnLoan: false, Now);

        var exception = Assert.Throws<BusinessRuleViolationException>(() => LendingPolicy.EnsureCanLend(asset, openLoan: null));

        Assert.Equal("ASSET_ARCHIVED", exception.Code);
    }

    [Fact]
    public void Asset_with_an_open_loan_cannot_be_lent_again()  // AS-02
    {
        var openLoan = Loan.Start(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, Now);

        var exception = Assert.Throws<BusinessRuleViolationException>(() => LendingPolicy.EnsureCanLend(NewAsset(), openLoan));

        Assert.Equal("ASSET_ALREADY_LOANED", exception.Code);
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
