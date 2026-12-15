using AwSales.Mvc.Models;
using AwSales.Mvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace AwSales.Mvc.Controllers;

public sealed class SalesReportController : Controller
{
    private readonly ISalesReportService _salesReportService;
    private readonly ILogger<SalesReportController> _logger;

    public SalesReportController(
        ISalesReportService salesReportService,
        ILogger<SalesReportController> logger)
    {
        _salesReportService = salesReportService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int reportType = 1, CancellationToken ct = default)
    {
        try
        {
            var report = await _salesReportService.GetReportAsync(reportType, ct);

            return View(new SalesReportViewModel
            {
                ReportType = report.ReportType,
                Title = report.Title,
                Columns = report.Columns,
                Rows = report.Rows,
                ReportOptions = report.ReportOptions
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "載入銷售報表 {ReportType} 失敗", reportType);

            return View(new SalesReportViewModel
            {
                ReportType = reportType is 2 or 3 ? reportType : 1,
                ReportOptions = _salesReportService.GetReportOptions(),
                ErrorMessage = "載入銷售報表時發生錯誤，請稍後再試。"
            });
        }
    }
}

public sealed class SalesReportViewModel
{
    public int ReportType { get; init; } = 1;
    public string Title { get; init; } = string.Empty;
    public IReadOnlyList<SalesReportColumnDto> Columns { get; init; } = [];
    public IReadOnlyList<IReadOnlyList<object?>> Rows { get; init; } = [];
    public IReadOnlyList<SelectOptionItem> ReportOptions { get; init; } = [];
    public string? ErrorMessage { get; init; }
}
