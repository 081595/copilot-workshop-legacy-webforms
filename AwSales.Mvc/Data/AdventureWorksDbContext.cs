using AwSales.Mvc.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AwSales.Mvc.Data;

public class AdventureWorksDbContext : DbContext
{
    public AdventureWorksDbContext(DbContextOptions<AdventureWorksDbContext> options)
        : base(options)
    {
    }

    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<BusinessEntityAddress> BusinessEntityAddresses => Set<BusinessEntityAddress>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<SalesOrderDetail> SalesOrderDetails => Set<SalesOrderDetail>();
    public DbSet<SalesOrderHeader> SalesOrderHeaders => Set<SalesOrderHeader>();
    public DbSet<SalesPerson> SalesPeople => Set<SalesPerson>();
    public DbSet<ShipMethod> ShipMethods => Set<ShipMethod>();
    public DbSet<SpecialOffer> SpecialOffers => Set<SpecialOffer>();
    public DbSet<SpecialOfferProduct> SpecialOfferProducts => Set<SpecialOfferProduct>();
    public DbSet<Store> Stores => Set<Store>();

    public DbSet<VIndividualCustomer> VIndividualCustomers => Set<VIndividualCustomer>();
    public DbSet<VSalesPerson> VSalesPeople => Set<VSalesPerson>();
    public DbSet<VStoreWithAddress> VStoreWithAddresses => Set<VStoreWithAddress>();
    public DbSet<VSalesPersonSalesByFiscalYear> VSalesPersonSalesByFiscalYears => Set<VSalesPersonSalesByFiscalYear>();

    [DbFunction("ufnGetSalesOrderStatusText", "dbo")]
    public static string GetSalesOrderStatusText(byte status)
        => throw new NotSupportedException("This method is mapped to dbo.ufnGetSalesOrderStatusText for database queries.");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasDbFunction(typeof(AdventureWorksDbContext).GetMethod(nameof(GetSalesOrderStatusText), [typeof(byte)])!)
            .HasName("ufnGetSalesOrderStatusText")
            .HasSchema("dbo");

