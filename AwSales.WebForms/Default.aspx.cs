using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AwSales.WebForms
{
    public partial class _Default : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            try
            {
                lblOrderCount.Text = DataAccess.ExecuteScalar("SELECT COUNT(*) FROM Sales.SalesOrderHeader").ToString();
                lblOpenCount.Text = DataAccess.ExecuteScalar("SELECT COUNT(*) FROM Sales.SalesOrderHeader WHERE Status = 1").ToString();
                lblLastDate.Text = Convert.ToDateTime(DataAccess.ExecuteScalar("SELECT MAX(OrderDate) FROM Sales.SalesOrderHeader")).ToString("yyyy/MM/dd");

                SqlConnection conn = new SqlConnection(DataAccess.ConnectionString);
                SqlCommand cmd = new SqlCommand("dbo.uspLabGetSalesOrders", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Top", 10);
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                da.Fill(dt);
                gvRecent.DataSource = dt;
                gvRecent.DataBind();
            }
            catch (Exception ex)
            {
                lblError.Text = ex.ToString();
            }
        }
    }
}
