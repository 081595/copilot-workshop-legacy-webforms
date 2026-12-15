using AwSales.Mvc.Models;

namespace AwSales.Mvc.Services;

public static class OrderStatusCatalog
{
    public const byte MinStatus = 1;
    public const byte MaxStatus = 6;

    private static readonly IReadOnlyList<SelectOptionItem> StatusItems =
    [
        new("1", "處理中"),
        new("2", "已核准"),
        new("3", "延後"),
        new("4", "已拒絕"),
        new("5", "已出貨"),
        new("6", "已取消")
    ];

    public static bool IsValidStatus(byte status) => status is >= MinStatus and <= MaxStatus;

    public static bool IsValidStatus(int status) => status is >= MinStatus and <= MaxStatus;

    public static string GetStatusText(int status) => status switch
    {
        1 => "處理中",
        2 => "已核准",
        3 => "延後",
        4 => "已拒絕",
        5 => "已出貨",
        6 => "已取消",
        _ => "未知"
    };

    public static string GetStatusText(byte status) => GetStatusText((int)status);

    public static IReadOnlyList<SelectOptionItem> GetStatusOptions(bool includeAll = false)
    {
        if (!includeAll)
        {
            return StatusItems;
        }

        var result = new List<SelectOptionItem>(StatusItems.Count + 1)
        {
            new(string.Empty, "(全部)")
        };
        result.AddRange(StatusItems);
        return result;
    }
}
