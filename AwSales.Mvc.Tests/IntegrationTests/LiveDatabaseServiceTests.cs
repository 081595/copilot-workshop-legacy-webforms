using System.Globalization;
using AwSales.Mvc.Data;
using AwSales.Mvc.Models;
using AwSales.Mvc.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AwSales.Mvc.Tests.IntegrationTests;

[Trait("Category", "LiveDb")]
public sealed class LiveDatabaseServiceTests
{
    private static readonly string ConnectionString = LoadConnectionString();

    [Fact]
    public async Task OrderService_GetDashboardAsync_ReturnsTotalsAndTop10RecentOrders()
    {
        await using var db = CreateDbContext();
        var service = new OrderService(db);

        var dashboard = await service.GetDashboardAsync();

        Assert.True(dashboard.TotalOrderCount >= 31465, $"Expected >= 31465 orders, got {dashboard.TotalOrderCount}");
        Assert.True(dashboard.OpenOrderCount >= 0);
        Assert.NotNull(dashboard.LastOrderDate);
        Assert.Equal(10, dashboard.RecentOrders.Count);
        Assert.All(dashboard.RecentOrders, item =>
        {
            Assert.True(item.SalesOrderId > 0);
            Assert.False(string.IsNullOrWhiteSpace(item.SalesOrderNumber));
            Assert.False(string.IsNullOrWhiteSpace(item.StatusText));
            Assert.False(string.IsNullOrWhiteSpace(item.CustomerName));
            Assert.True(item.TotalDue > 0m);
        });
        Assert.Contains(dashboard.RecentOrders, item => item.StatusText == "Shipped");
    }

