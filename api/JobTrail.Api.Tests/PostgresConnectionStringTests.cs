using JobTrail.Api.Data;
using Npgsql;

namespace JobTrail.Api.Tests;

public class PostgresConnectionStringTests
{
    [Fact]
    public void Normalize_RenderUrl_BecomesNpgsqlConnectionString()
    {
        var result = PostgresConnectionString.Normalize("postgresql://jobtrail:secret@dpg-abc123-a:5432/jobtrail");

        var builder = new NpgsqlConnectionStringBuilder(result);
        Assert.Equal("dpg-abc123-a", builder.Host);
        Assert.Equal(5432, builder.Port);
        Assert.Equal("jobtrail", builder.Database);
        Assert.Equal("jobtrail", builder.Username);
        Assert.Equal("secret", builder.Password);
    }

    [Fact]
    public void Normalize_UrlWithoutPort_UsesThePostgresDefault()
    {
        var result = PostgresConnectionString.Normalize("postgres://user:pass@db.example.com/app");

        var builder = new NpgsqlConnectionStringBuilder(result);
        Assert.Equal("db.example.com", builder.Host);
        Assert.Equal(5432, builder.Port);
        Assert.Equal("app", builder.Database);
    }

    [Fact]
    public void Normalize_EscapedPassword_IsUnescaped()
    {
        var result = PostgresConnectionString.Normalize("postgresql://user:p%40ss%3Aword@host:6543/app");

        var builder = new NpgsqlConnectionStringBuilder(result);
        Assert.Equal("p@ss:word", builder.Password);
        Assert.Equal(6543, builder.Port);
    }

    [Fact]
    public void Normalize_KeywordConnectionString_IsReturnedUnchanged()
    {
        const string local = "Host=localhost;Port=5433;Database=jobtrail;Username=jobtrail;Password=change-me";

        Assert.Equal(local, PostgresConnectionString.Normalize(local));
    }
}
