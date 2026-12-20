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

    public static async Task<int> ResetAndRunSqlFileAsync(DbConnectionFactory factory, string sqlFilePath, CancellationToken ct = default)
    {
        if (!File.Exists(sqlFilePath))
            throw new FileNotFoundException($"Không tìm thấy tệp SQL khởi tạo: {sqlFilePath}", sqlFilePath);

        const string dropSql = @"
            DROP TABLE IF EXISTS ThongBao CASCADE;
            DROP TABLE IF EXISTS DonKhieuNai CASCADE;
            DROP TABLE IF EXISTS LichSuDuyetPhieu CASCADE;
            DROP TABLE IF EXISTS MinhChungHoatDong CASCADE;
            DROP TABLE IF EXISTS ChiTietPhieuDanhGia CASCADE;
            DROP TABLE IF EXISTS PhieuDanhGia CASCADE;
            DROP TABLE IF EXISTS NguoiQuanLy CASCADE;
            DROP TABLE IF EXISTS TieuChi CASCADE;
            DROP TABLE IF EXISTS DotDanhGia CASCADE;
            DROP TABLE IF EXISTS SinhVien CASCADE;";

        var sql = await File.ReadAllTextAsync(sqlFilePath, ct);
        await using var conn = await factory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        try
        {
            await using (var dropCmd = new NpgsqlCommand(dropSql, conn, tx) { CommandTimeout = 60 })
                await dropCmd.ExecuteNonQueryAsync(ct);
            await using var cmd = new NpgsqlCommand(sql, conn, tx) { CommandTimeout = 120 };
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
