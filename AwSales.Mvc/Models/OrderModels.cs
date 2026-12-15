namespace AwSales.Mvc.Models;

public sealed class OrderSearchQuery
{
    public byte? Status { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }
    public string? CustomerName { get; set; }
    public int? SalesPersonId { get; set; }
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class OrderListItemDto
{
    public int SalesOrderId { get; init; }
    public string SalesOrderNumber { get; init; } = string.Empty;
    public DateTime OrderDate { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string? SalesPersonName { get; init; }
    public byte Status { get; init; }
    public string StatusText { get; init; } = string.Empty;
    public decimal TotalDue { get; init; }
}

public sealed class OrderSearchResultDto
{
    public IReadOnlyList<OrderListItemDto> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public string SortBy { get; init; } = "OrderDate";
    public string SortDir { get; init; } = "desc";
    public string? ValidationError { get; init; }
    public IReadOnlyList<SelectOptionItem> SalesPersons { get; init; } = [];
    public IReadOnlyList<SelectOptionItem> StatusOptions { get; init; } = [];
}

public sealed class OrderDetailDto
{
    public int SalesOrderId { get; init; }
    public string SalesOrderNumber { get; init; } = string.Empty;
    public DateTime OrderDate { get; init; }
    public DateTime DueDate { get; init; }
    public DateTime? ShipDate { get; init; }
    public byte Status { get; init; }
    public string StatusText { get; init; } = string.Empty;
    public int CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string AddressLine1 { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string PostalCode { get; init; } = string.Empty;
    public string ShipMethod { get; init; } = string.Empty;
    public decimal SubTotal { get; init; }
    public decimal TaxAmt { get; init; }
    public decimal Freight { get; init; }
    public decimal TotalDue { get; init; }
    public IReadOnlyList<OrderDetailLineDto> Lines { get; init; } = [];
}

public sealed class OrderDetailLineDto
{
    public int SalesOrderDetailId { get; init; }
    public int ProductId { get; init; }
    public string ProductNumber { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public short OrderQty { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal UnitPriceDiscount { get; init; }
    public decimal LineTotal { get; init; }
}

public sealed class NewOrderFormOptionsDto
{
    public IReadOnlyList<SelectOptionItem> Customers { get; init; } = [];
    public IReadOnlyList<SelectOptionItem> ShipMethods { get; init; } = [];
    public IReadOnlyList<SelectOptionItem> SpecialOffers { get; init; } = [];
    public int SelectedSpecialOfferId { get; init; }
    public IReadOnlyList<SelectOptionItem> Products { get; init; } = [];
}

public sealed class ProductOfferInfoDto
{
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int SpecialOfferId { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal DiscountPct { get; init; }
}

public sealed class CreateOrderRequest
{
    public int CustomerId { get; init; }
    public int ShipMethodId { get; init; }
    public IReadOnlyList<CartItemDto> Items { get; init; } = [];
}
