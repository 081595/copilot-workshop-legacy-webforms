using AwSales.Mvc.Models;

namespace AwSales.Mvc.Services;

public interface IOrderService
{
    Task<DashboardSummaryDto> GetDashboardAsync(CancellationToken ct = default);

    Task<OrderSearchResultDto> SearchOrdersAsync(
        OrderSearchQuery query,
        CancellationToken ct = default);

    Task<OrderDetailDto?> GetOrderDetailAsync(int orderId, CancellationToken ct = default);

    Task<bool> UpdateOrderStatusAsync(int orderId, byte status, CancellationToken ct = default);

    Task<NewOrderFormOptionsDto> GetNewOrderFormOptionsAsync(
        int? specialOfferId = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<SelectOptionItem>> GetProductsByOfferAsync(
        int specialOfferId,
        CancellationToken ct = default);

    Task<ProductOfferInfoDto?> GetProductForCartAsync(
        int productId,
        int specialOfferId,
        CancellationToken ct = default);

    Task<int> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default);
}
