using AwSales.Mvc.Models;
using AwSales.Mvc.Services;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AwSales.Mvc.Tests.UnitTests;

public sealed class SessionCartServiceTests
{
    [Fact]
    public void GetItems_EmptySession_ReturnsEmptyList()
    {
        var service = CreateService(out _);

        var items = service.GetItems();

        Assert.Empty(items);
    }

    [Fact]
    public void AddItem_AppendsDuplicateProductsAsSeparateRows()
    {
        var service = CreateService(out _);

        service.AddItem(CreateItem(771, "Mountain-100 Silver, 38", 1, 2, 3399.99m, 0m));
        service.AddItem(CreateItem(771, "Mountain-100 Silver, 38", 1, 1, 3399.99m, 0m));

        var items = service.GetItems();

        Assert.Equal(2, items.Count);
        Assert.Equal(771, items[0].ProductId);
        Assert.Equal((short)2, items[0].Qty);
        Assert.Equal(771, items[1].ProductId);
        Assert.Equal((short)1, items[1].Qty);
    }

    [Fact]
    public void AddItem_NullItem_ThrowsArgumentNullException()
    {
        var service = CreateService(out _);

        Assert.Throws<ArgumentNullException>(() => service.AddItem(null!));
    }

    [Fact]
    public void RemoveAt_ValidIndex_RemovesTargetRowAndPreservesRemainingOrder()
    {
        var service = CreateService(out _);
        service.AddItem(CreateItem(1, "First", 1, 1, 10m, 0m));
        service.AddItem(CreateItem(2, "Second", 1, 2, 20m, 0m));
        service.AddItem(CreateItem(3, "Third", 1, 3, 30m, 0m));

        var removed = service.RemoveAt(1);
        var remaining = service.GetItems();

        Assert.True(removed);
        Assert.Equal(2, remaining.Count);
        Assert.Equal(1, remaining[0].ProductId);
        Assert.Equal(3, remaining[1].ProductId);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(99)]
    public void RemoveAt_OutOfRangeIndex_ReturnsFalseAndLeavesCartUnchanged(int index)
    {
        var service = CreateService(out _);
        service.AddItem(CreateItem(1, "First", 1, 1, 10m, 0m));
        service.AddItem(CreateItem(2, "Second", 1, 2, 20m, 0m));

        var removed = service.RemoveAt(index);
        var items = service.GetItems();

        Assert.False(removed);
        Assert.Equal(2, items.Count);
    }

    [Fact]
    public void Clear_RemovesAllItemsFromSession()
    {
        var service = CreateService(out var session);
        service.AddItem(CreateItem(1, "First", 1, 1, 10m, 0m));
        Assert.Single(service.GetItems());

        service.Clear();

        Assert.Empty(service.GetItems());
        Assert.False(session.TryGetValue(SessionCartService.CartSessionKey, out _));
    }

    [Fact]
    public void GetItems_CorruptJsonInSession_ReturnsEmptyList()
    {
        var service = CreateService(out var session);
        session.SetString(SessionCartService.CartSessionKey, "{not-valid-json");

        var items = service.GetItems();

        Assert.Empty(items);
    }

    [Fact]
    public void NoHttpContext_GetItemsReturnsEmptyAndAddItemThrows()
    {
        var accessor = new HttpContextAccessor { HttpContext = null };
        var service = new SessionCartService(accessor);

        Assert.Empty(service.GetItems());
        service.Clear();
        Assert.Throws<InvalidOperationException>(() =>
            service.AddItem(CreateItem(1, "First", 1, 1, 10m, 0m)));
    }

    private static SessionCartService CreateService(out InMemorySession session)
    {
        session = new InMemorySession();
        var context = new DefaultHttpContext
        {
            Session = session
        };
        var accessor = new HttpContextAccessor { HttpContext = context };
        return new SessionCartService(accessor);
    }

    private static CartItemDto CreateItem(
        int productId,
        string name,
        int offerId,
        short qty,
        decimal unitPrice,
        decimal discount) => new()
        {
            ProductId = productId,
            ProductName = name,
            SpecialOfferId = offerId,
            Qty = qty,
            UnitPrice = unitPrice,
            Discount = discount,
            LineTotal = OrderPricingCalculator.CalculateLineTotal(unitPrice, discount, qty)
        };

    private sealed class InMemorySession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = new(StringComparer.Ordinal);

        public bool IsAvailable => true;
        public string Id { get; } = Guid.NewGuid().ToString("N");
        public IEnumerable<string> Keys => _store.Keys;

        public void Clear() => _store.Clear();

        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Remove(string key) => _store.Remove(key);

        public void Set(string key, byte[] value) => _store[key] = value;

        public bool TryGetValue(string key, out byte[] value)
        {
            if (_store.TryGetValue(key, out var existing))
            {
                value = existing;
                return true;
            }

            value = [];
            return false;
        }
    }
}
