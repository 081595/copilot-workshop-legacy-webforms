using AwSales.Mvc.Services;
using Xunit;

namespace AwSales.Mvc.Tests.UnitTests;

public sealed class OrderStatusCatalogTests
{
    [Theory]
    [InlineData((byte)1, "處理中")]
    [InlineData((byte)2, "已核准")]
    [InlineData((byte)3, "延後")]
    [InlineData((byte)4, "已拒絕")]
    [InlineData((byte)5, "已出貨")]
    [InlineData((byte)6, "已取消")]
    public void GetStatusText_ValidStatuses_ReturnsChineseLabel(byte status, string expected)
    {
        Assert.Equal(expected, OrderStatusCatalog.GetStatusText(status));
        Assert.Equal(expected, OrderStatusCatalog.GetStatusText((int)status));
    }

    [Theory]
    [InlineData((byte)0)]
    [InlineData((byte)7)]
    [InlineData((byte)255)]
    public void GetStatusText_UnknownByteStatuses_ReturnsUnknown(byte status)
    {
        Assert.Equal("未知", OrderStatusCatalog.GetStatusText(status));
        Assert.Equal("未知", OrderStatusCatalog.GetStatusText((int)status));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(255)]
    public void GetStatusText_UnknownIntStatuses_ReturnsUnknown(int status)
    {
        Assert.Equal("未知", OrderStatusCatalog.GetStatusText(status));
    }

    [Theory]
    [InlineData((byte)1, true)]
    [InlineData((byte)2, true)]
    [InlineData((byte)3, true)]
    [InlineData((byte)4, true)]
    [InlineData((byte)5, true)]
    [InlineData((byte)6, true)]
    [InlineData((byte)0, false)]
    [InlineData((byte)7, false)]
    [InlineData((byte)255, false)]
    public void IsValidStatus_Byte_MatchesRangeOneToSix(byte status, bool expected)
    {
        Assert.Equal(expected, OrderStatusCatalog.IsValidStatus(status));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(6, true)]
    [InlineData(7, false)]
    [InlineData(255, false)]
    public void IsValidStatus_Int_MatchesRangeOneToSix(int status, bool expected)
    {
        Assert.Equal(expected, OrderStatusCatalog.IsValidStatus(status));
    }

    [Fact]
    public void GetStatusOptions_WithoutAll_ReturnsSixItemsInOrder()
    {
        var options = OrderStatusCatalog.GetStatusOptions(includeAll: false);

        Assert.Equal(6, options.Count);
        Assert.Equal("1", options[0].Value);
        Assert.Equal("處理中", options[0].Text);
        Assert.Equal("5", options[4].Value);
        Assert.Equal("已出貨", options[4].Text);
        Assert.Equal("6", options[5].Value);
        Assert.Equal("已取消", options[5].Text);
    }

    [Fact]
    public void GetStatusOptions_WithAll_PrependsAllOption()
    {
        var options = OrderStatusCatalog.GetStatusOptions(includeAll: true);

        Assert.Equal(7, options.Count);
        Assert.Equal(string.Empty, options[0].Value);
        Assert.Equal("(全部)", options[0].Text);
        Assert.Equal("1", options[1].Value);
        Assert.Equal("處理中", options[1].Text);
        Assert.Equal("6", options[6].Value);
        Assert.Equal("已取消", options[6].Text);
    }
}
