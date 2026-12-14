using System;

namespace AwSales.WebForms
{
    public partial class SiteMaster : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            lblUser.Text = Session["UserName"] == null ? "(未登入)" : Session["UserName"].ToString();
        }
    }
}
