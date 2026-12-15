using System.Net;
using System.Text.RegularExpressions;
using AwSales.Mvc.Models;
using AwSales.Mvc.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AwSales.Mvc.Tests.WebTests;

public sealed class OfflineWebApplicationFactory : WebApplicationFactory<Program>
{
    public FakeOrderService OrderService { get; } = new();
    public FakeCustomerService CustomerService { get; } = new();
    public FakeSalesReportService SalesReportService { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IOrderService>();
            services.RemoveAll<ICustomerService>();
            services.RemoveAll<ISalesReportService>();

            services.AddSingleton<IOrderService>(OrderService);
            services.AddSingleton<ICustomerService>(CustomerService);
            services.AddSingleton<ISalesReportService>(SalesReportService);
        });
    }

    public HttpClient CreateStatefulClient(bool allowAutoRedirect = false) =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = allowAutoRedirect,
            HandleCookies = true
        });
}

public static partial class AntiForgeryHelper
{
    [GeneratedRegex(
        "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"[^>]*>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TokenRegex();

    public static string ExtractToken(string html)
    {
        var match = TokenRegex().Match(html);
        if (!match.Success)
        {
            throw new InvalidOperationException("Anti-forgery token input was not found in HTML response.");
        }

        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }
}

public sealed class FakeOrderService : IOrderService
{
    public Exception? NextException { get; set; }
    public int UpdateStatusCallCount { get; private set; }
    public int CreateOrderCallCount { get; private set; }
    public OrderSearchQuery? LastSearchQuery { get; private set; }
    public CreateOrderRequest? LastCreateOrderRequest { get; private set; }

    public byte Order1001Status { get; set; } = 1;
    public int NextCreatedOrderId { get; set; } = 90001;

    public Task<DashboardSummaryDto> GetDashboardAsync(CancellationToken ct = default)
    {
        ThrowIfConfigured();

        return Task.FromResult(new DashboardSummaryDto
        {
            TotalOrderCount = 31465,
            OpenOrderCount = 42,
            LastOrderDate = new DateTime(2014, 6, 30),
            RecentOrders =
            [
                new RecentOrderItemDto
                {
                    SalesOrderId = 1001,
                    SalesOrderNumber = "SO1001",
                    OrderDate = new DateTime(2014, 6, 30),
                    Status = 1,
                    StatusText = "In process",
                    CustomerName = "Jordan Adams",
                    TotalDue = 1234.56m
                },
                new RecentOrderItemDto
                {
                    SalesOrderId = 1002,
                    SalesOrderNumber = "SO1002",
                    OrderDate = new DateTime(2014, 6, 29),
                    Status = 5,
                    StatusText = "Shipped",
                    CustomerName = "Contoso Bikes",
                    TotalDue = 9876.50m
                }
            ]
        });
    }

    public Task<OrderSearchResultDto> SearchOrdersAsync(OrderSearchQuery query, CancellationToken ct = default)
    {
        ThrowIfConfigured();
        LastSearchQuery = query;

        var sortBy = query.SortBy?.Trim().ToLowerInvariant() switch
        {
            "salesordernumber" => "SalesOrderNumber",
            "customername" => "CustomerName",
            "salespersonname" => "SalesPersonName",
            "status" => "Status",
            "totaldue" => "TotalDue",
            _ => "OrderDate"
        };
        var sortDir = string.Equals(query.SortDir?.Trim(), "asc", StringComparison.OrdinalIgnoreCase)
            ? "asc"
            : "desc";

        IReadOnlyList<SelectOptionItem> salesPersons =
        [
            new(string.Empty, "(全部)"),
            new("274", "Stephen Jiang"),
            new("275", "Michael Blythe")
        ];

        if ((!string.IsNullOrWhiteSpace(query.FromDate) && !DateTime.TryParse(query.FromDate, out _)) ||
            (!string.IsNullOrWhiteSpace(query.ToDate) && !DateTime.TryParse(query.ToDate, out _)))
        {
            return Task.FromResult(new OrderSearchResultDto
            {
                Items = [],
                TotalCount = 0,
                Page = 1,
                PageSize = 20,
                SortBy = sortBy,
                SortDir = sortDir,
                ValidationError = "日期格式不正確，請使用 yyyy/MM/dd 或 yyyy-MM-dd",
                SalesPersons = salesPersons,
                StatusOptions = OrderStatusCatalog.GetStatusOptions(includeAll: true)
            });
        }

        var items = new List<OrderListItemDto>
        {
            new()
            {
                SalesOrderId = 1001,
                SalesOrderNumber = "SO1001",
                OrderDate = new DateTime(2014, 6, 30),
                CustomerName = "Jordan Adams",
                SalesPersonName = "Stephen Jiang",
                Status = 1,
                StatusText = "In process",
                TotalDue = 1234.56m
            },
            new()
            {
                SalesOrderId = 1002,
                SalesOrderNumber = "SO1002",
                OrderDate = new DateTime(2014, 6, 29),
                CustomerName = "Contoso Bikes",
                SalesPersonName = "Michael Blythe",
                Status = 6,
                StatusText = "Cancelled",
                TotalDue = 550.00m
            }
        };

        return Task.FromResult(new OrderSearchResultDto
        {
            Items = items,
            TotalCount = 45,
            Page = Math.Clamp(query.Page, 1, 3),
            PageSize = 20,
            SortBy = sortBy,
            SortDir = sortDir,
            SalesPersons = salesPersons,
            StatusOptions = OrderStatusCatalog.GetStatusOptions(includeAll: true)
        });
    }

    public Task<OrderDetailDto?> GetOrderDetailAsync(int orderId, CancellationToken ct = default)
    {
        ThrowIfConfigured();

        if (orderId != 1001 && orderId != NextCreatedOrderId)
        {
            return Task.FromResult<OrderDetailDto?>(null);
        }

        var status = orderId == 1001 ? Order1001Status : (byte)1;
        var statusText = status switch
        {
            1 => "In process",
            2 => "Approved",
            3 => "Backordered",
            4 => "Rejected",
            5 => "Shipped",
            6 => "Cancelled",
            _ => "Invalid"
        };

        return Task.FromResult<OrderDetailDto?>(new OrderDetailDto
        {
            SalesOrderId = orderId,
            SalesOrderNumber = $"SO{orderId}",
            OrderDate = new DateTime(2014, 6, 30),
            DueDate = new DateTime(2014, 7, 12),
            ShipDate = null,
            Status = status,
            StatusText = statusText,
            CustomerId = 11000,
            CustomerName = "Jordan Adams",
            AddressLine1 = "123 Main St",
            City = "Seattle",
            PostalCode = "98101",
            ShipMethod = "XRQ - TRUCK GROUND",
            SubTotal = 1000.00m,
            TaxAmt = 50.00m,
            Freight = 50.00m,
            TotalDue = 1100.00m,
            Lines =
            [
                new OrderDetailLineDto
                {
                    SalesOrderDetailId = 1,
                    ProductId = 771,
                    ProductNumber = "BK-M82S-38",
                    ProductName = "Mountain-100 Silver, 38",
                    OrderQty = 2,
                    UnitPrice = 500.00m,
                    UnitPriceDiscount = 0.00m,
                    LineTotal = 1000.00m
                }
            ]
        });
    }

    public Task<bool> UpdateOrderStatusAsync(int orderId, byte status, CancellationToken ct = default)
    {
        ThrowIfConfigured();
        UpdateStatusCallCount++;

        if (orderId != 1001)
        {
            return Task.FromResult(false);
        }

        Order1001Status = status;
        return Task.FromResult(true);
    }

    public Task<NewOrderFormOptionsDto> GetNewOrderFormOptionsAsync(int? specialOfferId = null, CancellationToken ct = default)
    {
        ThrowIfConfigured();

        var offerId = specialOfferId is 2 ? 2 : 1;
        return Task.FromResult(new NewOrderFormOptionsDto
        {
            Customers =
            [
                new("11000", "Adams, Jordan (#11000)"),
                new("11001", "Baker, Casey (#11001)")
            ],
            ShipMethods =
            [
                new("1", "XRQ - TRUCK GROUND"),
                new("5", "CARGO TRANSPORT 5")
            ],
            SpecialOffers =
            [
                new("1", "No Discount"),
                new("2", "Volume Discount 11 to 14")
            ],
            SelectedSpecialOfferId = offerId,
            Products = GetOfferProducts(offerId)
        });
    }

    public Task<IReadOnlyList<SelectOptionItem>> GetProductsByOfferAsync(int specialOfferId, CancellationToken ct = default)
    {
        ThrowIfConfigured();
        return Task.FromResult(GetOfferProducts(specialOfferId));
    }

    public Task<ProductOfferInfoDto?> GetProductForCartAsync(int productId, int specialOfferId, CancellationToken ct = default)
    {
        ThrowIfConfigured();

        if (productId == 771 && specialOfferId == 1)
        {
            return Task.FromResult<ProductOfferInfoDto?>(new ProductOfferInfoDto
            {
                ProductId = 771,
                ProductName = "Mountain-100 Silver, 38",
                SpecialOfferId = 1,
                UnitPrice = 300.00m,
                DiscountPct = 0.00m
            });
        }

        if (productId == 772 && specialOfferId == 2)
        {
            return Task.FromResult<ProductOfferInfoDto?>(new ProductOfferInfoDto
            {
                ProductId = 772,
                ProductName = "Road-250 Black, 44",
                SpecialOfferId = 2,
                UnitPrice = 600.00m,
                DiscountPct = 0.10m
            });
        }

        return Task.FromResult<ProductOfferInfoDto?>(null);
    }

    public Task<int> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default)
    {
        ThrowIfConfigured();
        CreateOrderCallCount++;
        LastCreateOrderRequest = request;
        return Task.FromResult(NextCreatedOrderId);
    }

    private static IReadOnlyList<SelectOptionItem> GetOfferProducts(int specialOfferId) => specialOfferId switch
    {
        1 => [new("771", "Mountain-100 Silver, 38 - 300.00")],
        2 => [new("772", "Road-250 Black, 44 - 600.00")],
        _ => []
    };

    private void ThrowIfConfigured()
    {
        if (NextException is not null)
        {
            throw NextException;
        }
    }
}

public sealed class FakeCustomerService : ICustomerService
{
    public Exception? NextException { get; set; }
    public int SearchCallCount { get; private set; }
    public CustomerSearchQuery? LastQuery { get; private set; }
    public IReadOnlyList<CustomerListItemDto> Results { get; set; } =
    [
        new CustomerListItemDto
        {
            BusinessEntityId = 11000,
            FirstName = "Jordan",
            LastName = "Adams",
            EmailAddress = "jordan.adams@adventure-works.com",
            PhoneNumber = "555-0100",
            City = "Seattle",
            CountryRegionName = "United States"
        }
    ];

