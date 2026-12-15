using System.Text.Json;
using AwSales.Mvc.Models;

namespace AwSales.Mvc.Services;

public sealed class SessionCartService : ICartService
{
    public const string CartSessionKey = "Cart";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly IHttpContextAccessor _httpContextAccessor;

    public SessionCartService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public IReadOnlyList<CartItemDto> GetItems() => ReadCart();

    public void AddItem(CartItemDto item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var items = ReadCart();
        items.Add(item);
        SaveCart(items);
    }

    public bool RemoveAt(int index)
    {
        var items = ReadCart();
        if (index < 0 || index >= items.Count)
        {
            return false;
        }

        items.RemoveAt(index);
        SaveCart(items);
        return true;
    }

    public void Clear()
    {
        var session = GetSession();
        session?.Remove(CartSessionKey);
    }

    private ISession? GetSession() => _httpContextAccessor.HttpContext?.Session;

    private List<CartItemDto> ReadCart()
    {
        var session = GetSession();
        if (session is null)
        {
            return [];
        }

        var json = session.GetString(CartSessionKey);
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<CartItemDto>>(json, SerializerOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private void SaveCart(List<CartItemDto> items)
    {
        var session = GetSession()
            ?? throw new InvalidOperationException("HTTP session is not available.");

        var json = JsonSerializer.Serialize(items, SerializerOptions);
        session.SetString(CartSessionKey, json);
    }
}
