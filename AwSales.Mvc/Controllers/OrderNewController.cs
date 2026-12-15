using System.Globalization;
using AwSales.Mvc.Models;
using AwSales.Mvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace AwSales.Mvc.Controllers;

public sealed class OrderNewController : Controller
{
    private readonly IOrderService _orderService;
    private readonly ICartService _cartService;
    private readonly ILogger<OrderNewController> _logger;

    public OrderNewController(
        IOrderService orderService,
        ICartService cartService,
        ILogger<OrderNewController> logger)
    {
        _orderService = orderService;
        _cartService = cartService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        int? customerId,
        int? shipMethodId,
        int? specialOfferId,
        CancellationToken ct = default)
    {
        var model = await BuildViewModelAsync(
            customerId,
            shipMethodId,
            specialOfferId,
            selectedProductId: null,
            quantity: "1",
            errorMessage: null,
            ct: ct);

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Products(int specialOfferId, CancellationToken ct = default)
    {
        if (specialOfferId <= 0)
        {
            return Json(Array.Empty<object>());
        }

        try
        {
            var products = await _orderService.GetProductsByOfferAsync(specialOfferId, ct);
            var payload = products
                .Select(p => new
                {
                    productId = int.TryParse(p.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
                        ? id
                        : 0,
                    productText = p.Text
                })
                .ToList();

            return Json(payload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "載入促銷方案 {SpecialOfferId} 產品清單失敗", specialOfferId);
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                error = "無法載入產品清單，請稍後再試。"
            });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddItem(AddCartItemInput input, CancellationToken ct = default)
    {
        var rawQty = input.Qty ?? string.Empty;
        if (!short.TryParse(rawQty.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var qty) || qty <= 0)
        {
            var invalidQtyModel = await BuildViewModelAsync(
                input.CustomerId,
                input.ShipMethodId,
                input.SpecialOfferId,
                input.ProductId,
                rawQty,
                "數量必須是正整數",
                ct);
            return View(nameof(Index), invalidQtyModel);
        }

        if (!input.ProductId.HasValue || input.ProductId.Value <= 0)
        {
            var missingProductModel = await BuildViewModelAsync(
                input.CustomerId,
                input.ShipMethodId,
                input.SpecialOfferId,
                input.ProductId,
                rawQty,
                "請選擇有效的產品",
                ct);
            return View(nameof(Index), missingProductModel);
        }

        try
        {
            var product = await _orderService.GetProductForCartAsync(
                input.ProductId.Value,
                input.SpecialOfferId,
                ct);

            if (product is null)
            {
                var notFoundModel = await BuildViewModelAsync(
                    input.CustomerId,
                    input.ShipMethodId,
                    input.SpecialOfferId,
                    input.ProductId,
                    rawQty,
                    "找不到所選促銷方案下的產品，請重新選擇。",
                    ct);
                return View(nameof(Index), notFoundModel);
            }

            var lineTotal = OrderPricingCalculator.CalculateLineTotal(
                product.UnitPrice,
                product.DiscountPct,
                qty);

            _cartService.AddItem(new CartItemDto
            {
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                SpecialOfferId = product.SpecialOfferId,
                Qty = qty,
                UnitPrice = product.UnitPrice,
                Discount = product.DiscountPct,
                LineTotal = lineTotal
            });

            return RedirectToAction(nameof(Index), new
            {
                customerId = input.CustomerId,
                shipMethodId = input.ShipMethodId,
                specialOfferId = input.SpecialOfferId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "加入購物車失敗 (ProductId={ProductId}, SpecialOfferId={SpecialOfferId})",
                input.ProductId,
                input.SpecialOfferId);

            var errorModel = await BuildViewModelAsync(
                input.CustomerId,
                input.ShipMethodId,
                input.SpecialOfferId,
                input.ProductId,
                rawQty,
                "加入購物車時發生錯誤，請稍後再試。",
                ct);
            return View(nameof(Index), errorModel);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveItem(
        int index,
        int? customerId,
        int? shipMethodId,
        int? specialOfferId)
    {
        _cartService.RemoveAt(index);

        return RedirectToAction(nameof(Index), new
        {
            customerId,
            shipMethodId,
            specialOfferId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(SubmitOrderInput input, CancellationToken ct = default)
    {
        var items = _cartService.GetItems();
        if (items.Count == 0)
        {
            var emptyCartModel = await BuildViewModelAsync(
                input.CustomerId,
                input.ShipMethodId,
                input.SpecialOfferId,
                selectedProductId: null,
                quantity: "1",
                errorMessage: "請先加入產品",
                ct: ct);
            return View(nameof(Index), emptyCartModel);
        }

        if (!input.CustomerId.HasValue || input.CustomerId.Value <= 0 ||
            !input.ShipMethodId.HasValue || input.ShipMethodId.Value <= 0)
        {
            var invalidSelectionModel = await BuildViewModelAsync(
                input.CustomerId,
                input.ShipMethodId,
                input.SpecialOfferId,
                selectedProductId: null,
                quantity: "1",
                errorMessage: "請選擇有效的客戶與運送方式",
                ct: ct);
            return View(nameof(Index), invalidSelectionModel);
        }

        try
        {
            var newOrderId = await _orderService.CreateOrderAsync(new CreateOrderRequest
            {
                CustomerId = input.CustomerId.Value,
                ShipMethodId = input.ShipMethodId.Value,
                Items = items
            }, ct);

            _cartService.Clear();

            return RedirectToAction("Detail", "Orders", new { id = newOrderId });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "建立訂單失敗 (CustomerId={CustomerId}, ShipMethodId={ShipMethodId})",
                input.CustomerId,
                input.ShipMethodId);

            var errorModel = await BuildViewModelAsync(
                input.CustomerId,
                input.ShipMethodId,
                input.SpecialOfferId,
                selectedProductId: null,
                quantity: "1",
                errorMessage: "建立訂單時發生錯誤，請稍後再試。",
                ct: ct);
            return View(nameof(Index), errorModel);
        }
    }

    private async Task<OrderNewViewModel> BuildViewModelAsync(
        int? customerId,
        int? shipMethodId,
        int? specialOfferId,
        int? selectedProductId,
        string quantity,
        string? errorMessage,
        CancellationToken ct)
    {
        var cartItems = _cartService.GetItems();
        var pricing = OrderPricingCalculator.CalculateSummary(cartItems);

        try
        {
            var options = await _orderService.GetNewOrderFormOptionsAsync(specialOfferId, ct);

            var resolvedCustomerId = ResolveSelectedOptionId(options.Customers, customerId);
            var resolvedShipMethodId = ResolveSelectedOptionId(options.ShipMethods, shipMethodId);
            var resolvedProductId = ResolveSelectedOptionId(options.Products, selectedProductId);

            return new OrderNewViewModel
            {
                Customers = options.Customers,
                ShipMethods = options.ShipMethods,
                SpecialOffers = options.SpecialOffers,
                Products = options.Products,
                SelectedCustomerId = resolvedCustomerId,
                SelectedShipMethodId = resolvedShipMethodId,
                SelectedSpecialOfferId = options.SelectedSpecialOfferId,
                SelectedProductId = resolvedProductId,
                Quantity = quantity,
                CartItems = cartItems,
                Pricing = pricing,
                ErrorMessage = errorMessage
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "載入建立訂單表單選項失敗");

            return new OrderNewViewModel
            {
                SelectedCustomerId = customerId,
                SelectedShipMethodId = shipMethodId,
                SelectedSpecialOfferId = specialOfferId ?? 1,
                SelectedProductId = selectedProductId,
                Quantity = quantity,
                CartItems = cartItems,
                Pricing = pricing,
                ErrorMessage = errorMessage ?? "載入訂單表單資料時發生錯誤，請稍後再試。"
            };
        }
    }

    private static int? ResolveSelectedOptionId(IReadOnlyList<SelectOptionItem> options, int? requestedId)
    {
        if (options.Count == 0)
        {
            return requestedId;
        }

        if (requestedId.HasValue)
        {
            var target = requestedId.Value.ToString(CultureInfo.InvariantCulture);
            if (options.Any(o => string.Equals(o.Value, target, StringComparison.Ordinal)))
            {
                return requestedId.Value;
            }
        }

        return int.TryParse(options[0].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var firstId)
            ? firstId
            : null;
    }
}

public sealed class AddCartItemInput
{
    public int? CustomerId { get; set; }
    public int? ShipMethodId { get; set; }
    public int SpecialOfferId { get; set; }
    public int? ProductId { get; set; }
    public string? Qty { get; set; }
}

public sealed class SubmitOrderInput
{
    public int? CustomerId { get; set; }
    public int? ShipMethodId { get; set; }
    public int? SpecialOfferId { get; set; }
}

public sealed class OrderNewViewModel
{
    public IReadOnlyList<SelectOptionItem> Customers { get; init; } = [];
    public IReadOnlyList<SelectOptionItem> ShipMethods { get; init; } = [];
    public IReadOnlyList<SelectOptionItem> SpecialOffers { get; init; } = [];
    public IReadOnlyList<SelectOptionItem> Products { get; init; } = [];
    public int? SelectedCustomerId { get; init; }
    public int? SelectedShipMethodId { get; init; }
    public int SelectedSpecialOfferId { get; init; }
    public int? SelectedProductId { get; init; }
    public string Quantity { get; init; } = "1";
    public IReadOnlyList<CartItemDto> CartItems { get; init; } = [];
    public OrderPricingSummary Pricing { get; init; } = new(0m, 0m, 0m, 0m);
    public string? ErrorMessage { get; init; }
}