    public Task<IReadOnlyList<CustomerListItemDto>> SearchCustomersAsync(
        CustomerSearchQuery query,
        CancellationToken ct = default)
    {
        if (NextException is not null)
        {
            throw NextException;
        }

        SearchCallCount++;
        LastQuery = query;
        return Task.FromResult(Results);
    }
}

public sealed class FakeSalesReportService : ISalesReportService
{
    public Exception? NextException { get; set; }

    private static readonly IReadOnlyList<SelectOptionItem> Options =
    [
        new("1", "業務員年度銷售 (會計年度 2002-2004)"),
        new("2", "業務員業績與地區"),
        new("3", "門市清單")
    ];

    public IReadOnlyList<SelectOptionItem> GetReportOptions() => Options;

    public Task<SalesReportResultDto> GetReportAsync(int reportType, CancellationToken ct = default)
    {
        if (NextException is not null)
        {
            throw NextException;
        }

        return Task.FromResult(reportType switch
        {
            2 => new SalesReportResultDto
            {
                ReportType = 2,
                Title = "業務員業績與地區",
                Columns =
                [
                    new("業務員"),
                    new("職稱"),
                    new("地區"),
                    new("區域"),
                    new("配額", IsNumeric: true),
                    new("今年業績", IsNumeric: true),
                    new("去年業績", IsNumeric: true)
                ],
                Rows =
                [
                    ["Stephen Jiang", "North American Sales Manager", "Northwest", "North America", 250000m, 4251368.55m, 1439156.03m]
                ],
                ReportOptions = Options
            },
            3 => new SalesReportResultDto
            {
                ReportType = 3,
                Title = "門市清單",
                Columns =
                [
                    new("門市"),
                    new("地址類型"),
                    new("地址"),
                    new("城市"),
                    new("州省"),
                    new("國家")
                ],
                Rows =
                [
                    ["A Bike Store", "Main Office", "2251 Elliot Avenue", "Seattle", "Washington", "United States"]
                ],
                ReportOptions = Options
            },
            _ => new SalesReportResultDto
            {
                ReportType = 1,
                Title = "業務員年度銷售 (會計年度 2002-2004)",
                Columns =
                [
                    new("業務員"),
                    new("職稱"),
                    new("地區"),
                    new("2002", IsNumeric: true),
                    new("2003", IsNumeric: true),
                    new("2004", IsNumeric: true)
                ],
                Rows =
                [
                    ["Stephen Jiang", "North American Sales Manager", "Northwest", 100000m, 200000m, 300000m]
                ],
                ReportOptions = Options
            }
        });
    }
}
