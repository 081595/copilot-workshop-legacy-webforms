using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AwSales.WebForms
{
    public partial class Customers : Page
    {
        protected void btnSearch_Click(object sender, EventArgs e)
        {
            string sql = "SELECT TOP 200 BusinessEntityID, FirstName, LastName, EmailAddress, PhoneNumber, City, CountryRegionName FROM Sales.vIndividualCustomer WHERE 1 = 1";
            if (txtName.Text != "")
                sql += " AND (FirstName LIKE '%" + txtName.Text + "%' OR LastName LIKE '%" + txtName.Text + "%')";
            if (txtEmail.Text != "")
                sql += " AND EmailAddress LIKE '%" + txtEmail.Text + "%'";
            if (txtCity.Text != "")
                sql += " AND City LIKE '%" + txtCity.Text + "%'";
            sql += " ORDER BY LastName, FirstName";

            try
            {
                DataTable dt = DataAccess.GetTable(sql);
                gvCustomers.DataSource = dt;
                gvCustomers.DataBind();
                litMessage.Text = "搜尋「" + txtName.Text + txtEmail.Text + txtCity.Text + "」的結果：共 " + dt.Rows.Count + " 筆";
            }
            catch (Exception ex)
            {
                litMessage.Text = ex.ToString();
            }
        }
    }
}
