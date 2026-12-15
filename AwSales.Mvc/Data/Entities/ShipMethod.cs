namespace AwSales.Mvc.Data.Entities;

public class ShipMethod
{
    public int ShipMethodId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal ShipBase { get; set; }
    public decimal ShipRate { get; set; }
    public Guid Rowguid { get; set; }
    public DateTime ModifiedDate { get; set; }
}
