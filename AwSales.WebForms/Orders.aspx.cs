using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AwSales.WebForms
{
    public partial class Orders : Page
    {
        private const string BaseSql =
            "SELECT h.SalesOrderID, h.SalesOrderNumber, h.OrderDate, h.Status, h.TotalDue, " +
            "COALESCE(p.FirstName + ' ' + p.LastName, s.Name) AS CustomerName, " +
            "sp.FirstName + ' ' + sp.LastName AS SalesPersonName " +
            "FROM Sales.SalesOrderHeader h " +
            "INNER JOIN Sales.Customer c ON c.CustomerID = h.CustomerID " +
            "LEFT JOIN Person.Person p ON p.BusinessEntityID = c.PersonID " +
            "LEFT JOIN Sales.Store s ON s.BusinessEntityID = c.StoreID " +
            "LEFT JOIN Person.Person sp ON sp.BusinessEntityID = h.SalesPersonID ";

        protected void Page_Init(object sender, EventArgs e)
        {
            dsSalesPerson.ConnectionString = DataAccess.ConnectionString;
            dsOrders.ConnectionString = DataAccess.ConnectionString;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            string where = Session["OrderWhere"] as string;
            dsOrders.SelectCommand = BaseSql + (where ?? "") + " ORDER BY h.OrderDate DESC, h.SalesOrderID DESC";
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            string where = "WHERE 1 = 1 ";
            if (ddlStatus.SelectedValue != "")
                where += "AND h.Status = " + ddlStatus.SelectedValue + " ";
            if (txtFrom.Text != "")
                where += "AND h.OrderDate >= '" + txtFrom.Text + "' ";
            if (txtTo.Text != "")
                where += "AND h.OrderDate <= '" + txtTo.Text + "' ";
            if (txtCustomer.Text != "")
                where += "AND (p.FirstName + ' ' + p.LastName LIKE '%" + txtCustomer.Text + "%' OR s.Name LIKE '%" + txtCustomer.Text + "%') ";
            if (ddlSalesPerson.SelectedValue != "")
                where += "AND h.SalesPersonID = " + ddlSalesPerson.SelectedValue + " ";

            Session["OrderWhere"] = where;
            dsOrders.SelectCommand = BaseSql + where + " ORDER BY h.OrderDate DESC, h.SalesOrderID DESC";
            gvOrders.PageIndex = 0;
            gvOrders.DataBind();
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            Session["OrderWhere"] = null;
            ddlStatus.SelectedIndex = 0;
            ddlSalesPerson.SelectedIndex = 0;
            txtFrom.Text = "";
            txtTo.Text = "";
            txtCustomer.Text = "";
            Response.Redirect("Orders.aspx");
        }

        protected void dsOrders_Selected(object sender, SqlDataSourceStatusEventArgs e)
        {
            if (e.Exception != null)
            {
                Response.Write(e.Exception.ToString());
                e.ExceptionHandled = true;
                return;
            }
            lblCount.Text = "共 " + e.AffectedRows + " 筆";
        }

        protected void gvOrders_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                Label lbl = (Label)e.Row.FindControl("lblStatus");
                int status = Convert.ToInt32(lbl.Text);
                lbl.Text = DataAccess.ExecuteScalar("SELECT dbo.ufnGetSalesOrderStatusText(" + status + ")").ToString();
                if (status == 1) e.Row.ForeColor = System.Drawing.Color.DarkOrange;
                if (status == 6) e.Row.ForeColor = System.Drawing.Color.Gray;
            }
        }
    }
}
