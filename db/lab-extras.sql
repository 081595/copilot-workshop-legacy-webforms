-- AwSales 舊版網站使用的自訂預存程序
-- 先執行 AdventureWorks-2017-patched.sql 建立 AdventureWorks，再執行本檔。可重複執行。
USE [AdventureWorks];
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.uspLabGetSalesOrders
    @Top int = 20
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@Top)
        h.SalesOrderID, h.SalesOrderNumber, h.OrderDate, h.Status,
        dbo.ufnGetSalesOrderStatusText(h.Status) AS StatusText,
        COALESCE(p.FirstName + N' ' + p.LastName, s.Name) AS CustomerName,
        h.TotalDue
    FROM Sales.SalesOrderHeader h
    INNER JOIN Sales.Customer c ON c.CustomerID = h.CustomerID
    LEFT JOIN Person.Person p ON p.BusinessEntityID = c.PersonID
    LEFT JOIN Sales.Store s ON s.BusinessEntityID = c.StoreID
    ORDER BY h.OrderDate DESC, h.SalesOrderID DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.uspLabGetSalesOrderDetail
    @SalesOrderID int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        h.SalesOrderID, h.SalesOrderNumber, h.OrderDate, h.DueDate, h.ShipDate, h.Status,
        dbo.ufnGetSalesOrderStatusText(h.Status) AS StatusText,
        h.CustomerID, COALESCE(p.FirstName + N' ' + p.LastName, s.Name) AS CustomerName,
        a.AddressLine1, a.City, a.PostalCode, sm.Name AS ShipMethod,
        h.SubTotal, h.TaxAmt, h.Freight, h.TotalDue
    FROM Sales.SalesOrderHeader h
    INNER JOIN Sales.Customer c ON c.CustomerID = h.CustomerID
    LEFT JOIN Person.Person p ON p.BusinessEntityID = c.PersonID
    LEFT JOIN Sales.Store s ON s.BusinessEntityID = c.StoreID
    INNER JOIN Person.Address a ON a.AddressID = h.ShipToAddressID
    INNER JOIN Purchasing.ShipMethod sm ON sm.ShipMethodID = h.ShipMethodID
    WHERE h.SalesOrderID = @SalesOrderID;

    SELECT
        d.SalesOrderDetailID, d.ProductID, pr.ProductNumber, pr.Name AS ProductName,
        d.OrderQty, d.UnitPrice, d.UnitPriceDiscount, d.LineTotal
    FROM Sales.SalesOrderDetail d
    INNER JOIN Production.Product pr ON pr.ProductID = d.ProductID
    WHERE d.SalesOrderID = @SalesOrderID
    ORDER BY d.SalesOrderDetailID;
END
GO

CREATE OR ALTER PROCEDURE dbo.uspLabUpdateSalesOrderStatus
    @SalesOrderID int,
    @Status tinyint
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Sales.SalesOrderHeader
    SET Status = @Status, ModifiedDate = GETDATE()
    WHERE SalesOrderID = @SalesOrderID;
END
GO

CREATE OR ALTER PROCEDURE dbo.uspLabCreateSalesOrder
    @CustomerID int,
    @ShipMethodID int,
    @TaxAmt money,
    @Freight money,
    @SalesOrderID int OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @AddressID int, @TerritoryID int;

    SELECT @TerritoryID = c.TerritoryID,
           @AddressID = (SELECT TOP 1 bea.AddressID FROM Person.BusinessEntityAddress bea
                         WHERE bea.BusinessEntityID = COALESCE(c.PersonID, c.StoreID))
    FROM Sales.Customer c
    WHERE c.CustomerID = @CustomerID;

    IF @AddressID IS NULL
        SELECT TOP 1 @AddressID = AddressID FROM Person.Address ORDER BY AddressID;

    INSERT INTO Sales.SalesOrderHeader
        (DueDate, CustomerID, TerritoryID, BillToAddressID, ShipToAddressID, ShipMethodID, TaxAmt, Freight)
    VALUES
        (DATEADD(day, 12, GETDATE()), @CustomerID, @TerritoryID, @AddressID, @AddressID, @ShipMethodID, @TaxAmt, @Freight);

    SET @SalesOrderID = SCOPE_IDENTITY();
END
GO
