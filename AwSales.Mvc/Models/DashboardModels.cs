namespace AwSales.Mvc.Models;

public sealed class DashboardSummaryDto
{
    public int TotalOrderCount { get; init; }
    public int OpenOrderCount { get; init; }
    public DateTime? LastOrderDate { get; init; }
    public IReadOnlyList<RecentOrderItemDto> RecentOrders { get; init; } = [];
}

public sealed class RecentOrderItemDto
{
    public int SalesOrderId { get; init; }
    public string SalesOrderNumber { get; init; } = string.Empty;
    public DateTime OrderDate { get; init; }
    public byte Status { get; init; }
    public string StatusText { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public decimal TotalDue { get; init; }
}
