namespace AwSales.Mvc.Models;

public sealed class CustomerSearchQuery
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? City { get; set; }
}

public sealed class CustomerListItemDto
{
    public int BusinessEntityId { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string? EmailAddress { get; init; }
    public string? PhoneNumber { get; init; }
    public string City { get; init; } = string.Empty;
    public string CountryRegionName { get; init; } = string.Empty;
}
