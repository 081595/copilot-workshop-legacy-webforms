using AwSales.Mvc.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AwSales.Mvc.Tests.UnitTests;

public sealed class ConnectionStringResolverTests
{
    private static readonly Func<string, string?> NoEnv = _ => null;

    [Fact]
    public void Resolve_ReadsFromConfigurationAndSetsTrustServerCertificateWhenOmitted()
    {
        var config = BuildConfig("Server=localhost,1433;Database=AdventureWorks;User Id=sa;Password=secret;");

        var resolved = ConnectionStringResolver.Resolve(config, NoEnv);
        var builder = new SqlConnectionStringBuilder(resolved);

        Assert.Equal("localhost,1433", builder.DataSource);
        Assert.Equal("AdventureWorks", builder.InitialCatalog);
        Assert.Equal("sa", builder.UserID);
        Assert.Equal("secret", builder.Password);
        Assert.True(builder.TrustServerCertificate);
    }

    [Fact]
    public void Resolve_PreservesExplicitTrustServerCertificateFalse()
    {
        var config = BuildConfig(
            "Server=db.example.local;Database=AdventureWorks;User Id=app;Password=pw;TrustServerCertificate=False;");

        var resolved = ConnectionStringResolver.Resolve(config, NoEnv);
        var builder = new SqlConnectionStringBuilder(resolved);

        Assert.False(builder.TrustServerCertificate);
    }

    [Fact]
    public void Resolve_OverridesWithEnvironmentVariables()
    {
        var config = BuildConfig("Server=localhost,1433;Database=AdventureWorks;User Id=sa;Password=old;");
        var envVars = new Dictionary<string, string?>
        {
            ["_DB_HOST"] = "sql-prod,1433",
            ["_DB_NAME"] = "AdventureWorksProd",
            ["_DB_USER"] = "aw_user",
            ["_DB_PASS"] = "NewP@ss!"
        };

        var resolved = ConnectionStringResolver.Resolve(config, key => envVars.GetValueOrDefault(key));
        var builder = new SqlConnectionStringBuilder(resolved);

        Assert.Equal("sql-prod,1433", builder.DataSource);
        Assert.Equal("AdventureWorksProd", builder.InitialCatalog);
        Assert.Equal("aw_user", builder.UserID);
        Assert.Equal("NewP@ss!", builder.Password);
        Assert.True(builder.TrustServerCertificate);
    }

    [Fact]
    public void Resolve_WorksFromEnvironmentVariablesWhenConfigIsEmpty()
    {
        var config = BuildConfig(null);
        var envVars = new Dictionary<string, string?>
        {
            ["_DB_HOST"] = "127.0.0.1,1433",
            ["_DB_NAME"] = "AdventureWorks",
            ["_DB_USER"] = "sa",
            ["_DB_PASS"] = "Test1234!"
        };

        var resolved = ConnectionStringResolver.Resolve(config, key => envVars.GetValueOrDefault(key));
        var builder = new SqlConnectionStringBuilder(resolved);

        Assert.Equal("127.0.0.1,1433", builder.DataSource);
        Assert.Equal("AdventureWorks", builder.InitialCatalog);
        Assert.Equal("sa", builder.UserID);
        Assert.Equal("Test1234!", builder.Password);
        Assert.True(builder.TrustServerCertificate);
    }

    [Fact]
    public void Resolve_IgnoresWhitespaceEnvironmentOverrides()
    {
        var config = BuildConfig("Server=localhost,1433;Database=AdventureWorks;User Id=sa;Password=pw;");
        var envVars = new Dictionary<string, string?>
        {
            ["_DB_HOST"] = "   ",
            ["_DB_NAME"] = "",
            ["_DB_USER"] = "\t",
            ["_DB_PASS"] = ""
        };

        var resolved = ConnectionStringResolver.Resolve(config, key => envVars.GetValueOrDefault(key));
        var builder = new SqlConnectionStringBuilder(resolved);

        Assert.Equal("localhost,1433", builder.DataSource);
        Assert.Equal("AdventureWorks", builder.InitialCatalog);
        Assert.Equal("sa", builder.UserID);
        Assert.Equal("pw", builder.Password);
    }

    [Fact]
    public void Resolve_NullConfiguration_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ConnectionStringResolver.Resolve(null!, NoEnv));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Server=localhost,1433;")]
    [InlineData("Database=AdventureWorks;")]
    public void Resolve_MissingHostOrDatabase_ThrowsInvalidOperationException(string? baseConn)
    {
        var config = BuildConfig(baseConn);

        var ex = Assert.Throws<InvalidOperationException>(
            () => ConnectionStringResolver.Resolve(config, NoEnv));

        Assert.Contains(ConnectionStringResolver.ConnectionName, ex.Message);
    }

    private static IConfiguration BuildConfig(string? connectionString)
    {
        var dict = new Dictionary<string, string?>();
        if (connectionString is not null)
        {
            dict[$"ConnectionStrings:{ConnectionStringResolver.ConnectionName}"] = connectionString;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(dict)
            .Build();
    }
}
