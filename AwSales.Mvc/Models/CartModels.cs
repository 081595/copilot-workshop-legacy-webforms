namespace AwSales.Mvc.Models;

public sealed class CartItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int SpecialOfferId { get; set; }
    public short Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public decimal LineTotal { get; set; }
}

public sealed record OrderPricingSummary(
    decimal SubTotal,
    decimal Tax,
    decimal Freight,
    decimal Total);
