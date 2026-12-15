namespace AwSales.Mvc.Data.Entities;

public class SpecialOfferProduct
{
    public int SpecialOfferId { get; set; }
    public int ProductId { get; set; }
    public Guid Rowguid { get; set; }
    public DateTime ModifiedDate { get; set; }

    public SpecialOffer SpecialOffer { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
