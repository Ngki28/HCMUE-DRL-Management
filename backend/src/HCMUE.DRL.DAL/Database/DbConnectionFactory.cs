using Npgsql;

namespace HCMUE.DRL.DAL.Database;

public sealed class DbConnectionFactory
{
    private readonly DbConfig _config;

    public DbConnectionFactory(DbConfig config)
    {
        _config = config;
    }

    public bool IsConfigured => _config.IsConfigured;

    public NpgsqlConnection CreateConnection()
    {
        if (!_config.IsConfigured)
        {
            throw new InvalidOperationException(
                "Chưa cấu hình DATABASE_URL cho Neon PostgreSQL. Vui lòng sao chép .env.example thành .env và điền DATABASE_URL.");
        }
        return new NpgsqlConnection(_config.ConnectionString);
    }

    public async Task<NpgsqlConnection> OpenConnectionAsync(CancellationToken ct = default)
    {
        var conn = CreateConnection();
        await conn.OpenAsync(ct);
        return conn;
    }
}
