using System.Data;
using System.Globalization;
using AwSales.Mvc.Data;
using AwSales.Mvc.Data.Entities;
using AwSales.Mvc.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AwSales.Mvc.Services;

public sealed class OrderService : IOrderService
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;
    private const int RecentOrdersTop = 10;
    private const int MaxCustomersForOrderForm = 200;

    private static readonly string[] AcceptedDateFormats =
    [
        "yyyy/MM/dd",
        "yyyy-MM-dd",
        "yyyy/M/d",
        "yyyy-M-d"
    ];

    private readonly AdventureWorksDbContext _db;

    public OrderService(AdventureWorksDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardSummaryDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var totalCount = await _db.SalesOrderHeaders.AsNoTracking().CountAsync(ct);
        var openCount = await _db.SalesOrderHeaders.AsNoTracking().CountAsync(h => h.Status == 1, ct);
        var lastOrderDate = await _db.SalesOrderHeaders.AsNoTracking().MaxAsync(h => (DateTime?)h.OrderDate, ct);

        var recentOrders = new List<RecentOrderItemDto>();
        var connection = _db.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(ct);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();
            command.CommandText = "dbo.uspLabGetSalesOrders";
            command.CommandType = CommandType.StoredProcedure;

            var topParam = command.CreateParameter();
            topParam.ParameterName = "@Top";
            topParam.DbType = DbType.Int32;
            topParam.Value = RecentOrdersTop;
            command.Parameters.Add(topParam);

            await using var reader = await command.ExecuteReaderAsync(ct);
            var ordId = reader.GetOrdinal("SalesOrderID");
            var ordNumber = reader.GetOrdinal("SalesOrderNumber");
            var ordDate = reader.GetOrdinal("OrderDate");
            var ordStatus = reader.GetOrdinal("Status");
            var ordStatusText = reader.GetOrdinal("StatusText");
            var ordCustomer = reader.GetOrdinal("CustomerName");
            var ordTotalDue = reader.GetOrdinal("TotalDue");

            while (await reader.ReadAsync(ct))
            {
                recentOrders.Add(new RecentOrderItemDto
                {
                    SalesOrderId = reader.GetInt32(ordId),
                    SalesOrderNumber = reader.GetString(ordNumber),
                    OrderDate = reader.GetDateTime(ordDate),
                    Status = reader.GetByte(ordStatus),
                    StatusText = reader.IsDBNull(ordStatusText) ? string.Empty : reader.GetString(ordStatusText),
                    CustomerName = reader.IsDBNull(ordCustomer) ? string.Empty : reader.GetString(ordCustomer),
                    TotalDue = reader.GetDecimal(ordTotalDue)
                });
            }
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }

        return new DashboardSummaryDto
        {
            TotalOrderCount = totalCount,
            OpenOrderCount = openCount,
            LastOrderDate = lastOrderDate,
            RecentOrders = recentOrders
        };
    }

    public async Task<OrderSearchResultDto> SearchOrdersAsync(
        OrderSearchQuery query,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var salesPersons = await GetSalesPersonOptionsAsync(ct);
        var statusOptions = OrderStatusCatalog.GetStatusOptions(includeAll: true);
        var sortBy = NormalizeSortBy(query.SortBy);
        var sortDir = NormalizeSortDir(query.SortDir);
        var pageSize = query.PageSize > 0 ? Math.Min(query.PageSize, MaxPageSize) : DefaultPageSize;

        if (!TryParseDate(query.FromDate, out var fromDate) ||
            !TryParseDate(query.ToDate, out var toDate))
        {
            return new OrderSearchResultDto
            {
                Items = [],
                TotalCount = 0,
                Page = 1,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDir = sortDir,
                ValidationError = "日期格式不正確，請使用 yyyy/MM/dd 或 yyyy-MM-dd",
                SalesPersons = salesPersons,
                StatusOptions = statusOptions
            };
        }

        var baseQuery =
            from h in _db.SalesOrderHeaders.AsNoTracking()
            join c in _db.Customers.AsNoTracking() on h.CustomerId equals c.CustomerId
            join p in _db.People.AsNoTracking() on c.PersonId equals p.BusinessEntityId into pGroup
            from p in pGroup.DefaultIfEmpty()
            join s in _db.Stores.AsNoTracking() on c.StoreId equals s.BusinessEntityId into sGroup
            from s in sGroup.DefaultIfEmpty()
            join sp in _db.People.AsNoTracking() on h.SalesPersonId equals sp.BusinessEntityId into spGroup
            from sp in spGroup.DefaultIfEmpty()
            select new
            {
                Header = h,
                Person = p,
                Store = s,
                CustomerName = p != null ? p.FirstName + " " + p.LastName : (s != null ? s.Name : string.Empty),
                SalesPersonName = sp != null ? sp.FirstName + " " + sp.LastName : null
            };

        if (query.Status.HasValue)
        {
            var status = query.Status.Value;
            baseQuery = baseQuery.Where(x => x.Header.Status == status);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            baseQuery = baseQuery.Where(x => x.Header.OrderDate >= start);
        }

        if (toDate.HasValue && toDate.Value.Date < DateTime.MaxValue.Date)
        {
            var exclusiveEnd = toDate.Value.Date.AddDays(1);
            baseQuery = baseQuery.Where(x => x.Header.OrderDate < exclusiveEnd);
        }

        if (!string.IsNullOrWhiteSpace(query.CustomerName))
        {
            var keyword = query.CustomerName.Trim();
            baseQuery = baseQuery.Where(x =>
                (x.Person != null && (x.Person.FirstName + " " + x.Person.LastName).Contains(keyword)) ||
                (x.Store != null && x.Store.Name.Contains(keyword)));
        }

        if (query.SalesPersonId.HasValue)
        {
            var salesPersonId = query.SalesPersonId.Value;
            baseQuery = baseQuery.Where(x => x.Header.SalesPersonId == salesPersonId);
        }

        var totalCount = await baseQuery.CountAsync(ct);
        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling((double)totalCount / pageSize);
        var page = Math.Clamp(query.Page < 1 ? 1 : query.Page, 1, totalPages);
        var ascending = sortDir == "asc";

        var sortedQuery = sortBy switch
        {
            "SalesOrderNumber" => ascending
                ? baseQuery.OrderBy(x => x.Header.SalesOrderNumber).ThenBy(x => x.Header.SalesOrderId)
                : baseQuery.OrderByDescending(x => x.Header.SalesOrderNumber).ThenByDescending(x => x.Header.SalesOrderId),
            "CustomerName" => ascending
                ? baseQuery.OrderBy(x => x.CustomerName).ThenBy(x => x.Header.SalesOrderId)
                : baseQuery.OrderByDescending(x => x.CustomerName).ThenByDescending(x => x.Header.SalesOrderId),
            "SalesPersonName" => ascending
                ? baseQuery.OrderBy(x => x.SalesPersonName).ThenBy(x => x.Header.SalesOrderId)
                : baseQuery.OrderByDescending(x => x.SalesPersonName).ThenByDescending(x => x.Header.SalesOrderId),
            "Status" => ascending
                ? baseQuery.OrderBy(x => x.Header.Status).ThenBy(x => x.Header.SalesOrderId)
                : baseQuery.OrderByDescending(x => x.Header.Status).ThenByDescending(x => x.Header.SalesOrderId),
            "TotalDue" => ascending
                ? baseQuery.OrderBy(x => x.Header.TotalDue).ThenBy(x => x.Header.SalesOrderId)
                : baseQuery.OrderByDescending(x => x.Header.TotalDue).ThenByDescending(x => x.Header.SalesOrderId),
            _ => ascending
                ? baseQuery.OrderBy(x => x.Header.OrderDate).ThenBy(x => x.Header.SalesOrderId)
                : baseQuery.OrderByDescending(x => x.Header.OrderDate).ThenByDescending(x => x.Header.SalesOrderId)
        };

        var items = await sortedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new OrderListItemDto
            {
                SalesOrderId = x.Header.SalesOrderId,
                SalesOrderNumber = x.Header.SalesOrderNumber,
                OrderDate = x.Header.OrderDate,
                CustomerName = x.CustomerName,
                SalesPersonName = x.SalesPersonName,
                Status = x.Header.Status,
                StatusText = AdventureWorksDbContext.GetSalesOrderStatusText(x.Header.Status),
                TotalDue = x.Header.TotalDue
            })
            .ToListAsync(ct);

        return new OrderSearchResultDto
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDir = sortDir,
            SalesPersons = salesPersons,
            StatusOptions = statusOptions
        };
    }

    public async Task<OrderDetailDto?> GetOrderDetailAsync(int orderId, CancellationToken ct = default)
    {
        var connection = _db.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(ct);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();
            command.CommandText = "dbo.uspLabGetSalesOrderDetail";
            command.CommandType = CommandType.StoredProcedure;

            var idParam = command.CreateParameter();
            idParam.ParameterName = "@SalesOrderID";
            idParam.DbType = DbType.Int32;
            idParam.Value = orderId;
            command.Parameters.Add(idParam);

            await using var reader = await command.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
            {
                return null;
            }

            var salesOrderId = reader.GetInt32(reader.GetOrdinal("SalesOrderID"));
            var salesOrderNumber = reader.GetString(reader.GetOrdinal("SalesOrderNumber"));
            var orderDate = reader.GetDateTime(reader.GetOrdinal("OrderDate"));
            var dueDate = reader.GetDateTime(reader.GetOrdinal("DueDate"));
            var shipDateOrdinal = reader.GetOrdinal("ShipDate");
            DateTime? shipDate = reader.IsDBNull(shipDateOrdinal) ? null : reader.GetDateTime(shipDateOrdinal);
            var status = reader.GetByte(reader.GetOrdinal("Status"));
            var statusTextOrdinal = reader.GetOrdinal("StatusText");
            var statusText = reader.IsDBNull(statusTextOrdinal) ? string.Empty : reader.GetString(statusTextOrdinal);
            var customerId = reader.GetInt32(reader.GetOrdinal("CustomerID"));
            var customerNameOrdinal = reader.GetOrdinal("CustomerName");
            var customerName = reader.IsDBNull(customerNameOrdinal) ? string.Empty : reader.GetString(customerNameOrdinal);
            var addressLine1 = reader.GetString(reader.GetOrdinal("AddressLine1"));
            var city = reader.GetString(reader.GetOrdinal("City"));
            var postalCode = reader.GetString(reader.GetOrdinal("PostalCode"));
            var shipMethod = reader.GetString(reader.GetOrdinal("ShipMethod"));
            var subTotal = reader.GetDecimal(reader.GetOrdinal("SubTotal"));
            var taxAmt = reader.GetDecimal(reader.GetOrdinal("TaxAmt"));
            var freight = reader.GetDecimal(reader.GetOrdinal("Freight"));
            var totalDue = reader.GetDecimal(reader.GetOrdinal("TotalDue"));

            var lines = new List<OrderDetailLineDto>();
            if (await reader.NextResultAsync(ct))
            {
                var ordDetailId = reader.GetOrdinal("SalesOrderDetailID");
                var ordProductId = reader.GetOrdinal("ProductID");
                var ordProductNumber = reader.GetOrdinal("ProductNumber");
                var ordProductName = reader.GetOrdinal("ProductName");
                var ordOrderQty = reader.GetOrdinal("OrderQty");
                var ordUnitPrice = reader.GetOrdinal("UnitPrice");
                var ordDiscount = reader.GetOrdinal("UnitPriceDiscount");
                var ordLineTotal = reader.GetOrdinal("LineTotal");

                while (await reader.ReadAsync(ct))
                {
                    lines.Add(new OrderDetailLineDto
                    {
                        SalesOrderDetailId = reader.GetInt32(ordDetailId),
                        ProductId = reader.GetInt32(ordProductId),
                        ProductNumber = reader.GetString(ordProductNumber),
                        ProductName = reader.GetString(ordProductName),
                        OrderQty = reader.GetInt16(ordOrderQty),
                        UnitPrice = reader.GetDecimal(ordUnitPrice),
                        UnitPriceDiscount = reader.GetDecimal(ordDiscount),
                        LineTotal = reader.GetDecimal(ordLineTotal)
                    });
                }
            }

            return new OrderDetailDto
            {
                SalesOrderId = salesOrderId,
                SalesOrderNumber = salesOrderNumber,
                OrderDate = orderDate,
                DueDate = dueDate,
                ShipDate = shipDate,
                Status = status,
                StatusText = statusText,
                CustomerId = customerId,
                CustomerName = customerName,
                AddressLine1 = addressLine1,
                City = city,
                PostalCode = postalCode,
                ShipMethod = shipMethod,
                SubTotal = subTotal,
                TaxAmt = taxAmt,
                Freight = freight,
                TotalDue = totalDue,
                Lines = lines
            };
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    public async Task<bool> UpdateOrderStatusAsync(int orderId, byte status, CancellationToken ct = default)
    {
        if (!OrderStatusCatalog.IsValidStatus(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), "訂單狀態必須介於 1 與 6 之間");
        }

        var exists = await _db.SalesOrderHeaders
            .AsNoTracking()
            .AnyAsync(h => h.SalesOrderId == orderId, ct);

        if (!exists)
        {
            return false;
        }

        var connection = _db.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(ct);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();
            command.CommandText = "dbo.uspLabUpdateSalesOrderStatus";
            command.CommandType = CommandType.StoredProcedure;

            var idParam = command.CreateParameter();
            idParam.ParameterName = "@SalesOrderID";
            idParam.DbType = DbType.Int32;
            idParam.Value = orderId;
            command.Parameters.Add(idParam);

            var statusParam = command.CreateParameter();
            statusParam.ParameterName = "@Status";
            statusParam.DbType = DbType.Byte;
            statusParam.Value = status;
            command.Parameters.Add(statusParam);

            await command.ExecuteNonQueryAsync(ct);
            return true;
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    public async Task<NewOrderFormOptionsDto> GetNewOrderFormOptionsAsync(
        int? specialOfferId = null,
        CancellationToken ct = default)
    {
        var customerRows = await (
            from c in _db.Customers.AsNoTracking()
            join p in _db.People.AsNoTracking() on c.PersonId equals p.BusinessEntityId
            orderby p.LastName, p.FirstName
            select new { c.CustomerId, p.LastName, p.FirstName }
        ).Take(MaxCustomersForOrderForm).ToListAsync(ct);

        var customers = customerRows
            .Select(c => new SelectOptionItem(
                c.CustomerId.ToString(CultureInfo.InvariantCulture),
                $"{c.LastName}, {c.FirstName} (#{c.CustomerId})"))
            .ToList();

        var shipMethods = await _db.ShipMethods
            .AsNoTracking()
            .OrderBy(s => s.ShipMethodId)
            .Select(s => new SelectOptionItem(
                s.ShipMethodId.ToString(),
                s.Name))
            .ToListAsync(ct);

        var offerRows = await _db.SpecialOffers
            .AsNoTracking()
            .OrderBy(o => o.SpecialOfferId)
            .Select(o => new { o.SpecialOfferId, o.Description })
            .ToListAsync(ct);

        var offers = offerRows
            .Select(o => new SelectOptionItem(
                o.SpecialOfferId.ToString(CultureInfo.InvariantCulture),
                o.Description))
            .ToList();

        var selectedOfferId = specialOfferId.HasValue && offerRows.Any(o => o.SpecialOfferId == specialOfferId.Value)
            ? specialOfferId.Value
            : offerRows.FirstOrDefault()?.SpecialOfferId ?? 1;

        var products = await GetProductsByOfferAsync(selectedOfferId, ct);

        return new NewOrderFormOptionsDto
        {
            Customers = customers,
            ShipMethods = shipMethods,
            SpecialOffers = offers,
            SelectedSpecialOfferId = selectedOfferId,
            Products = products
        };
    }

    public async Task<IReadOnlyList<SelectOptionItem>> GetProductsByOfferAsync(
        int specialOfferId,
        CancellationToken ct = default)
    {
        var rows = await (
            from sop in _db.SpecialOfferProducts.AsNoTracking()
            join p in _db.Products.AsNoTracking() on sop.ProductId equals p.ProductId
            where sop.SpecialOfferId == specialOfferId && p.ListPrice > 0m
            orderby p.Name
            select new { p.ProductId, p.Name, p.ListPrice }
        ).ToListAsync(ct);

        return rows
            .Select(p => new SelectOptionItem(
                p.ProductId.ToString(CultureInfo.InvariantCulture),
                $"{p.Name} - {p.ListPrice.ToString("F2", CultureInfo.InvariantCulture)}"))
            .ToList();
    }

    public async Task<ProductOfferInfoDto?> GetProductForCartAsync(
        int productId,
        int specialOfferId,
        CancellationToken ct = default)
    {
        return await (
            from sop in _db.SpecialOfferProducts.AsNoTracking()
            join p in _db.Products.AsNoTracking() on sop.ProductId equals p.ProductId
            join so in _db.SpecialOffers.AsNoTracking() on sop.SpecialOfferId equals so.SpecialOfferId
            where sop.ProductId == productId && sop.SpecialOfferId == specialOfferId && p.ListPrice > 0m
            select new ProductOfferInfoDto
            {
                ProductId = p.ProductId,
                ProductName = p.Name,
                SpecialOfferId = so.SpecialOfferId,
                UnitPrice = p.ListPrice,
                DiscountPct = so.DiscountPct
            }
        ).FirstOrDefaultAsync(ct);
    }

    public async Task<int> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ArgumentException("請先加入產品", nameof(request));
        }

        foreach (var item in request.Items)
        {
            if (item.Qty <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(request), "數量必須是正整數");
            }
        }

        var subTotal = request.Items.Sum(i =>
            OrderPricingCalculator.CalculateLineTotal(i.UnitPrice, i.Discount, i.Qty));
        var pricing = OrderPricingCalculator.CalculateSummary(subTotal);

        var ownsTransaction = _db.Database.CurrentTransaction is null;
        var transaction = ownsTransaction
            ? await _db.Database.BeginTransactionAsync(ct)
            : _db.Database.CurrentTransaction!;

        try
        {
            var connection = _db.Database.GetDbConnection();

            int orderId;
            await using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction.GetDbTransaction();
                command.CommandText = "dbo.uspLabCreateSalesOrder";
                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.Add(new SqlParameter("@CustomerID", SqlDbType.Int) { Value = request.CustomerId });
                command.Parameters.Add(new SqlParameter("@ShipMethodID", SqlDbType.Int) { Value = request.ShipMethodId });
                command.Parameters.Add(new SqlParameter("@TaxAmt", SqlDbType.Money) { Value = pricing.Tax });
                command.Parameters.Add(new SqlParameter("@Freight", SqlDbType.Money) { Value = pricing.Freight });

                var outOrderId = new SqlParameter("@SalesOrderID", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(outOrderId);

                await command.ExecuteNonQueryAsync(ct);
                orderId = Convert.ToInt32(outOrderId.Value, CultureInfo.InvariantCulture);
            }

            foreach (var item in request.Items)
            {
                _db.SalesOrderDetails.Add(new SalesOrderDetail
                {
                    SalesOrderId = orderId,
                    OrderQty = item.Qty,
                    ProductId = item.ProductId,
                    SpecialOfferId = item.SpecialOfferId,
                    UnitPrice = item.UnitPrice,
                    UnitPriceDiscount = item.Discount
                });
            }

            await _db.SaveChangesAsync(ct);

            if (ownsTransaction)
            {
                await transaction.CommitAsync(ct);
            }

            return orderId;
        }
        finally
        {
            if (ownsTransaction)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private async Task<IReadOnlyList<SelectOptionItem>> GetSalesPersonOptionsAsync(CancellationToken ct)
    {
        var rows = await (
            from sp in _db.SalesPeople.AsNoTracking()
            join p in _db.People.AsNoTracking() on sp.BusinessEntityId equals p.BusinessEntityId
            orderby p.LastName, p.FirstName
            select new { sp.BusinessEntityId, FullName = p.FirstName + " " + p.LastName }
        ).ToListAsync(ct);

        var options = new List<SelectOptionItem>(rows.Count + 1)
        {
            new(string.Empty, "(全部)")
        };

        options.AddRange(rows.Select(r => new SelectOptionItem(
            r.BusinessEntityId.ToString(CultureInfo.InvariantCulture),
            r.FullName)));

        return options;
    }

    private static bool TryParseDate(string? input, out DateTime? result)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            result = null;
            return true;
        }

        if (DateTime.TryParseExact(
                input.Trim(),
                AcceptedDateFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            result = parsed.Date;
            return true;
        }

        result = null;
        return false;
    }

    private static string NormalizeSortBy(string? sortBy)
    {
        if (string.IsNullOrWhiteSpace(sortBy))
        {
            return "OrderDate";
        }

        return sortBy.Trim().ToLowerInvariant() switch
        {
            "salesordernumber" => "SalesOrderNumber",
            "orderdate" => "OrderDate",
            "customername" => "CustomerName",
            "salespersonname" => "SalesPersonName",
            "status" => "Status",
            "totaldue" => "TotalDue",
            _ => "OrderDate"
        };
    }

    private static string NormalizeSortDir(string? sortDir)
    {
        if (string.Equals(sortDir?.Trim(), "asc", StringComparison.OrdinalIgnoreCase))
        {
            return "asc";
        }

        return "desc";
    }
}
