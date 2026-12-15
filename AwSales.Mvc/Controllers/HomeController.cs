using System.Diagnostics;
using AwSales.Mvc.Models;
using AwSales.Mvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace AwSales.Mvc.Controllers;

public sealed class HomeController : Controller
{
    private readonly IOrderService _orderService;
    private readonly ILogger<HomeController> _logger;

    public HomeController(IOrderService orderService, ILogger<HomeController> logger)
    {
        _orderService = orderService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        try
        {
            var summary = await _orderService.GetDashboardAsync(ct);
            return View(new HomeDashboardViewModel
            {
                Summary = summary
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "載入首頁訂單摘要失敗");
            return View(new HomeDashboardViewModel
            {
                ErrorMessage = "無法載入訂單摘要，請稍後再試。"
            });
        }
    }

    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}

public sealed class HomeDashboardViewModel
{
    public DashboardSummaryDto? Summary { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed class ErrorViewModel
{
    public string? RequestId { get; init; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
