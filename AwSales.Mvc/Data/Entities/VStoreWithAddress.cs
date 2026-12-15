namespace AwSales.Mvc.Data.Entities;

public class VStoreWithAddress
{
    public int BusinessEntityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AddressType { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string StateProvinceName { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string CountryRegionName { get; set; } = string.Empty;
}
