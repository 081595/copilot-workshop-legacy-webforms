namespace AwSales.Mvc.Models;

public sealed record SalesReportColumnDto(string Header, bool IsNumeric = false);

public sealed class SalesReportResultDto
{
    public int ReportType { get; init; }
    public string Title { get; init; } = string.Empty;
    public IReadOnlyList<SalesReportColumnDto> Columns { get; init; } = [];
    public IReadOnlyList<IReadOnlyList<object?>> Rows { get; init; } = [];
    public IReadOnlyList<SelectOptionItem> ReportOptions { get; init; } = [];
}
