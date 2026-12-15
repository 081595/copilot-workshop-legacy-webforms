using System.Net;
using System.Text.Json;
using Xunit;

namespace AwSales.Mvc.Tests.WebTests;

public sealed class MvcPagesContractTests
{
    [Theory]
    [InlineData("/", "首頁")]
    [InlineData("/Orders", "訂單查詢")]
    [InlineData("/Orders/Detail/1001", "訂單明細")]
    [InlineData("/OrderNew", "建立訂單")]
    [InlineData("/Customers", "客戶查詢")]
    [InlineData("/SalesReport", "銷售報表")]
    public async Task AllSixRoutes_RenderSharedLayoutAstryxAssetsSessionUserAndDialog(
        string route,
        string expectedHeading)
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var response = await client.GetAsync(route);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Adventure Works 銷售管理系統", html);
        Assert.Contains("登入人員：sales01", html);
        Assert.Contains("2008 Adventure Works Cycles 內部系統 v2.3", html);
        Assert.Contains("astryx-tokens.css", html);
        Assert.Contains("astryx-components.css", html);
        Assert.Contains("astryx-dialog.js", html);
        Assert.Contains("<dialog id=\"ax-confirm-dialog\" class=\"ax-dialog\"", html);
        Assert.Contains("ax-nav-link--active", html);
        Assert.Contains(expectedHeading, html);
    }

    [Theory]
    [InlineData("/css/astryx-tokens.css", "--ax-")]
    [InlineData("/css/astryx-components.css", ".ax-dialog")]
    [InlineData("/js/astryx-dialog.js", "ax-confirm-dialog")]
    [InlineData("/js/order-new.js", "data-offer-select")]
    public async Task StaticAssets_AreServedSuccessfully(string path, string expectedToken)
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var response = await client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(expectedToken, body);
    }

    [Fact]
    public async Task HomeIndex_DisplaysStatsAndRecentOrdersLinks()
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("31465", html);
        Assert.Contains("42", html);
        Assert.Contains("2014/06/30", html);
        Assert.Contains("最近 10 筆訂單", html);
        Assert.Contains("SO1001", html);
        Assert.Contains("/Orders/Detail/1001", html);
        Assert.Contains("1,234.56", html);
        Assert.Contains("In process", html);
    }

    [Fact]
    public async Task HomeError_ReturnsFriendlyErrorView()
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var response = await client.GetAsync("/Home/Error");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Adventure Works 銷售管理系統", html);
        Assert.DoesNotContain("StackTrace", html);
    }

    [Fact]
    public async Task OrdersIndex_RendersFiltersRowStylesSortingPaginationAndDateValidation()
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var response = await client.GetAsync(
            "/Orders?Status=1&CustomerName=Adams&SalesPersonId=274&SortBy=TotalDue&SortDir=asc&Page=2");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("共 45 筆", html);
        Assert.Contains("ax-row--in-process", html);
        Assert.Contains("ax-row--cancelled", html);
        Assert.Contains("data-sort-dir=\"asc\"", html);
        Assert.Contains("ax-pagination", html);
        Assert.Contains("CustomerName=Adams", html);
        Assert.Contains("SalesPersonId=274", html);
        Assert.NotNull(factory.OrderService.LastSearchQuery);
        Assert.Equal((byte)1, factory.OrderService.LastSearchQuery!.Status);
        Assert.Equal("Adams", factory.OrderService.LastSearchQuery.CustomerName);
        Assert.Equal(274, factory.OrderService.LastSearchQuery.SalesPersonId);

        var invalidDateResponse = await client.GetAsync("/Orders?FromDate=invalid-date");
        var invalidDateHtml = await invalidDateResponse.Content.ReadAsStringAsync();
        var invalidDateText = WebUtility.HtmlDecode(invalidDateHtml);

        Assert.Equal(HttpStatusCode.OK, invalidDateResponse.StatusCode);
        Assert.Contains("日期格式不正確", invalidDateText);
        Assert.Contains("ax-input--error", invalidDateHtml);
    }

    [Fact]
    public async Task OrderDetail_SupportsRouteAndQueryIdMissingOrderAndStatusUpdateFlow()
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var routeResponse = await client.GetAsync("/Orders/Detail/1001");
        var routeHtml = await routeResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, routeResponse.StatusCode);
        Assert.Contains("SO1001", routeHtml);
        Assert.Contains("Jordan Adams (#11000)", routeHtml);
        Assert.Contains("123 Main St, Seattle 98101", routeHtml);
        Assert.Contains("XRQ - TRUCK GROUND", routeHtml);
        Assert.Contains("BK-M82S-38", routeHtml);
        Assert.Contains("Mountain-100 Silver, 38", routeHtml);
        Assert.Contains("1,100.00", routeHtml);
        Assert.Contains("data-ax-confirm-title=\"確認變更訂單狀態\"", routeHtml);
        Assert.Contains("data-ax-confirm-select=\"#newStatus\"", routeHtml);
        Assert.Contains("回訂單查詢", routeHtml);

        var queryResponse = await client.GetAsync("/Orders/Detail?id=1001");
        Assert.Equal(HttpStatusCode.OK, queryResponse.StatusCode);
        Assert.Contains("SO1001", await queryResponse.Content.ReadAsStringAsync());

        var missingResponse = await client.GetAsync("/Orders/Detail/999999");
        var missingHtml = await missingResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, missingResponse.StatusCode);
        Assert.Contains("找不到訂單 999999", WebUtility.HtmlDecode(missingHtml));

        var token = AntiForgeryHelper.ExtractToken(routeHtml);
        var postResponse = await client.PostAsync(
            "/Orders/UpdateStatus",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["id"] = "1001",
                ["status"] = "2"
            }));

        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);
        Assert.Equal("/Orders/Detail/1001", postResponse.Headers.Location?.OriginalString);
        Assert.Equal((byte)2, factory.OrderService.Order1001Status);

        var afterRedirect = await client.GetAsync(postResponse.Headers.Location);
        var afterHtml = await afterRedirect.Content.ReadAsStringAsync();
        Assert.Contains("狀態已更新為 已核准", WebUtility.HtmlDecode(afterHtml));
        Assert.Contains("Approved", afterHtml);
    }

    [Fact]
    public async Task OrderNew_ProductsEndpointAndCartAddRemoveSubmitFlowWorkEndToEnd()
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var initialResponse = await client.GetAsync("/OrderNew");
        var initialHtml = await initialResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, initialResponse.StatusCode);
        Assert.Contains("購物車是空的", initialHtml);
        Assert.Contains("data-offer-select", initialHtml);
        Assert.Contains("data-product-select", initialHtml);
        Assert.Contains("order-new.js", initialHtml);
        Assert.Contains("data-ax-confirm-title=\"確認送出訂單\"", initialHtml);
        Assert.Contains("data-ax-confirm-summary", initialHtml);

        var productsResponse = await client.GetAsync("/OrderNew/Products?specialOfferId=2");
        Assert.Equal(HttpStatusCode.OK, productsResponse.StatusCode);
        using (var doc = JsonDocument.Parse(await productsResponse.Content.ReadAsStringAsync()))
        {
            Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
            Assert.Equal(1, doc.RootElement.GetArrayLength());
            var first = doc.RootElement[0];
            Assert.Equal(772, first.GetProperty("productId").GetInt32());
            Assert.Contains("Road-250 Black, 44", first.GetProperty("productText").GetString());
        }

        var token = AntiForgeryHelper.ExtractToken(initialHtml);
        var emptySubmit = await client.PostAsync(
            "/OrderNew/Submit",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["customerId"] = "11000",
                ["shipMethodId"] = "1",
                ["specialOfferId"] = "1"
            }));
        var emptySubmitHtml = await emptySubmit.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, emptySubmit.StatusCode);
        Assert.Contains("請先加入產品", WebUtility.HtmlDecode(emptySubmitHtml));

        token = AntiForgeryHelper.ExtractToken(emptySubmitHtml);
        var badQty = await client.PostAsync(
            "/OrderNew/AddItem",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["customerId"] = "11000",
                ["shipMethodId"] = "1",
                ["specialOfferId"] = "1",
                ["productId"] = "771",
                ["qty"] = "0"
            }));
        Assert.Equal(HttpStatusCode.OK, badQty.StatusCode);
        Assert.Contains("數量必須是正整數", WebUtility.HtmlDecode(await badQty.Content.ReadAsStringAsync()));

        token = AntiForgeryHelper.ExtractToken(await (await client.GetAsync("/OrderNew")).Content.ReadAsStringAsync());
        var addFirst = await client.PostAsync(
            "/OrderNew/AddItem",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["customerId"] = "11000",
                ["shipMethodId"] = "1",
                ["specialOfferId"] = "1",
                ["productId"] = "771",
                ["qty"] = "2"
            }));
        Assert.Equal(HttpStatusCode.Redirect, addFirst.StatusCode);

        var afterFirstHtml = await (await client.GetAsync(addFirst.Headers.Location)).Content.ReadAsStringAsync();
        token = AntiForgeryHelper.ExtractToken(afterFirstHtml);
        var addSecond = await client.PostAsync(
            "/OrderNew/AddItem",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["customerId"] = "11000",
                ["shipMethodId"] = "1",
                ["specialOfferId"] = "1",
                ["productId"] = "771",
                ["qty"] = "1"
            }));
        Assert.Equal(HttpStatusCode.Redirect, addSecond.StatusCode);

        var withTwoRowsHtml = await (await client.GetAsync(addSecond.Headers.Location)).Content.ReadAsStringAsync();
        Assert.Contains("共 2 筆", withTwoRowsHtml);
        Assert.Contains("data-ax-confirm-title=\"移除購物車項目\"", withTwoRowsHtml);
        Assert.Contains("data-ax-confirm-variant=\"danger\"", withTwoRowsHtml);
        Assert.Contains("900.00", withTwoRowsHtml);
        Assert.Contains("45.00", withTwoRowsHtml);
        Assert.Contains("50.00", withTwoRowsHtml);
        Assert.Contains("995.00", withTwoRowsHtml);

        token = AntiForgeryHelper.ExtractToken(withTwoRowsHtml);
        var removeRow = await client.PostAsync(
            "/OrderNew/RemoveItem",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["index"] = "0",
                ["customerId"] = "11000",
                ["shipMethodId"] = "1",
                ["specialOfferId"] = "1"
            }));
        Assert.Equal(HttpStatusCode.Redirect, removeRow.StatusCode);

        var afterRemoveHtml = await (await client.GetAsync(removeRow.Headers.Location)).Content.ReadAsStringAsync();
        Assert.Contains("共 1 筆", afterRemoveHtml);
        Assert.Contains("300.00", afterRemoveHtml);

        token = AntiForgeryHelper.ExtractToken(afterRemoveHtml);
        var submitResponse = await client.PostAsync(
            "/OrderNew/Submit",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["customerId"] = "11000",
                ["shipMethodId"] = "1",
                ["specialOfferId"] = "1"
            }));

        Assert.Equal(HttpStatusCode.Redirect, submitResponse.StatusCode);
        Assert.Equal("/Orders/Detail/90001", submitResponse.Headers.Location?.OriginalString);
        Assert.Equal(1, factory.OrderService.CreateOrderCallCount);
        Assert.NotNull(factory.OrderService.LastCreateOrderRequest);
        Assert.Single(factory.OrderService.LastCreateOrderRequest!.Items);

        var afterSubmitOrderNewHtml = await (await client.GetAsync("/OrderNew")).Content.ReadAsStringAsync();
        Assert.Contains("購物車是空的", afterSubmitOrderNewHtml);
    }

    [Fact]
    public async Task CustomersIndex_SkipsInitialQueryAndRendersSevenColumnsOnSearch()
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var initialResponse = await client.GetAsync("/Customers");
        var initialHtml = await initialResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, initialResponse.StatusCode);
        Assert.Equal(0, factory.CustomerService.SearchCallCount);
        Assert.DoesNotContain("搜尋「", initialHtml);

        var searchResponse = await client.GetAsync("/Customers?searched=true&name=Adams&email=adams&city=Seattle");
        var searchHtml = await searchResponse.Content.ReadAsStringAsync();
        var searchText = WebUtility.HtmlDecode(searchHtml);

        Assert.Equal(HttpStatusCode.OK, searchResponse.StatusCode);
        Assert.Equal(1, factory.CustomerService.SearchCallCount);
        Assert.Contains("搜尋「AdamsadamsSeattle」的結果：共 1 筆", searchText);
        Assert.Contains("11000", searchHtml);
        Assert.Contains("Jordan", searchHtml);
        Assert.Contains("Adams", searchHtml);
        Assert.Contains("jordan.adams@adventure-works.com", searchHtml);
        Assert.Contains("555-0100", searchHtml);
        Assert.Contains("Seattle", searchHtml);
        Assert.Contains("United States", searchHtml);
    }

    [Theory]
    [InlineData("/SalesReport", "業務員年度銷售 (會計年度 2002-2004)", "300,000.00")]
    [InlineData("/SalesReport?reportType=1", "業務員年度銷售 (會計年度 2002-2004)", "100,000.00")]
    [InlineData("/SalesReport?reportType=2", "業務員業績與地區", "4,251,368.55")]
    [InlineData("/SalesReport?reportType=3", "門市清單", "A Bike Store")]
    public async Task SalesReportIndex_RendersAllThreeReportTypes(
        string url,
        string expectedTitle,
        string expectedCell)
    {
        using var factory = new OfflineWebApplicationFactory();
        using var client = factory.CreateStatefulClient();

        var response = await client.GetAsync(url);
        var html = await response.Content.ReadAsStringAsync();
        var decoded = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(expectedTitle, decoded);
        Assert.Contains(expectedCell, decoded);
        Assert.Contains("共 1 筆", decoded);
    }
}
