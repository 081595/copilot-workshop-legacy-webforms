using System;
using System.Data;
using System.Data.SqlClient;

namespace AwSales.WebForms
{
    public static class DataAccess
    {
        public static string ConnectionString
        {
            get
            {
                string server = Environment.GetEnvironmentVariable("TKU_LEGACY_SQL_SERVER");
                if (string.IsNullOrEmpty(server))
                {
                    return "Data Source=localhost;Initial Catalog=AdventureWorks;Integrated Security=True";
                }
                string database = Environment.GetEnvironmentVariable("TKU_LEGACY_SQL_DATABASE");
                if (string.IsNullOrEmpty(database)) database = "AdventureWorks";
                string user = Environment.GetEnvironmentVariable("TKU_LEGACY_SQL_USER");
                if (string.IsNullOrEmpty(user))
                {
                    return "Data Source=" + server + ";Initial Catalog=" + database + ";Integrated Security=True";
                }
                string password = Environment.GetEnvironmentVariable("TKU_LEGACY_SQL_PASSWORD");
                return "Data Source=" + server + ";Initial Catalog=" + database + ";User ID=" + user + ";Password=" + password;
            }
        }

        public static DataTable GetTable(string sql)
        {
            SqlConnection conn = new SqlConnection(ConnectionString);
            SqlDataAdapter da = new SqlDataAdapter(sql, conn);
            DataTable dt = new DataTable();
            da.Fill(dt);
            return dt;
        }

        public static object ExecuteScalar(string sql)
        {
            SqlConnection conn = new SqlConnection(ConnectionString);
            SqlCommand cmd = new SqlCommand(sql, conn);
            conn.Open();
            object result = cmd.ExecuteScalar();
            conn.Close();
            return result;
        }

        public static int ExecuteNonQuery(string sql)
        {
            SqlConnection conn = new SqlConnection(ConnectionString);
            SqlCommand cmd = new SqlCommand(sql, conn);
            conn.Open();
            int rows = cmd.ExecuteNonQuery();
            conn.Close();
            return rows;
        }

        public static string GetStatusText(int status)
        {
            switch (status)
            {
                case 1: return "處理中";
                case 2: return "已核准";
                case 3: return "延後";
                case 4: return "已拒絕";
                case 5: return "已出貨";
                case 6: return "已取消";
                default: return "未知";
            }
        }
    }
}
