using Npgsql;

namespace HCMUE.DRL.DAL.Database;

public static class DbInitializer
{
    public static async Task<int> RunSqlFileAsync(DbConnectionFactory factory, string sqlFilePath, CancellationToken ct = default)
    {
        if (!File.Exists(sqlFilePath))
            throw new FileNotFoundException($"Không tìm thấy tệp SQL khởi tạo: {sqlFilePath}", sqlFilePath);

        var sql = await File.ReadAllTextAsync(sqlFilePath, ct);
        await using var conn = await factory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        try
        {
            await using var cmd = new NpgsqlCommand(sql, conn, tx)
            {
                CommandTimeout = 120
            };
            var affected = await cmd.ExecuteNonQueryAsync(ct);
            await tx.CommitAsync(ct);
            return affected;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public static async Task<bool> TestConnectionAsync(DbConnectionFactory factory, CancellationToken ct = default)
    {
        await using var conn = await factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("SELECT 1", conn);
        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result) == 1;
    }
}