    [Fact]
    public async Task OrderService_SearchOrdersAsync_DefaultPagingAndFiltersAndSortingAndInvalidDate()
    {
        await using var db = CreateDbContext();
        var service = new OrderService(db);

        var page1 = await service.SearchOrdersAsync(new OrderSearchQuery());
        Assert.Null(page1.ValidationError);
        Assert.Equal(20, page1.Items.Count);
        Assert.Equal(1, page1.Page);
        Assert.Equal(20, page1.PageSize);
        Assert.True(page1.TotalCount >= 31465);
        Assert.True(page1.SalesPersons.Count > 1);
        Assert.Equal(7, page1.StatusOptions.Count);
        Assert.All(page1.Items, item => Assert.False(string.IsNullOrWhiteSpace(item.StatusText)));

        var page2 = await service.SearchOrdersAsync(new OrderSearchQuery { Page = 2 });
        Assert.Equal(20, page2.Items.Count);
        Assert.Equal(2, page2.Page);
        Assert.NotEqual(page1.Items[0].SalesOrderId, page2.Items[0].SalesOrderId);

        var statusFiltered = await service.SearchOrdersAsync(new OrderSearchQuery { Status = 5 });
        Assert.NotEmpty(statusFiltered.Items);
        Assert.All(statusFiltered.Items, item =>
        {
            Assert.Equal((byte)5, item.Status);
            Assert.Equal("Shipped", item.StatusText);
        });

        var sampleDate = page1.Items[0].OrderDate;
        var fromStr = sampleDate.AddDays(-10).ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
        var toStr = sampleDate.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
        var dateFiltered = await service.SearchOrdersAsync(new OrderSearchQuery
        {
            FromDate = fromStr,
            ToDate = toStr
        });
        Assert.Null(dateFiltered.ValidationError);
        Assert.NotEmpty(dateFiltered.Items);
        Assert.All(dateFiltered.Items, item =>
        {
            Assert.True(item.OrderDate.Date >= sampleDate.AddDays(-10).Date);
            Assert.True(item.OrderDate.Date <= sampleDate.Date);
        });

        var sampleCustomerToken = page1.Items[0].CustomerName.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        var customerFiltered = await service.SearchOrdersAsync(new OrderSearchQuery
        {
            CustomerName = sampleCustomerToken
        });
        Assert.NotEmpty(customerFiltered.Items);
        Assert.All(customerFiltered.Items, item =>
            Assert.Contains(sampleCustomerToken, item.CustomerName, StringComparison.OrdinalIgnoreCase));

        var sampleSalesPersonId = int.Parse(page1.SalesPersons[1].Value, CultureInfo.InvariantCulture);
        var salesPersonFiltered = await service.SearchOrdersAsync(new OrderSearchQuery
        {
            SalesPersonId = sampleSalesPersonId
        });
        Assert.NotEmpty(salesPersonFiltered.Items);
        Assert.All(salesPersonFiltered.Items, item =>
            Assert.Equal(page1.SalesPersons[1].Text, item.SalesPersonName));

        var sortColumns = new[]
        {
            "SalesOrderNumber",
            "OrderDate",
            "CustomerName",
            "SalesPersonName",
            "Status",
            "TotalDue"
        };

        foreach (var column in sortColumns)
        {
            var asc = await service.SearchOrdersAsync(new OrderSearchQuery { SortBy = column, SortDir = "asc" });
            var desc = await service.SearchOrdersAsync(new OrderSearchQuery { SortBy = column, SortDir = "desc" });

            Assert.Equal(column, asc.SortBy);
            Assert.Equal("asc", asc.SortDir);
            Assert.Equal(20, asc.Items.Count);

            Assert.Equal(column, desc.SortBy);
            Assert.Equal("desc", desc.SortDir);
            Assert.Equal(20, desc.Items.Count);

            if (column == "OrderDate")
            {
                Assert.True(asc.Items[0].OrderDate <= asc.Items[^1].OrderDate);
                Assert.True(desc.Items[0].OrderDate >= desc.Items[^1].OrderDate);
            }
            else if (column == "TotalDue")
            {
                Assert.True(asc.Items[0].TotalDue <= asc.Items[^1].TotalDue);
                Assert.True(desc.Items[0].TotalDue >= desc.Items[^1].TotalDue);
            }
            else if (column == "Status")
            {
                Assert.True(asc.Items[0].Status <= asc.Items[^1].Status);
                Assert.True(desc.Items[0].Status >= desc.Items[^1].Status);
            }
        }

        var invalidDate = await service.SearchOrdersAsync(new OrderSearchQuery { FromDate = "2024/99/99" });
        Assert.False(string.IsNullOrWhiteSpace(invalidDate.ValidationError));
        Assert.Empty(invalidDate.Items);
        Assert.Equal(0, invalidDate.TotalCount);
    }

    [Fact]
    public async Task OrderService_GetOrderDetailAsync_ReturnsHeaderAndLinesOrNullWhenMissing()
    {
        await using var db = CreateDbContext();
        var service = new OrderService(db);

        var dashboard = await service.GetDashboardAsync();
        var existingId = dashboard.RecentOrders[0].SalesOrderId;

        var detail = await service.GetOrderDetailAsync(existingId);

        Assert.NotNull(detail);
        Assert.Equal(existingId, detail.SalesOrderId);
        Assert.False(string.IsNullOrWhiteSpace(detail.SalesOrderNumber));
        Assert.False(string.IsNullOrWhiteSpace(detail.CustomerName));
        Assert.False(string.IsNullOrWhiteSpace(detail.AddressLine1));
        Assert.False(string.IsNullOrWhiteSpace(detail.City));
        Assert.False(string.IsNullOrWhiteSpace(detail.ShipMethod));
        Assert.False(string.IsNullOrWhiteSpace(detail.StatusText));
        Assert.True(detail.TotalDue > 0m);
        Assert.NotEmpty(detail.Lines);
        Assert.All(detail.Lines, line =>
        {
            Assert.True(line.ProductId > 0);
            Assert.False(string.IsNullOrWhiteSpace(line.ProductNumber));
            Assert.False(string.IsNullOrWhiteSpace(line.ProductName));
            Assert.True(line.OrderQty > 0);
            Assert.True(line.LineTotal > 0m);
        });

        var missing = await service.GetOrderDetailAsync(-999999);
        Assert.Null(missing);
    }

