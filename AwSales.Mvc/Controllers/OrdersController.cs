using System.Globalization;
using AwSales.Mvc.Models;
using AwSales.Mvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace AwSales.Mvc.Controllers;

public sealed class OrdersController : Controller
{
    private const int DefaultPageSize = 20;

    private readonly IOrderService _orderService;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(IOrderService orderService, ILogger<OrdersController> logger)
    {
        _orderService = orderService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] OrderSearchQuery? query, CancellationToken ct)
    {
        var effectiveQuery = query ?? new OrderSearchQuery();
        effectiveQuery.Page = effectiveQuery.Page < 1 ? 1 : effectiveQuery.Page;
        effectiveQuery.PageSize = DefaultPageSize;

        try
        {
            var result = await _orderService.SearchOrdersAsync(effectiveQuery, ct);
            return View(new OrderIndexViewModel
            {
                Query = effectiveQuery,
                Result = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查詢訂單列表失敗");
            return View(new OrderIndexViewModel
            {
                Query = effectiveQuery,
                Result = new OrderSearchResultDto
                {
                    Page = 1,
                    PageSize = DefaultPageSize,
                    StatusOptions = OrderStatusCatalog.GetStatusOptions(includeAll: true),
                    SalesPersons = [new(string.Empty, "(全部)")]
                },
                ErrorMessage = "查詢訂單時發生錯誤，請稍後再試。"
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Detail(int? id, CancellationToken ct)
    {
        var rawId = RouteData.Values["id"]?.ToString()
            ?? Request.Query["id"].FirstOrDefault();

        if (!id.HasValue || id.Value <= 0)
        {
            var displayId = id.HasValue
                ? id.Value.ToString(CultureInfo.InvariantCulture)
                : (string.IsNullOrWhiteSpace(rawId) ? "0" : rawId);

            return View(new OrderDetailViewModel
            {
                NotFoundMessage = $"找不到訂單 {displayId}",
                StatusMessage = TempData["StatusMessage"] as string,
                ErrorMessage = TempData["ErrorMessage"] as string
            });
        }

        try
        {
            var order = await _orderService.GetOrderDetailAsync(id.Value, ct);
            if (order is null)
            {
                return View(new OrderDetailViewModel
                {
                    NotFoundMessage = $"找不到訂單 {id.Value}",
                    StatusMessage = TempData["StatusMessage"] as string,
                    ErrorMessage = TempData["ErrorMessage"] as string
                });
            }

            return View(new OrderDetailViewModel
            {
                Order = order,
                StatusOptions = OrderStatusCatalog.GetStatusOptions(),
                StatusMessage = TempData["StatusMessage"] as string,
                ErrorMessage = TempData["ErrorMessage"] as string
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "載入訂單明細失敗，訂單編號 {OrderId}", id.Value);
            return View(new OrderDetailViewModel
            {
                ErrorMessage = "無法載入訂單明細，請稍後再試。"
            });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, byte status, CancellationToken ct)
    {
        if (id <= 0)
        {
            return RedirectToAction(nameof(Detail), new { id });
        }

        if (!OrderStatusCatalog.IsValidStatus(status))
        {
            TempData["ErrorMessage"] = "訂單狀態無效，請選擇有效的狀態。";
            return RedirectToAction(nameof(Detail), new { id });
        }

        try
        {
            var updated = await _orderService.UpdateOrderStatusAsync(id, status, ct);
            if (!updated)
            {
                return RedirectToAction(nameof(Detail), new { id });
            }

            TempData["StatusMessage"] = $"狀態已更新為 {OrderStatusCatalog.GetStatusText(status)}";
            return RedirectToAction(nameof(Detail), new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "更新訂單狀態失敗，訂單編號 {OrderId}，目標狀態 {Status}", id, status);
            TempData["ErrorMessage"] = "更新訂單狀態時發生錯誤，請稍後再試。";
            return RedirectToAction(nameof(Detail), new { id });
        }
    }
}

public sealed class OrderIndexViewModel
{
    public OrderSearchQuery Query { get; init; } = new();
    public OrderSearchResultDto Result { get; init; } = new();
    public string? ErrorMessage { get; init; }
}

public sealed class OrderDetailViewModel
{
    public OrderDetailDto? Order { get; init; }
    public IReadOnlyList<SelectOptionItem> StatusOptions { get; init; } = [];
    public string? NotFoundMessage { get; init; }
    public string? StatusMessage { get; init; }
    public string? ErrorMessage { get; init; }
}

public static class OrderBadgeHelper
{
    public static string GetStatusBadgeClass(byte status) => status switch
    {
        1 => "ax-badge--orange",
        2 => "ax-badge--info",
        3 => "ax-badge--warning",
        4 => "ax-badge--danger",
        5 => "ax-badge--success",
        6 => "ax-badge--neutral",
        _ => "ax-badge--neutral"
    };
}
