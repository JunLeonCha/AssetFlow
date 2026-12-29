using AssetFlow.Application.Common.Paging;
using AssetFlow.Domain.Common;

namespace AssetFlow.Application.Tests.Common;

public class PageQueryTests
{
    [Fact]
    public void Defaults_are_page_one_with_twenty_items()
    {
        var page = PageQuery.Create(null, null);

        Assert.Equal(1, page.Page);
        Assert.Equal(20, page.PageSize);
        Assert.Equal(0, page.Skip);
    }

    [Fact]
    public void Skip_follows_the_page_number()
    {
        Assert.Equal(40, PageQuery.Create(3, 20).Skip);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Out_of_range_values_are_validation_errors(int page, int size)
    {
        Assert.Throws<InvalidValueException>(() => PageQuery.Create(page, size));
    }

    [Fact]
    public void Page_size_is_capped_at_one_hundred()
    {
        Assert.Equal(100, PageQuery.Create(1, 100).PageSize);
    }
}
