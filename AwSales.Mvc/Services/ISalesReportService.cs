using AwSales.Mvc.Models;

namespace AwSales.Mvc.Services;

public interface ISalesReportService
{
    IReadOnlyList<SelectOptionItem> GetReportOptions();
    Task<SalesReportResultDto> GetReportAsync(int reportType, CancellationToken ct = default);
}
