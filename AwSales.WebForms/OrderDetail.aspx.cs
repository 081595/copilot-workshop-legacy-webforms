using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AwSales.WebForms
{
    public partial class OrderDetail : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindOrder();
            }
        }

        private void BindOrder()
        {
            try
            {
                int id = Convert.ToInt32(Request.QueryString["id"]);
                SqlConnection conn = new SqlConnection(DataAccess.ConnectionString);
                SqlCommand cmd = new SqlCommand("dbo.uspLabGetSalesOrderDetail", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@SalesOrderID", id);
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataSet ds = new DataSet();
                da.Fill(ds);

                if (ds.Tables[0].Rows.Count == 0)
                {
                    pnlOrder.Visible = false;
                    lblError.Text = "找不到訂單 " + id;
                    return;
                }
                DataRow h = ds.Tables[0].Rows[0];
                lblOrderNumber.Text = h["SalesOrderNumber"].ToString();
                lblCustomer.Text = h["CustomerName"] + " (#" + h["CustomerID"] + ")";
                lblOrderDate.Text = Convert.ToDateTime(h["OrderDate"]).ToString("yyyy/MM/dd");
                lblDueDate.Text = Convert.ToDateTime(h["DueDate"]).ToString("yyyy/MM/dd");
                lblShipDate.Text = h["ShipDate"] == DBNull.Value ? "-" : Convert.ToDateTime(h["ShipDate"]).ToString("yyyy/MM/dd");
                lblAddress.Text = h["AddressLine1"] + ", " + h["City"] + " " + h["PostalCode"];
                lblShipMethod.Text = h["ShipMethod"].ToString();
                lblStatus.Text = h["StatusText"].ToString();
                ddlNewStatus.SelectedValue = h["Status"].ToString();
                lblSubTotal.Text = Convert.ToDecimal(h["SubTotal"]).ToString("N2");
                lblTax.Text = Convert.ToDecimal(h["TaxAmt"]).ToString("N2");
                lblFreight.Text = Convert.ToDecimal(h["Freight"]).ToString("N2");
                lblTotal.Text = Convert.ToDecimal(h["TotalDue"]).ToString("N2");

                gvLines.DataSource = ds.Tables[1];
                gvLines.DataBind();
            }
            catch (Exception ex)
            {
                Response.Write(ex.ToString());
            }
        }

        protected void btnUpdateStatus_Click(object sender, EventArgs e)
        {
            try
            {
                int id = Convert.ToInt32(Request.QueryString["id"]);
                SqlConnection conn = new SqlConnection(DataAccess.ConnectionString);
                SqlCommand cmd = new SqlCommand("dbo.uspLabUpdateSalesOrderStatus", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@SalesOrderID", id);
                cmd.Parameters.AddWithValue("@Status", Convert.ToByte(ddlNewStatus.SelectedValue));
                conn.Open();
                cmd.ExecuteNonQuery();
                conn.Close();
                BindOrder();
                lblResult.Text = "狀態已更新為 " + DataAccess.GetStatusText(Convert.ToInt32(ddlNewStatus.SelectedValue));
            }
            catch (Exception ex)
            {
                Response.Write(ex.ToString());
            }
        }
    }
}
