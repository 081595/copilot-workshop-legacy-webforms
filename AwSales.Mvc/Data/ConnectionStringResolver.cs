using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace AwSales.Mvc.Data;

public static class ConnectionStringResolver
{
    public const string ConnectionName = "AdventureWorks";

    public static string Resolve(IConfiguration configuration, Func<string, string?>? getEnvironmentVariable = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var env = getEnvironmentVariable ?? Environment.GetEnvironmentVariable;
        var baseConnectionString = configuration.GetConnectionString(ConnectionName);
        var builder = string.IsNullOrWhiteSpace(baseConnectionString)
            ? new SqlConnectionStringBuilder()
            : new SqlConnectionStringBuilder(baseConnectionString);

        var host = env("_DB_HOST");
        var database = env("_DB_NAME");
        var user = env("_DB_USER");
        var password = env("_DB_PASS");

        if (!string.IsNullOrWhiteSpace(host))
        {
            builder.DataSource = host;
        }

        if (!string.IsNullOrWhiteSpace(database))
        {
            builder.InitialCatalog = database;
        }

        if (!string.IsNullOrWhiteSpace(user))
        {
            builder.UserID = user;
        }

        if (!string.IsNullOrEmpty(password))
        {
            builder.Password = password;
        }

        if (string.IsNullOrWhiteSpace(baseConnectionString) ||
            !baseConnectionString.Contains("TrustServerCertificate", StringComparison.OrdinalIgnoreCase))
        {
            builder.TrustServerCertificate = true;
        }

        if (string.IsNullOrWhiteSpace(builder.DataSource) || string.IsNullOrWhiteSpace(builder.InitialCatalog))
        {
            throw new InvalidOperationException(
                $"Database connection string '{ConnectionName}' is not configured.");
        }

        return builder.ConnectionString;
    }
}
