using AwSales.Mvc.Data;
using AwSales.Mvc.Models;
using Microsoft.EntityFrameworkCore;

namespace AwSales.Mvc.Services;

public sealed class SalesReportService : ISalesReportService
{
    private static readonly IReadOnlyList<SelectOptionItem> ReportOptions =
    [
        new("1", "業務員年度銷售 (會計年度 2002-2004)"),
        new("2", "業務員業績與地區"),
        new("3", "門市清單")
    ];

    private readonly AdventureWorksDbContext _db;

    public SalesReportService(AdventureWorksDbContext db)
    {
        _db = db;
    }

    public IReadOnlyList<SelectOptionItem> GetReportOptions() => ReportOptions;

    public async Task<SalesReportResultDto> GetReportAsync(int reportType, CancellationToken ct = default)
    {
        return reportType switch
        {
            2 => await GetSalesPersonPerformanceReportAsync(ct),
            3 => await GetStoreListReportAsync(ct),
            _ => await GetFiscalYearReportAsync(ct)
        };
    }

    private async Task<SalesReportResultDto> GetFiscalYearReportAsync(CancellationToken ct)
    {
        var data = await _db.VSalesPersonSalesByFiscalYears
            .AsNoTracking()
            .OrderBy(r => r.SalesTerritory)
            .ThenBy(r => r.FullName)
            .ToListAsync(ct);

        IReadOnlyList<SalesReportColumnDto> columns =
        [
            new("業務員"),
            new("職稱"),
            new("地區"),
            new("2002", IsNumeric: true),
            new("2003", IsNumeric: true),
            new("2004", IsNumeric: true)
        ];

        var rows = data
            .Select(r => (IReadOnlyList<object?>)[r.FullName, r.JobTitle, r.SalesTerritory, r.Year2002, r.Year2003, r.Year2004])
            .ToList();

        return new SalesReportResultDto
        {
            ReportType = 1,
            Title = "業務員年度銷售 (會計年度 2002-2004)",
            Columns = columns,
            Rows = rows,
            ReportOptions = ReportOptions
        };
    }

    private async Task<SalesReportResultDto> GetSalesPersonPerformanceReportAsync(CancellationToken ct)
    {
        var data = await _db.VSalesPeople
            .AsNoTracking()
            .OrderByDescending(r => r.SalesYtd)
            .ToListAsync(ct);

        IReadOnlyList<SalesReportColumnDto> columns =
        [
            new("業務員"),
            new("職稱"),
            new("地區"),
            new("區域"),
            new("配額", IsNumeric: true),
            new("今年業績", IsNumeric: true),
            new("去年業績", IsNumeric: true)
        ];

        var rows = data
            .Select(r => (IReadOnlyList<object?>)[
                $"{r.FirstName} {r.LastName}",
                r.JobTitle,
                r.TerritoryName,
                r.TerritoryGroup,
                r.SalesQuota,
                r.SalesYtd,
                r.SalesLastYear
            ])
            .ToList();

        return new SalesReportResultDto
        {
            ReportType = 2,
            Title = "業務員業績與地區",
            Columns = columns,
            Rows = rows,
            ReportOptions = ReportOptions
        };
    }

    private async Task<SalesReportResultDto> GetStoreListReportAsync(CancellationToken ct)
    {
        var data = await _db.VStoreWithAddresses
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Take(100)
            .ToListAsync(ct);

        IReadOnlyList<SalesReportColumnDto> columns =
        [
            new("門市"),
            new("地址類型"),
            new("地址"),
            new("城市"),
            new("州省"),
            new("國家")
        ];

        var rows = data
            .Select(r => (IReadOnlyList<object?>)[
                r.Name,
                r.AddressType,
                r.AddressLine1,
                r.City,
                r.StateProvinceName,
                r.CountryRegionName
            ])
            .ToList();

        return new SalesReportResultDto
        {
            ReportType = 3,
            Title = "門市清單",
            Columns = columns,
            Rows = rows,
            ReportOptions = ReportOptions
        };
    }
}
