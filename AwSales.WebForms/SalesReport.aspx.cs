using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AwSales.WebForms
{
    public partial class SalesReport : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) BindReport();
        }

        protected void ddlReport_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindReport();
        }

        private void BindReport()
        {
            string sql;
            switch (ddlReport.SelectedValue)
            {
                case "2":
                    sql = "SELECT FirstName + ' ' + LastName AS 業務員, JobTitle AS 職稱, TerritoryName AS 地區, TerritoryGroup AS 區域, SalesQuota AS 配額, SalesYTD AS 今年業績, SalesLastYear AS 去年業績 FROM Sales.vSalesPerson ORDER BY SalesYTD DESC";
                    break;
                case "3":
                    sql = "SELECT TOP 100 Name AS 門市, AddressType AS 地址類型, AddressLine1 AS 地址, City AS 城市, StateProvinceName AS 州省, CountryRegionName AS 國家 FROM Sales.vStoreWithAddresses ORDER BY Name";
                    break;
                default:
                    sql = "SELECT FullName AS 業務員, JobTitle AS 職稱, SalesTerritory AS 地區, [2002], [2003], [2004] FROM Sales.vSalesPersonSalesByFiscalYears ORDER BY SalesTerritory, FullName";
                    break;
            }
            try
            {
                gvReport.DataSource = DataAccess.GetTable(sql);
                gvReport.DataBind();
            }
            catch (Exception ex)
            {
                Response.Write(ex.ToString());
            }
        }
    }
}
