using Npgsql;

namespace JobTrail.Api.Data;

// Render hands out the database address as a URL (postgresql://user:password@host:port/database),
// but Npgsql only reads "Host=...;Database=..." strings. Normalize turns the first form into the second
// and returns any other value unchanged, so the local user-secrets connection string keeps working.
public static class PostgresConnectionString
{
    private const int DefaultPort = 5432;

    public static string Normalize(string value)
    {
        if (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        var uri = new Uri(value);

        // The user and the password may contain URL-escaped characters (%40 for @, and so on).
        var userInfo = uri.UserInfo.Split(':', 2);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : DefaultPort,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null,
        };

        return builder.ConnectionString;
    }
}
