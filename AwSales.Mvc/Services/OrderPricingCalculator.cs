using AwSales.Mvc.Models;

namespace AwSales.Mvc.Services;

public static class OrderPricingCalculator
{
    public const decimal TaxRate = 0.05m;
    public const decimal FreeFreightThreshold = 1000m;
    public const decimal StandardFreight = 50m;

    public static decimal CalculateLineTotal(decimal unitPrice, decimal discount, short qty)
    {
        if (qty <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(qty), "數量必須是正整數");
        }

        return Math.Round(unitPrice * (1m - discount) * qty, 2);
    }

    public static decimal CalculateTax(decimal subTotal) => Math.Round(subTotal * TaxRate, 2);

    public static decimal CalculateFreight(decimal subTotal) =>
        subTotal == 0m ? 0m : (subTotal > FreeFreightThreshold ? 0m : StandardFreight);

    public static OrderPricingSummary CalculateSummary(decimal subTotal)
    {
        var tax = CalculateTax(subTotal);
        var freight = CalculateFreight(subTotal);
        var total = subTotal + tax + freight;
        return new OrderPricingSummary(subTotal, tax, freight, total);
    }

    public static OrderPricingSummary CalculateSummary(IEnumerable<CartItemDto> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var subTotal = items.Sum(i => i.LineTotal);
        return CalculateSummary(subTotal);
    }
}
