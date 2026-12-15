namespace AwSales.Mvc.Data.Entities;

public class Store
{
    public int BusinessEntityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? SalesPersonId { get; set; }
    public string? Demographics { get; set; }
    public Guid Rowguid { get; set; }
    public DateTime ModifiedDate { get; set; }

    public SalesPerson? SalesPerson { get; set; }
}
