namespace AwSales.Mvc.Data.Entities;

public class VIndividualCustomer
{
    public int BusinessEntityId { get; set; }
    public string? Title { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string? Suffix { get; set; }
    public string? PhoneNumber { get; set; }
    public string? PhoneNumberType { get; set; }
    public string? EmailAddress { get; set; }
    public int EmailPromotion { get; set; }
    public string AddressType { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string StateProvinceName { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string CountryRegionName { get; set; } = string.Empty;
    public string? Demographics { get; set; }
}
