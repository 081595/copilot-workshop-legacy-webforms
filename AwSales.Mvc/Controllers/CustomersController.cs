using AwSales.Mvc.Models;
using AwSales.Mvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace AwSales.Mvc.Controllers;

public sealed class CustomersController : Controller
{
    private readonly ICustomerService _customerService;
    private readonly ILogger<CustomersController> _logger;

    public CustomersController(
        ICustomerService customerService,
        ILogger<CustomersController> logger)
    {
        _customerService = customerService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? name,
        string? email,
        string? city,
        bool searched = false,
        CancellationToken ct = default)
    {
        if (!searched)
        {
            return View(new CustomerSearchViewModel
            {
                Name = name,
                Email = email,
                City = city,
                HasSearched = false
            });
        }

        try
        {
            var customers = await _customerService.SearchCustomersAsync(new CustomerSearchQuery
            {
                Name = name,
                Email = email,
                City = city
            }, ct);

            var searchTerms = $"{name ?? string.Empty}{email ?? string.Empty}{city ?? string.Empty}";
            var summary = $"搜尋「{searchTerms}」的結果：共 {customers.Count} 筆";

            return View(new CustomerSearchViewModel
            {
                Name = name,
                Email = email,
                City = city,
                HasSearched = true,
                SearchSummary = summary,
                Customers = customers
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查詢客戶資料失敗");

            return View(new CustomerSearchViewModel
            {
                Name = name,
                Email = email,
                City = city,
                HasSearched = true,
                ErrorMessage = "查詢客戶資料時發生錯誤，請稍後再試。"
            });
        }
    }
}

public sealed class CustomerSearchViewModel
{
    public string? Name { get; init; }
    public string? Email { get; init; }
    public string? City { get; init; }
    public bool HasSearched { get; init; }
    public string? SearchSummary { get; init; }
    public string? ErrorMessage { get; init; }
    public IReadOnlyList<CustomerListItemDto> Customers { get; init; } = [];
}
