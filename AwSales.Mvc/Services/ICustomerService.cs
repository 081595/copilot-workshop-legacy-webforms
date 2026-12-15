using AwSales.Mvc.Models;

namespace AwSales.Mvc.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerListItemDto>> SearchCustomersAsync(
        CustomerSearchQuery query,
        CancellationToken ct = default);
}