        modelBuilder.Entity<Address>(entity =>
        {
            entity.ToTable("Address", "Person");
            entity.HasKey(e => e.AddressId);

            entity.Property(e => e.AddressId).HasColumnName("AddressID");
            entity.Property(e => e.AddressLine1).HasMaxLength(60).IsRequired();
            entity.Property(e => e.AddressLine2).HasMaxLength(60);
            entity.Property(e => e.City).HasMaxLength(30).IsRequired();
            entity.Property(e => e.StateProvinceId).HasColumnName("StateProvinceID");
            entity.Property(e => e.PostalCode).HasMaxLength(15).IsRequired();
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<BusinessEntityAddress>(entity =>
        {
            entity.ToTable("BusinessEntityAddress", "Person");
            entity.HasKey(e => new { e.BusinessEntityId, e.AddressId, e.AddressTypeId });

            entity.Property(e => e.BusinessEntityId).HasColumnName("BusinessEntityID");
            entity.Property(e => e.AddressId).HasColumnName("AddressID");
            entity.Property(e => e.AddressTypeId).HasColumnName("AddressTypeID");
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(e => e.Address)
                .WithMany()
                .HasForeignKey(e => e.AddressId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Person>(entity =>
        {
            entity.ToTable("Person", "Person", tb => tb.HasTrigger("iuPerson"));
            entity.HasKey(e => e.BusinessEntityId);

            entity.Property(e => e.BusinessEntityId).HasColumnName("BusinessEntityID").ValueGeneratedNever();
            entity.Property(e => e.PersonType).HasColumnType("nchar(2)").IsRequired();
            entity.Property(e => e.Title).HasMaxLength(8);
            entity.Property(e => e.FirstName).HasMaxLength(50).IsRequired();
            entity.Property(e => e.MiddleName).HasMaxLength(50);
            entity.Property(e => e.LastName).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Suffix).HasMaxLength(10);
            entity.Property(e => e.AdditionalContactInfo).HasColumnType("xml");
            entity.Property(e => e.Demographics).HasColumnType("xml");
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Product", "Production");
            entity.HasKey(e => e.ProductId);

            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Name).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ProductNumber).HasMaxLength(25).IsRequired();
            entity.Property(e => e.Color).HasMaxLength(15);
            entity.Property(e => e.StandardCost).HasColumnType("money");
            entity.Property(e => e.ListPrice).HasColumnType("money");
            entity.Property(e => e.Size).HasMaxLength(5);
            entity.Property(e => e.SizeUnitMeasureCode).HasColumnType("nchar(3)");
            entity.Property(e => e.WeightUnitMeasureCode).HasColumnType("nchar(3)");
            entity.Property(e => e.Weight).HasColumnType("decimal(8, 2)");
            entity.Property(e => e.ProductLine).HasColumnType("nchar(2)");
            entity.Property(e => e.Class).HasColumnType("nchar(2)");
            entity.Property(e => e.Style).HasColumnType("nchar(2)");
            entity.Property(e => e.ProductSubcategoryId).HasColumnName("ProductSubcategoryID");
            entity.Property(e => e.ProductModelId).HasColumnName("ProductModelID");
            entity.Property(e => e.SellStartDate).HasColumnType("datetime");
            entity.Property(e => e.SellEndDate).HasColumnType("datetime");
            entity.Property(e => e.DiscontinuedDate).HasColumnType("datetime");
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<ShipMethod>(entity =>
        {
            entity.ToTable("ShipMethod", "Purchasing");
            entity.HasKey(e => e.ShipMethodId);

            entity.Property(e => e.ShipMethodId).HasColumnName("ShipMethodID");
            entity.Property(e => e.Name).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ShipBase).HasColumnType("money");
            entity.Property(e => e.ShipRate).HasColumnType("money");
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<SalesPerson>(entity =>
        {
            entity.ToTable("SalesPerson", "Sales");
            entity.HasKey(e => e.BusinessEntityId);

            entity.Property(e => e.BusinessEntityId).HasColumnName("BusinessEntityID").ValueGeneratedNever();
            entity.Property(e => e.TerritoryId).HasColumnName("TerritoryID");
            entity.Property(e => e.SalesQuota).HasColumnType("money");
            entity.Property(e => e.Bonus).HasColumnType("money");
            entity.Property(e => e.CommissionPct).HasColumnType("smallmoney");
            entity.Property(e => e.SalesYtd).HasColumnName("SalesYTD").HasColumnType("money");
            entity.Property(e => e.SalesLastYear).HasColumnType("money");
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<Store>(entity =>
        {
            entity.ToTable("Store", "Sales");
            entity.HasKey(e => e.BusinessEntityId);

            entity.Property(e => e.BusinessEntityId).HasColumnName("BusinessEntityID").ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(50).IsRequired();
            entity.Property(e => e.SalesPersonId).HasColumnName("SalesPersonID");
            entity.Property(e => e.Demographics).HasColumnType("xml");
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(e => e.SalesPerson)
                .WithMany()
                .HasForeignKey(e => e.SalesPersonId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customer", "Sales");
            entity.HasKey(e => e.CustomerId);

            entity.Property(e => e.CustomerId).HasColumnName("CustomerID");
            entity.Property(e => e.PersonId).HasColumnName("PersonID");
            entity.Property(e => e.StoreId).HasColumnName("StoreID");
            entity.Property(e => e.TerritoryId).HasColumnName("TerritoryID");
            entity.Property(e => e.AccountNumber)
                .HasMaxLength(10)
                .IsUnicode(false)
                .ValueGeneratedOnAddOrUpdate()
                .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(e => e.Person)
                .WithMany()
                .HasForeignKey(e => e.PersonId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.Store)
                .WithMany()
                .HasForeignKey(e => e.StoreId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<SpecialOffer>(entity =>
        {
            entity.ToTable("SpecialOffer", "Sales");
            entity.HasKey(e => e.SpecialOfferId);

            entity.Property(e => e.SpecialOfferId).HasColumnName("SpecialOfferID");
            entity.Property(e => e.Description).HasMaxLength(255).IsRequired();
            entity.Property(e => e.DiscountPct).HasColumnType("smallmoney");
            entity.Property(e => e.Type).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Category).HasMaxLength(50).IsRequired();
            entity.Property(e => e.StartDate).HasColumnType("datetime");
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<SpecialOfferProduct>(entity =>
        {
            entity.ToTable("SpecialOfferProduct", "Sales");
            entity.HasKey(e => new { e.SpecialOfferId, e.ProductId });

            entity.Property(e => e.SpecialOfferId).HasColumnName("SpecialOfferID");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(e => e.SpecialOffer)
                .WithMany(s => s.SpecialOfferProducts)
                .HasForeignKey(e => e.SpecialOfferId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.Product)
                .WithMany(p => p.SpecialOfferProducts)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<SalesOrderHeader>(entity =>
        {
            entity.ToTable("SalesOrderHeader", "Sales", tb => tb.HasTrigger("uSalesOrderHeader"));
            entity.HasKey(e => e.SalesOrderId);

            entity.Property(e => e.SalesOrderId).HasColumnName("SalesOrderID");
            entity.Property(e => e.OrderDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");
            entity.Property(e => e.DueDate).HasColumnType("datetime");
            entity.Property(e => e.ShipDate).HasColumnType("datetime");
            entity.Property(e => e.SalesOrderNumber)
                .HasMaxLength(25)
                .ValueGeneratedOnAddOrUpdate()
                .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
            entity.Property(e => e.PurchaseOrderNumber).HasMaxLength(25);
            entity.Property(e => e.AccountNumber).HasMaxLength(15);
            entity.Property(e => e.CustomerId).HasColumnName("CustomerID");
            entity.Property(e => e.SalesPersonId).HasColumnName("SalesPersonID");
            entity.Property(e => e.TerritoryId).HasColumnName("TerritoryID");
            entity.Property(e => e.BillToAddressId).HasColumnName("BillToAddressID");
            entity.Property(e => e.ShipToAddressId).HasColumnName("ShipToAddressID");
            entity.Property(e => e.ShipMethodId).HasColumnName("ShipMethodID");
            entity.Property(e => e.CreditCardId).HasColumnName("CreditCardID");
            entity.Property(e => e.CreditCardApprovalCode).HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.CurrencyRateId).HasColumnName("CurrencyRateID");
            entity.Property(e => e.SubTotal).HasColumnType("money");
            entity.Property(e => e.TaxAmt).HasColumnType("money");
            entity.Property(e => e.Freight).HasColumnType("money");
            entity.Property(e => e.TotalDue)
                .HasColumnType("money")
                .ValueGeneratedOnAddOrUpdate()
                .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
            entity.Property(e => e.Comment).HasMaxLength(128);
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(e => e.Customer)
                .WithMany(c => c.SalesOrderHeaders)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.SalesPerson)
                .WithMany()
                .HasForeignKey(e => e.SalesPersonId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.BillToAddress)
                .WithMany()
                .HasForeignKey(e => e.BillToAddressId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.ShipToAddress)
                .WithMany()
                .HasForeignKey(e => e.ShipToAddressId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.ShipMethod)
                .WithMany()
                .HasForeignKey(e => e.ShipMethodId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<SalesOrderDetail>(entity =>
        {
            entity.ToTable("SalesOrderDetail", "Sales", tb => tb.HasTrigger("iduSalesOrderDetail"));
            entity.HasKey(e => new { e.SalesOrderId, e.SalesOrderDetailId });

            entity.Property(e => e.SalesOrderId).HasColumnName("SalesOrderID");
            entity.Property(e => e.SalesOrderDetailId).HasColumnName("SalesOrderDetailID").ValueGeneratedOnAdd();
            entity.Property(e => e.CarrierTrackingNumber).HasMaxLength(25);
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.SpecialOfferId).HasColumnName("SpecialOfferID");
            entity.Property(e => e.UnitPrice).HasColumnType("money");
            entity.Property(e => e.UnitPriceDiscount).HasColumnType("money");
            entity.Property(e => e.LineTotal)
                .HasColumnType("numeric(38, 6)")
                .ValueGeneratedOnAddOrUpdate()
                .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
            entity.Property(e => e.Rowguid).HasColumnName("rowguid").HasDefaultValueSql("(newid())");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(e => e.SalesOrderHeader)
                .WithMany(h => h.SalesOrderDetails)
                .HasForeignKey(e => e.SalesOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.SpecialOfferProduct)
                .WithMany()
                .HasForeignKey(e => new { e.SpecialOfferId, e.ProductId })
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<VIndividualCustomer>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("vIndividualCustomer", "Sales");

            entity.Property(e => e.BusinessEntityId).HasColumnName("BusinessEntityID");
        });

        modelBuilder.Entity<VSalesPerson>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("vSalesPerson", "Sales");

            entity.Property(e => e.BusinessEntityId).HasColumnName("BusinessEntityID");
            entity.Property(e => e.SalesQuota).HasColumnType("money");
            entity.Property(e => e.SalesYtd).HasColumnName("SalesYTD").HasColumnType("money");
            entity.Property(e => e.SalesLastYear).HasColumnType("money");
        });

        modelBuilder.Entity<VStoreWithAddress>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("vStoreWithAddresses", "Sales");

            entity.Property(e => e.BusinessEntityId).HasColumnName("BusinessEntityID");
        });

        modelBuilder.Entity<VSalesPersonSalesByFiscalYear>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("vSalesPersonSalesByFiscalYears", "Sales");

            entity.Property(e => e.SalesPersonId).HasColumnName("SalesPersonID");
            entity.Property(e => e.Year2002).HasColumnName("2002").HasColumnType("money");
            entity.Property(e => e.Year2003).HasColumnName("2003").HasColumnType("money");
            entity.Property(e => e.Year2004).HasColumnName("2004").HasColumnType("money");
        });
    }
}
