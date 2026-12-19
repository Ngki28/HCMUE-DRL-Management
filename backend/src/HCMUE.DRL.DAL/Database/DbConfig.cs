using Npgsql;

namespace HCMUE.DRL.DAL.Database;

public sealed class DbConfig
{
    public string ConnectionString { get; }
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

    public DbConfig(string? rawConnectionString)
    {
        ConnectionString = NormalizeConnectionString(rawConnectionString);
    }

    public static string NormalizeConnectionString(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var trimmed = raw.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var userInfo = uri.UserInfo.Split(':', 2);
        var username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : string.Empty;
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.TrimStart('/');
        if (string.IsNullOrWhiteSpace(database))
            database = "neondb";

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = database,
            Username = username,
            Password = password,
            SslMode = SslMode.Require
        };

        var query = uri.Query.TrimStart('?');
        if (!string.IsNullOrWhiteSpace(query))
        {
            foreach (var part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split('=', 2);
                var key = Uri.UnescapeDataString(kv[0]).ToLowerInvariant();
                var val = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : string.Empty;
                if (key == "sslmode")
                {
                    var normalizedMode = val.Replace("-", string.Empty);
                    if (Enum.TryParse<SslMode>(normalizedMode, ignoreCase: true, out var mode))
                        builder.SslMode = mode;
                }
                else if (key == "channel_binding")
                {
                    var normalizedCb = val.Replace("-", string.Empty);
                    if (Enum.TryParse<ChannelBinding>(normalizedCb, ignoreCase: true, out var cb))
                        builder.ChannelBinding = cb;
                }
            }
        }

        return builder.ConnectionString;
    }

    /// <summary>
    /// Simple .env file loader (no external dependency needed). Does not overwrite existing environment variables.
    /// </summary>
    public static void LoadDotEnvIfPresent(params string[] candidatePaths)
    {
        foreach (var path in candidatePaths)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                continue;

            foreach (var rawLine in File.ReadAllLines(path))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                    continue;
                var idx = line.IndexOf('=');
                if (idx <= 0)
                    continue;
                var key = line[..idx].Trim();
                var value = line[(idx + 1)..].Trim();
                if ((value.StartsWith('"') && value.EndsWith('"') && value.Length >= 2) ||
                    (value.StartsWith('\'') && value.EndsWith('\'') && value.Length >= 2))
                {
                    value = value[1..^1];
                }
                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
                {
                    Environment.SetEnvironmentVariable(key, value);
                }
            }
            break;
        }
    }
}
