using AwSales.Mvc.Data;
using AwSales.Mvc.Models;
using Microsoft.EntityFrameworkCore;

namespace AwSales.Mvc.Services;

public sealed class CustomerService : ICustomerService
{
    private const int MaxResults = 200;
    private readonly AdventureWorksDbContext _db;

    public CustomerService(AdventureWorksDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CustomerListItemDto>> SearchCustomersAsync(
        CustomerSearchQuery query,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var customers = _db.VIndividualCustomers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrEmpty(query.Name))
        {
            var name = query.Name;
            customers = customers.Where(c =>
                c.FirstName.Contains(name) || c.LastName.Contains(name));
        }

        if (!string.IsNullOrEmpty(query.Email))
        {
            var email = query.Email;
            customers = customers.Where(c =>
                c.EmailAddress != null && c.EmailAddress.Contains(email));
        }

        if (!string.IsNullOrEmpty(query.City))
        {
            var city = query.City;
            customers = customers.Where(c => c.City.Contains(city));
        }

        return await customers
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .Take(MaxResults)
            .Select(c => new CustomerListItemDto
            {
                BusinessEntityId = c.BusinessEntityId,
                FirstName = c.FirstName,
                LastName = c.LastName,
                EmailAddress = c.EmailAddress,
                PhoneNumber = c.PhoneNumber,
                City = c.City,
                CountryRegionName = c.CountryRegionName
            })
            .ToListAsync(ct);
    }
}
