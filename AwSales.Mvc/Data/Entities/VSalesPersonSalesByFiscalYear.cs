namespace AwSales.Mvc.Data.Entities;

public class VSalesPersonSalesByFiscalYear
{
    public int? SalesPersonId { get; set; }
    public string? FullName { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string SalesTerritory { get; set; } = string.Empty;
    public decimal? Year2002 { get; set; }
    public decimal? Year2003 { get; set; }
    public decimal? Year2004 { get; set; }
}
