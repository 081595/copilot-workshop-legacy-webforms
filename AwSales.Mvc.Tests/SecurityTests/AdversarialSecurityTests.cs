using System.Net;
using AwSales.Mvc.Models;
using AwSales.Mvc.Tests.WebTests;
using Xunit;

namespace AwSales.Mvc.Tests.SecurityTests;

[Trait("Category", "Adversarial")]
public sealed class AdversarialSecurityTests
{
    [Theory]
    [InlineData("/Orders/UpdateStatus", "id=1001&status=2")]
    [InlineData("/OrderNew/AddItem", "customerId=11000&shipMethodId=1&specialOfferId=1&productId=771&qty=1")]
    [InlineData("/OrderNew/RemoveItem", "index=0&customerId=11000&shipMethodId=1&specialOfferId=1")]
    [InlineData("/OrderNew/Submit", "customerId=11000&shipMethodId=1&specialOfferId=1")]
    public async Task AllPostEndpoints_WithoutAntiForgeryToken_Return400BadRequest(
        string endpoint,
        string formBody)
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        using var content = new StringContent(formBody, System.Text.Encoding.UTF8, "application/x-www-form-urlencoded");
        var response = await client.PostAsync(endpoint, content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, factory.OrderService.UpdateStatusCallCount);
        Assert.Equal(0, factory.OrderService.CreateOrderCallCount);
    }

    [Theory]
    [InlineData("/Orders/UpdateStatus")]
    [InlineData("/OrderNew/AddItem")]
    [InlineData("/OrderNew/RemoveItem")]
    [InlineData("/OrderNew/Submit")]
    public async Task AllPostEndpoints_WithForgedAntiForgeryToken_Return400BadRequest(string endpoint)
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var response = await client.PostAsync(
            endpoint,
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = "forged-invalid-token-value",
                ["id"] = "1001",
                ["status"] = "2",
                ["index"] = "0"
            }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CustomersSearch_XssPayloads_AreHtmlEncodedAndNeverRenderedRaw()
    {
        using var factory = new OfflineWebApplicationFactory();
        factory.CustomerService.Results =
        [
            new CustomerListItemDto
            {
                BusinessEntityId = 1,
                FirstName = "<script>alert('db')</script>",
                LastName = "Tester",
                EmailAddress = "\"><img src=x onerror=alert(1)>",
                City = "Seattle",
                CountryRegionName = "US"
            }
        ];
        using var client = factory.CreateStatefulClient();

        var url = "/Customers?searched=true" +
                  "&name=" + Uri.EscapeDataString("<script>alert('xss')</script>") +
                  "&email=" + Uri.EscapeDataString("<img src=x onerror=alert(1)>") +
                  "&city=" + Uri.EscapeDataString("\"><svg/onload=alert(2)>");

        var response = await client.GetAsync(url);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("<script>alert('xss')</script>", html);
        Assert.DoesNotContain("<script>alert('db')</script>", html);
        Assert.DoesNotContain("<img src=x onerror=alert(1)>", html);
        Assert.DoesNotContain("<svg/onload=alert(2)>", html);
        Assert.Contains("&lt;script&gt;alert", html);
    }

    [Fact]
    public async Task OrdersAndOrderDetail_XssAndSqlInjectionPayloads_AreEncodedAndNormalizedSafely()
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var sqliPayload = "' OR '1'='1; DROP TABLE Sales.SalesOrderHeader; --";
        var xssPayload = "<script>alert('order')</script>";

        var ordersUrl = "/Orders?CustomerName=" + Uri.EscapeDataString(sqliPayload) +
                        "&FromDate=" + Uri.EscapeDataString(xssPayload) +
                        "&SortBy=" + Uri.EscapeDataString("OrderDate; DROP TABLE Sales.SalesOrderHeader--") +
                        "&SortDir=" + Uri.EscapeDataString("desc; SELECT 1");

        var ordersResponse = await client.GetAsync(ordersUrl);
        var ordersHtml = await ordersResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, ordersResponse.StatusCode);
        Assert.DoesNotContain(xssPayload, ordersHtml);
        Assert.Contains("日期格式不正確", WebUtility.HtmlDecode(ordersHtml));
        Assert.DoesNotContain("StackTrace", ordersHtml);

        var detailResponse = await client.GetAsync("/Orders/Detail?id=" + Uri.EscapeDataString(xssPayload));
        var detailHtml = await detailResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        Assert.DoesNotContain(xssPayload, detailHtml);
        Assert.Contains("找不到訂單", WebUtility.HtmlDecode(detailHtml));
    }

    [Theory]
    [InlineData("/Orders/Detail/0")]
    [InlineData("/Orders/Detail/-1")]
    [InlineData("/Orders/Detail/not-a-number")]
    [InlineData("/Orders/Detail/2147483647")]
    public async Task OrderDetail_InvalidIds_ShowNotFoundWithoutLeakingStackTrace(string url)
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var response = await client.GetAsync(url);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("找不到訂單", WebUtility.HtmlDecode(html));
        Assert.DoesNotContain("System.", html);
        Assert.DoesNotContain("StackTrace", html);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("7")]
    [InlineData("255")]
    public async Task UpdateStatus_InvalidStatusByte_RejectsWithoutCallingService(string invalidStatus)
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var detailHtml = await (await client.GetAsync("/Orders/Detail/1001")).Content.ReadAsStringAsync();
        var token = AntiForgeryHelper.ExtractToken(detailHtml);

        var postResponse = await client.PostAsync(
            "/Orders/UpdateStatus",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["id"] = "1001",
                ["status"] = invalidStatus
            }));

        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);
        Assert.Equal(0, factory.OrderService.UpdateStatusCallCount);

        var redirectedHtml = await (await client.GetAsync(postResponse.Headers.Location)).Content.ReadAsStringAsync();
        Assert.Contains("訂單狀態無效", WebUtility.HtmlDecode(redirectedHtml));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("999999")]
    [InlineData("1.5")]
    [InlineData("<script>alert(1)</script>")]
    public async Task OrderNewAddItem_InvalidOrMaliciousQty_ShowsFriendlyValidationError(string badQty)
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var pageHtml = await (await client.GetAsync("/OrderNew")).Content.ReadAsStringAsync();
        var token = AntiForgeryHelper.ExtractToken(pageHtml);

        var postResponse = await client.PostAsync(
            "/OrderNew/AddItem",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["customerId"] = "11000",
                ["shipMethodId"] = "1",
                ["specialOfferId"] = "1",
                ["productId"] = "771",
                ["qty"] = badQty
            }));

        var html = await postResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
        Assert.Contains("數量必須是正整數", WebUtility.HtmlDecode(html));
        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.DoesNotContain("OverflowException", html);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("9999")]
    public async Task OrderNewRemoveItem_OutOfBoundsIndex_RedirectsSafelyWithoutCrash(string badIndex)
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var pageHtml = await (await client.GetAsync("/OrderNew")).Content.ReadAsStringAsync();
        var token = AntiForgeryHelper.ExtractToken(pageHtml);

        var postResponse = await client.PostAsync(
            "/OrderNew/RemoveItem",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["index"] = badIndex,
                ["customerId"] = "11000",
                ["shipMethodId"] = "1",
                ["specialOfferId"] = "1"
            }));

        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Orders")]
    [InlineData("/Orders/Detail/1001")]
    [InlineData("/OrderNew")]
    [InlineData("/Customers?searched=true&name=test")]
    [InlineData("/SalesReport?reportType=1")]
    public async Task AllPages_WhenServiceThrowsException_NeverLeakInternalExceptionDetails(string route)
    {
        const string secretDetail = "SECRET_SQL_SERVER_CONNECTION_DETAIL_99123";
        using var factory = new OfflineWebApplicationFactory();
        var boom = new InvalidOperationException(secretDetail);
        factory.OrderService.NextException = boom;
        factory.CustomerService.NextException = boom;
        factory.SalesReportService.NextException = boom;

        using var client = factory.CreateStatefulClient();
        var response = await client.GetAsync(route);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("ax-alert--error", html);
        Assert.DoesNotContain(secretDetail, html);
        Assert.DoesNotContain("InvalidOperationException", html);
        Assert.DoesNotContain("StackTrace", html);
    }
}
