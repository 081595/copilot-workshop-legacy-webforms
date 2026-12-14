using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AwSales.WebForms
{
    public partial class OrderNew : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ddlCustomer.DataSource = DataAccess.GetTable(
                    "SELECT TOP 200 c.CustomerID, p.LastName + ', ' + p.FirstName + ' (#' + CAST(c.CustomerID AS varchar(10)) + ')' AS CustomerName " +
                    "FROM Sales.Customer c INNER JOIN Person.Person p ON p.BusinessEntityID = c.PersonID ORDER BY p.LastName, p.FirstName");
                ddlCustomer.DataBind();
                ddlShipMethod.DataSource = DataAccess.GetTable("SELECT ShipMethodID, Name FROM Purchasing.ShipMethod ORDER BY ShipMethodID");
                ddlShipMethod.DataBind();
                ddlOffer.DataSource = DataAccess.GetTable("SELECT SpecialOfferID, Description FROM Sales.SpecialOffer ORDER BY SpecialOfferID");
                ddlOffer.DataBind();
                BindProducts();
                BindCart();
            }
        }

        private void BindProducts()
        {
            ddlProduct.DataSource = DataAccess.GetTable(
                "SELECT p.ProductID, p.Name + ' - ' + CONVERT(varchar(20), p.ListPrice) AS ProductText " +
                "FROM Sales.SpecialOfferProduct sop INNER JOIN Production.Product p ON p.ProductID = sop.ProductID " +
                "WHERE sop.SpecialOfferID = " + ddlOffer.SelectedValue + " AND p.ListPrice > 0 ORDER BY p.Name");
            ddlProduct.DataBind();
        }

        private DataTable GetCart()
        {
            DataTable cart = Session["Cart"] as DataTable;
            if (cart == null)
            {
                cart = new DataTable();
                cart.Columns.Add("ProductID", typeof(int));
                cart.Columns.Add("ProductName", typeof(string));
                cart.Columns.Add("SpecialOfferID", typeof(int));
                cart.Columns.Add("Qty", typeof(short));
                cart.Columns.Add("UnitPrice", typeof(decimal));
                cart.Columns.Add("Discount", typeof(decimal));
                cart.Columns.Add("LineTotal", typeof(decimal));
                Session["Cart"] = cart;
            }
            return cart;
        }

        private void BindCart()
        {
            DataTable cart = GetCart();
            gvCart.DataSource = cart;
            gvCart.DataBind();

            decimal subTotal = 0;
            foreach (DataRow r in cart.Rows) subTotal += (decimal)r["LineTotal"];
            decimal tax = Math.Round(subTotal * 0.05m, 2);
            decimal freight = subTotal == 0 ? 0 : (subTotal > 1000 ? 0 : 50);
            lblSubTotal.Text = subTotal.ToString("N2");
            lblTax.Text = tax.ToString("N2");
            lblFreight.Text = freight.ToString("N2");
            lblTotal.Text = (subTotal + tax + freight).ToString("N2");
        }

        protected void ddlOffer_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindProducts();
            BindCart();
        }

        protected void btnAdd_Click(object sender, EventArgs e)
        {
            short qty;
            if (!short.TryParse(txtQty.Text, out qty) || qty <= 0)
            {
                lblMessage.Text = "數量必須是正整數";
                BindCart();
                return;
            }
            DataTable p = DataAccess.GetTable("SELECT Name, ListPrice FROM Production.Product WHERE ProductID = " + ddlProduct.SelectedValue);
            decimal discount = Convert.ToDecimal(DataAccess.ExecuteScalar("SELECT DiscountPct FROM Sales.SpecialOffer WHERE SpecialOfferID = " + ddlOffer.SelectedValue));
            decimal price = (decimal)p.Rows[0]["ListPrice"];

            DataTable cart = GetCart();
            DataRow row = cart.NewRow();
            row["ProductID"] = Convert.ToInt32(ddlProduct.SelectedValue);
            row["ProductName"] = p.Rows[0]["Name"];
            row["SpecialOfferID"] = Convert.ToInt32(ddlOffer.SelectedValue);
            row["Qty"] = qty;
            row["UnitPrice"] = price;
            row["Discount"] = discount;
            row["LineTotal"] = Math.Round(price * (1 - discount) * qty, 2);
            cart.Rows.Add(row);
            lblMessage.Text = "";
            BindCart();
        }

        protected void gvCart_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            GetCart().Rows.RemoveAt(e.RowIndex);
            BindCart();
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            DataTable cart = GetCart();
            if (cart.Rows.Count == 0)
            {
                lblMessage.Text = "請先加入產品";
                BindCart();
                return;
            }
            int orderId;
            try
            {
                decimal subTotal = 0;
                foreach (DataRow r in cart.Rows) subTotal += (decimal)r["LineTotal"];
                decimal tax = Math.Round(subTotal * 0.05m, 2);
                decimal freight = subTotal > 1000 ? 0 : 50;

                SqlConnection conn = new SqlConnection(DataAccess.ConnectionString);
                SqlCommand cmd = new SqlCommand("dbo.uspLabCreateSalesOrder", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@CustomerID", Convert.ToInt32(ddlCustomer.SelectedValue));
                cmd.Parameters.AddWithValue("@ShipMethodID", Convert.ToInt32(ddlShipMethod.SelectedValue));
                cmd.Parameters.AddWithValue("@TaxAmt", tax);
                cmd.Parameters.AddWithValue("@Freight", freight);
                SqlParameter outId = cmd.Parameters.Add("@SalesOrderID", SqlDbType.Int);
                outId.Direction = ParameterDirection.Output;
                conn.Open();
                cmd.ExecuteNonQuery();
                conn.Close();
                orderId = (int)outId.Value;

                foreach (DataRow r in cart.Rows)
                {
                    DataAccess.ExecuteNonQuery(
                        "INSERT INTO Sales.SalesOrderDetail (SalesOrderID, OrderQty, ProductID, SpecialOfferID, UnitPrice, UnitPriceDiscount) VALUES (" +
                        orderId + ", " + r["Qty"] + ", " + r["ProductID"] + ", " + r["SpecialOfferID"] + ", " +
                        ((decimal)r["UnitPrice"]).ToString(System.Globalization.CultureInfo.InvariantCulture) + ", " +
                        ((decimal)r["Discount"]).ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
                }
                Session["Cart"] = null;
            }
            catch (Exception ex)
            {
                Response.Write(ex.ToString());
                return;
            }
            Response.Redirect("OrderDetail.aspx?id=" + orderId);
        }
    }
}
