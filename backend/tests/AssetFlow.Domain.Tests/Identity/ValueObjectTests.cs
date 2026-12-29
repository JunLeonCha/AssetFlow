using AssetFlow.Domain.Common;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Inventory;

namespace AssetFlow.Domain.Tests.Identity;

public class ValueObjectTests
{
    [Fact]
    public void Email_is_trimmed_and_lowercased()
    {
        Assert.Equal("alice@demo.test", Email.Create("  Alice@Demo.TEST ").Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("pas-une-adresse")]
    [InlineData("a b@demo.test")]
    public void Email_rejects_invalid_addresses(string raw)
    {
        var exception = Assert.Throws<InvalidValueException>(() => Email.Create(raw));

        Assert.Equal("email", exception.Field);
    }

    [Fact]
    public void Inventory_code_is_uppercased_and_restricted_to_safe_characters()
    {
        Assert.Equal("PC-0001.A_B", InventoryCode.Create(" pc-0001.a_b ").Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("PC 0001")]
    [InlineData("-PC")]
    [InlineData("PC/0001")]
    public void Inventory_code_rejects_unsafe_values(string raw)
    {
        var exception = Assert.Throws<InvalidValueException>(() => InventoryCode.Create(raw));

        Assert.Equal("inventoryCode", exception.Field);
    }

    [Fact]
    public void Inventory_code_is_limited_to_64_characters()
    {
        Assert.Equal(64, InventoryCode.Create(new string('A', 64)).Value.Length);
        Assert.Throws<InvalidValueException>(() => InventoryCode.Create(new string('A', 65)));
    }

    [Fact]
    public void Display_name_is_required()
    {
        var exception = Assert.Throws<InvalidValueException>(() => DisplayName.Create("   "));

        Assert.Equal("displayName", exception.Field);
    }

    [Fact]
    public void Blank_category_and_serial_number_are_absent()
    {
        Assert.Null(AssetCategory.Create("  "));
        Assert.Null(SerialNumber.Create(null));
        Assert.Equal("LX-14", SerialNumber.Create(" LX-14 ")!.Value);
    }

    [Fact]
    public void Asset_name_is_limited_to_160_characters()
    {
        Assert.Throws<InvalidValueException>(() => AssetName.Create(new string('n', 161)));
    }

    [Fact]
    public void Password_must_have_at_least_12_characters()
    {
        var exception = Assert.Throws<InvalidValueException>(() => PasswordPolicy.Ensure("court-1234"));

        Assert.Equal("password", exception.Field);
    }

    [Fact]
    public void Password_of_12_characters_is_accepted()
    {
        PasswordPolicy.Ensure("douze-chars!");
    }

    [Fact]
    public void Password_cannot_be_only_whitespace()
    {
        Assert.Throws<InvalidValueException>(() => PasswordPolicy.Ensure(new string(' ', 12)));
    }

    [Fact]
    public void Password_is_limited_to_128_characters()
    {
        Assert.Throws<InvalidValueException>(() => PasswordPolicy.Ensure(new string('x', 129)));
    }
}
