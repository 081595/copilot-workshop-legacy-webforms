using AwSales.Mvc.Models;
using AwSales.Mvc.Services;
using Xunit;

namespace AwSales.Mvc.Tests.UnitTests;

public sealed class OrderPricingCalculatorTests
{
    [Theory]
    [InlineData(100.00, 0.00, 1, 100.00)]
    [InlineData(100.00, 0.00, 3, 300.00)]
    [InlineData(200.00, 0.10, 2, 360.00)]
    [InlineData(33.33, 0.15, 3, 84.99)]
    [InlineData(99.99, 0.10, 1, 89.99)]
    [InlineData(10.005, 0.00, 1, 10.00)]
    [InlineData(10.015, 0.00, 1, 10.02)]
    public void CalculateLineTotal_RoundsDiscountedAmountToTwoDecimals(
        decimal unitPrice,
        decimal discount,
        short qty,
        decimal expected)
    {
        var actual = OrderPricingCalculator.CalculateLineTotal(unitPrice, discount, qty);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(short.MinValue)]
    public void CalculateLineTotal_NonPositiveQty_ThrowsArgumentOutOfRangeException(short qty)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(
            () => OrderPricingCalculator.CalculateLineTotal(100m, 0m, qty));

        Assert.Equal("qty", ex.ParamName);
        Assert.Contains("數量必須是正整數", ex.Message);
    }

    [Theory]
    [InlineData(0.00, 0.00)]
    [InlineData(100.00, 5.00)]
    [InlineData(333.33, 16.67)]
    [InlineData(10.10, 0.50)]
    [InlineData(10.30, 0.52)]
    [InlineData(1234.56, 61.73)]
    public void CalculateTax_ReturnsFivePercentRoundedToTwoDecimals(decimal subTotal, decimal expectedTax)
    {
        var actual = OrderPricingCalculator.CalculateTax(subTotal);

        Assert.Equal(expectedTax, actual);
    }

    [Theory]
    [InlineData(0.00, 0.00)]
    [InlineData(0.01, 50.00)]
    [InlineData(500.00, 50.00)]
    [InlineData(1000.00, 50.00)]
    [InlineData(1000.01, 0.00)]
    [InlineData(1500.00, 0.00)]
    public void CalculateFreight_AppliesBoundaryRules(decimal subTotal, decimal expectedFreight)
    {
        var actual = OrderPricingCalculator.CalculateFreight(subTotal);

        Assert.Equal(expectedFreight, actual);
    }

    [Fact]
    public void CalculateSummary_EmptyCart_ReturnsAllZeros()
    {
        var summary = OrderPricingCalculator.CalculateSummary(Array.Empty<CartItemDto>());

        Assert.Equal(0m, summary.SubTotal);
        Assert.Equal(0m, summary.Tax);
        Assert.Equal(0m, summary.Freight);
        Assert.Equal(0m, summary.Total);
    }

    [Fact]
    public void CalculateSummary_MultipleItemsAtThreshold_IncludesStandardFreight()
    {
        var items = new[]
        {
            new CartItemDto { ProductId = 1, Qty = 2, UnitPrice = 250m, Discount = 0m, LineTotal = 500m },
            new CartItemDto { ProductId = 2, Qty = 1, UnitPrice = 500m, Discount = 0m, LineTotal = 500m }
        };

        var summary = OrderPricingCalculator.CalculateSummary(items);

        Assert.Equal(1000m, summary.SubTotal);
        Assert.Equal(50m, summary.Tax);
        Assert.Equal(50m, summary.Freight);
        Assert.Equal(1100m, summary.Total);
    }

    [Fact]
    public void CalculateSummary_MultipleItemsAboveThreshold_HasFreeFreight()
    {
        var items = new[]
        {
            new CartItemDto { ProductId = 1, Qty = 1, UnitPrice = 600m, Discount = 0m, LineTotal = 600.00m },
            new CartItemDto { ProductId = 2, Qty = 1, UnitPrice = 600.50m, Discount = 0m, LineTotal = 600.50m }
        };

        var summary = OrderPricingCalculator.CalculateSummary(items);

        Assert.Equal(1200.50m, summary.SubTotal);
        Assert.Equal(60.02m, summary.Tax);
        Assert.Equal(0m, summary.Freight);
        Assert.Equal(1260.52m, summary.Total);
    }

    [Fact]
    public void CalculateSummary_NullItems_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => OrderPricingCalculator.CalculateSummary((IEnumerable<CartItemDto>)null!));
    }
}