    [Fact]
    public async Task OrderService_UpdateOrderStatusAsync_UpdatesInTransactionAndRollsBackWithoutDirtyData()
    {
        await using var db = CreateDbContext();
        var service = new OrderService(db);

        var dashboard = await service.GetDashboardAsync();
        var targetOrderId = dashboard.RecentOrders[0].SalesOrderId;
        var before = await service.GetOrderDetailAsync(targetOrderId);
        Assert.NotNull(before);

        var originalStatus = before.Status;
        var newStatus = originalStatus == 5 ? (byte)2 : (byte)5;

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var updated = await service.UpdateOrderStatusAsync(targetOrderId, newStatus);
            Assert.True(updated);

            var insideTx = await service.GetOrderDetailAsync(targetOrderId);
            Assert.NotNull(insideTx);
            Assert.Equal(newStatus, insideTx.Status);
            Assert.NotEqual(before.StatusText, insideTx.StatusText);

            var missingUpdated = await service.UpdateOrderStatusAsync(-999999, newStatus);
            Assert.False(missingUpdated);

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => service.UpdateOrderStatusAsync(targetOrderId, 0));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => service.UpdateOrderStatusAsync(targetOrderId, 7));
        }
        finally
        {
            await transaction.RollbackAsync();
        }

        await using var verifyDb = CreateDbContext();
        var verifyService = new OrderService(verifyDb);
        var afterRollback = await verifyService.GetOrderDetailAsync(targetOrderId);
        Assert.NotNull(afterRollback);
        Assert.Equal(originalStatus, afterRollback.Status);
    }

    [Fact]
    public async Task OrderService_NewOrderOptionsProductsAndCartLookup_ReturnValidData()
    {
        await using var db = CreateDbContext();
        var service = new OrderService(db);

        var options = await service.GetNewOrderFormOptionsAsync();

        Assert.NotEmpty(options.Customers);
        Assert.True(options.Customers.Count <= 200);
        Assert.All(options.Customers, c => Assert.Contains("(#", c.Text));
        Assert.NotEmpty(options.ShipMethods);
        Assert.NotEmpty(options.SpecialOffers);
        Assert.NotEmpty(options.Products);

        var productsByOffer = await service.GetProductsByOfferAsync(options.SelectedSpecialOfferId);
        Assert.Equal(options.Products.Count, productsByOffer.Count);
        Assert.All(productsByOffer, p => Assert.Contains(" - ", p.Text));

        var firstProductId = int.Parse(productsByOffer[0].Value, CultureInfo.InvariantCulture);
        var productInfo = await service.GetProductForCartAsync(firstProductId, options.SelectedSpecialOfferId);
        Assert.NotNull(productInfo);
        Assert.Equal(firstProductId, productInfo.ProductId);
        Assert.Equal(options.SelectedSpecialOfferId, productInfo.SpecialOfferId);
        Assert.True(productInfo.UnitPrice > 0m);
        Assert.True(productInfo.DiscountPct >= 0m);
        Assert.False(string.IsNullOrWhiteSpace(productInfo.ProductName));

        var missingProduct = await service.GetProductForCartAsync(-1, options.SelectedSpecialOfferId);
        Assert.Null(missingProduct);
    }

    [Fact]
    public async Task OrderService_CreateOrderAsync_InsertsHeaderAndDetailsWithTriggerAndRollsBackCleanly()
    {
        await using var baselineDb = CreateDbContext();
        var initialHeaderCount = await baselineDb.SalesOrderHeaders.AsNoTracking().CountAsync();
        var initialDetailCount = await baselineDb.SalesOrderDetails.AsNoTracking().CountAsync();

        await using var db = CreateDbContext();
        var service = new OrderService(db);

        var options = await service.GetNewOrderFormOptionsAsync();
        var customerId = int.Parse(options.Customers[0].Value, CultureInfo.InvariantCulture);
        var shipMethodId = int.Parse(options.ShipMethods[0].Value, CultureInfo.InvariantCulture);
        var offerId = options.SelectedSpecialOfferId;

        Assert.True(options.Products.Count >= 2);
        var prod1Id = int.Parse(options.Products[0].Value, CultureInfo.InvariantCulture);
        var prod2Id = int.Parse(options.Products[1].Value, CultureInfo.InvariantCulture);

        var prod1 = await service.GetProductForCartAsync(prod1Id, offerId);
        var prod2 = await service.GetProductForCartAsync(prod2Id, offerId);
        Assert.NotNull(prod1);
        Assert.NotNull(prod2);

        var cartItems = new List<CartItemDto>
        {
            new()
            {
                ProductId = prod1.ProductId,
                ProductName = prod1.ProductName,
                SpecialOfferId = prod1.SpecialOfferId,
                Qty = 1,
                UnitPrice = prod1.UnitPrice,
                Discount = prod1.DiscountPct,
                LineTotal = OrderPricingCalculator.CalculateLineTotal(prod1.UnitPrice, prod1.DiscountPct, 1)
            },
            new()
            {
                ProductId = prod2.ProductId,
                ProductName = prod2.ProductName,
                SpecialOfferId = prod2.SpecialOfferId,
                Qty = 2,
                UnitPrice = prod2.UnitPrice,
                Discount = prod2.DiscountPct,
                LineTotal = OrderPricingCalculator.CalculateLineTotal(prod2.UnitPrice, prod2.DiscountPct, 2)
            }
        };

        var expectedPricing = OrderPricingCalculator.CalculateSummary(cartItems);
        int createdOrderId = 0;

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.CreateOrderAsync(new CreateOrderRequest
                {
                    CustomerId = customerId,
                    ShipMethodId = shipMethodId,
                    Items = []
                }));

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                service.CreateOrderAsync(new CreateOrderRequest
                {
                    CustomerId = customerId,
                    ShipMethodId = shipMethodId,
                    Items = [new CartItemDto { ProductId = prod1.ProductId, SpecialOfferId = offerId, Qty = 0 }]
                }));

            createdOrderId = await service.CreateOrderAsync(new CreateOrderRequest
            {
                CustomerId = customerId,
                ShipMethodId = shipMethodId,
                Items = cartItems
            });

            Assert.True(createdOrderId > 0);

            var detail = await service.GetOrderDetailAsync(createdOrderId);
            Assert.NotNull(detail);
            Assert.Equal(createdOrderId, detail.SalesOrderId);
            Assert.Equal(customerId, detail.CustomerId);
            Assert.Equal(2, detail.Lines.Count);
            Assert.True(detail.SubTotal > 0m);
            Assert.Equal(expectedPricing.Tax, detail.TaxAmt);
            Assert.Equal(expectedPricing.Freight, detail.Freight);

            var detailLineSum = detail.Lines.Sum(l => l.LineTotal);
            Assert.Equal(Math.Round(detailLineSum, 2), Math.Round(detail.SubTotal, 2));
        }
        finally
        {
            await transaction.RollbackAsync();
        }

        await using var verifyDb = CreateDbContext();
        var finalHeaderCount = await verifyDb.SalesOrderHeaders.AsNoTracking().CountAsync();
        var finalDetailCount = await verifyDb.SalesOrderDetails.AsNoTracking().CountAsync();
        var verifyService = new OrderService(verifyDb);

        Assert.Equal(initialHeaderCount, finalHeaderCount);
        Assert.Equal(initialDetailCount, finalDetailCount);
        Assert.Null(await verifyService.GetOrderDetailAsync(createdOrderId));
    }

    [Fact]
    public async Task CustomerService_SearchCustomersAsync_FiltersAndEnforcesTop200()
    {
        await using var db = CreateDbContext();
        var service = new CustomerService(db);

        var all = await service.SearchCustomersAsync(new CustomerSearchQuery());
        Assert.Equal(200, all.Count);

        var sample = all.First(c => !string.IsNullOrWhiteSpace(c.EmailAddress) && !string.IsNullOrWhiteSpace(c.City));

        var byName = await service.SearchCustomersAsync(new CustomerSearchQuery { Name = sample.LastName });
        Assert.NotEmpty(byName);
        Assert.True(byName.Count <= 200);
        Assert.All(byName, c =>
            Assert.True(
                c.FirstName.Contains(sample.LastName, StringComparison.OrdinalIgnoreCase) ||
                c.LastName.Contains(sample.LastName, StringComparison.OrdinalIgnoreCase)));

        var emailPart = sample.EmailAddress!.Split('@')[0];
        var byEmail = await service.SearchCustomersAsync(new CustomerSearchQuery { Email = emailPart });
        Assert.NotEmpty(byEmail);
        Assert.All(byEmail, c =>
            Assert.Contains(emailPart, c.EmailAddress ?? string.Empty, StringComparison.OrdinalIgnoreCase));

        var byCity = await service.SearchCustomersAsync(new CustomerSearchQuery { City = sample.City });
        Assert.NotEmpty(byCity);
        Assert.True(byCity.Count <= 200);
        Assert.All(byCity, c =>
            Assert.Contains(sample.City, c.City, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SalesReportService_GetReportAsync_ReturnsAllThreeReportsCorrectly()
    {
        await using var db = CreateDbContext();
        var service = new SalesReportService(db);

        var options = service.GetReportOptions();
        Assert.Equal(3, options.Count);

        var report1 = await service.GetReportAsync(1);
        Assert.Equal(1, report1.ReportType);
        Assert.Equal(6, report1.Columns.Count);
        Assert.NotEmpty(report1.Rows);
        Assert.All(report1.Rows, row => Assert.Equal(6, row.Count));

        var report2 = await service.GetReportAsync(2);
        Assert.Equal(2, report2.ReportType);
        Assert.Equal(7, report2.Columns.Count);
        Assert.NotEmpty(report2.Rows);
        Assert.All(report2.Rows, row => Assert.Equal(7, row.Count));
        var firstYtd = Convert.ToDecimal(report2.Rows[0][5], CultureInfo.InvariantCulture);
        var lastYtd = Convert.ToDecimal(report2.Rows[^1][5], CultureInfo.InvariantCulture);
        Assert.True(firstYtd >= lastYtd);

        var report3 = await service.GetReportAsync(3);
        Assert.Equal(3, report3.ReportType);
        Assert.Equal(6, report3.Columns.Count);
        Assert.NotEmpty(report3.Rows);
        Assert.True(report3.Rows.Count <= 100);
        Assert.All(report3.Rows, row => Assert.Equal(6, row.Count));

        var fallback = await service.GetReportAsync(99);
        Assert.Equal(1, fallback.ReportType);
        Assert.Equal(report1.Rows.Count, fallback.Rows.Count);
    }

    private static AdventureWorksDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AdventureWorksDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new AdventureWorksDbContext(options);
    }

    private static string LoadConnectionString()
    {
        var webProjectDir = FindWebProjectDirectory();
        var config = new ConfigurationBuilder()
            .SetBasePath(webProjectDir)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: false)
            .Build();

        return ConnectionStringResolver.Resolve(config);
    }

    private static string FindWebProjectDirectory()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "AwSales.Mvc");
            if (File.Exists(Path.Combine(candidate, "appsettings.Development.json")))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate AwSales.Mvc/appsettings.Development.json.");
    }
}
