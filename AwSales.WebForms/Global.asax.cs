using System;

namespace AwSales.WebForms
{
    public class Global : System.Web.HttpApplication
    {
        protected void Session_Start(object sender, EventArgs e)
        {
            Session["UserName"] = "sales01";
            Session["IsSales"] = true;
            Session["Cart"] = null;
        }
    }
}
