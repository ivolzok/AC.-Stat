using System.Globalization;
using Npgsql;

namespace Backend.Infrastructure.Data;

internal static class DatabaseConnectionString
{
    internal static string Build(IConfiguration configuration)
    {
        var section = configuration.GetSection("Database");
        var host = section["Host"];
        var name = section["Name"];
        var username = section["Username"];
        var password = section["Password"];

        if (string.IsNullOrWhiteSpace(host))
            throw new InvalidOperationException("Database:Host is not configured.");

        if (!int.TryParse(section["Port"], NumberStyles.None,
                CultureInfo.InvariantCulture, out var port) || port < 1 || port > 65535)
            throw new InvalidOperationException("Database:Port must be between 1 and 65535.");

        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Database:Name is not configured.");

        if (string.IsNullOrWhiteSpace(username))
            throw new InvalidOperationException("Database:Username is not configured.");

        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Database:Password is not configured.");

        return new NpgsqlConnectionStringBuilder
        {
            Host = host,
            Port = port,
            Database = name,
            Username = username,
            Password = password
        }.ConnectionString;
    }
}
