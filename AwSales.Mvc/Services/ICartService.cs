using AwSales.Mvc.Models;

namespace AwSales.Mvc.Services;

public interface ICartService
{
    IReadOnlyList<CartItemDto> GetItems();
    void AddItem(CartItemDto item);
    bool RemoveAt(int index);
    void Clear();
}
