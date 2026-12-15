using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using AwSales.Mvc.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AwSales.Mvc.Tests.IntegrationTests;

[Trait("Category", "LiveDb")]
public sealed partial class LiveWebApplicationTests
{
    [GeneratedRegex("/Orders/Detail/(\\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex OrderDetailLinkRegex();

    [Fact]
    public async Task AllSixPages_AgainstLiveAdventureWorks_RenderRealDatabaseData()
    {
        using var factory = CreateLiveFactory();
        using var client = factory.CreateClient();

        var homeResp = await client.GetAsync("/");
        var homeHtml = await homeResp.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, homeResp.StatusCode);
        Assert.Contains("Adventure Works 銷售管理系統", homeHtml);
        Assert.Contains("登入人員：sales01", homeHtml);
        Assert.Contains("最近 10 筆訂單", homeHtml);
        var detailMatch = OrderDetailLinkRegex().Match(homeHtml);
        Assert.True(detailMatch.Success, "Expected at least one /Orders/Detail/{id} link on home page.");
        var realOrderId = detailMatch.Groups[1].Value;

        var ordersResp = await client.GetAsync("/Orders?Status=5&SortBy=TotalDue&SortDir=desc&Page=2");
        var ordersHtml = await ordersResp.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, ordersResp.StatusCode);
        Assert.Contains("共 ", ordersHtml);
        Assert.Contains("Shipped", ordersHtml);
        Assert.Contains("ax-pagination", ordersHtml);

        var detailResp = await client.GetAsync($"/Orders/Detail/{realOrderId}");
        var detailHtml = await detailResp.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, detailResp.StatusCode);
        Assert.Contains("SO", detailHtml);
        Assert.Contains("data-ax-confirm-title=\"確認變更訂單狀態\"", detailHtml);
        Assert.Contains("總金額", detailHtml);

        var orderNewResp = await client.GetAsync("/OrderNew");
        var orderNewHtml = await orderNewResp.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, orderNewResp.StatusCode);
        Assert.Contains("購物車是空的", orderNewHtml);
        Assert.Contains("(#", orderNewHtml);

        var productsResp = await client.GetAsync("/OrderNew/Products?specialOfferId=1");
        Assert.Equal(HttpStatusCode.OK, productsResp.StatusCode);
        using (var doc = JsonDocument.Parse(await productsResp.Content.ReadAsStringAsync()))
        {
            Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
            Assert.True(doc.RootElement.GetArrayLength() > 0);
            Assert.True(doc.RootElement[0].GetProperty("productId").GetInt32() > 0);
            Assert.False(string.IsNullOrWhiteSpace(doc.RootElement[0].GetProperty("productText").GetString()));
        }

        var customersInitHtml = await (await client.GetAsync("/Customers")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("搜尋「", customersInitHtml);

        var customersSearchResp = await client.GetAsync("/Customers?searched=true&city=Seattle");
        var customersSearchHtml = await customersSearchResp.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, customersSearchResp.StatusCode);
        Assert.Contains("搜尋「Seattle」的結果：共", WebUtility.HtmlDecode(customersSearchHtml));

        for (var reportType = 1; reportType <= 3; reportType++)
        {
            var reportResp = await client.GetAsync($"/SalesReport?reportType={reportType}");
            var reportHtml = await reportResp.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, reportResp.StatusCode);
            Assert.Contains("共 ", reportHtml);
            Assert.DoesNotContain("目前沒有報表資料", reportHtml);
        }
    }

    [Fact]
    [Trait("Category", "Adversarial")]
    public async Task LiveDatabase_SqlInjectionAndXssPayloads_ReturnZeroInjectedRowsAndKeepDatabaseIntact()
    {
        using var factory = CreateLiveFactory();
        using var client = factory.CreateClient();

        int initialOrderCount;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();
            initialOrderCount = await db.SalesOrderHeaders.AsNoTracking().CountAsync();
        }

        var sqli = "' OR '1'='1; DROP TABLE Sales.SalesOrderHeader; --";
        var xss = "<script>alert('live-xss')</script>";

        var ordersResp = await client.GetAsync(
            "/Orders?CustomerName=" + Uri.EscapeDataString(sqli) +
            "&SortBy=" + Uri.EscapeDataString("TotalDue; DROP TABLE Sales.SalesOrderHeader--"));
        var ordersHtml = await ordersResp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, ordersResp.StatusCode);
        Assert.Contains("共 0 筆", ordersHtml);
        Assert.DoesNotContain("SqlException", ordersHtml);

        var customersResp = await client.GetAsync(
            "/Customers?searched=true&name=" + Uri.EscapeDataString(sqli) +
            "&city=" + Uri.EscapeDataString(xss));
        var customersHtml = await customersResp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, customersResp.StatusCode);
        Assert.Contains("共 0 筆", WebUtility.HtmlDecode(customersHtml));
        Assert.DoesNotContain(xss, customersHtml);
        Assert.DoesNotContain("SqlException", customersHtml);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();
            var finalOrderCount = await db.SalesOrderHeaders.AsNoTracking().CountAsync();
            Assert.Equal(initialOrderCount, finalOrderCount);
        }
    }

    private static WebApplicationFactory<Program> CreateLiveFactory() =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
}
