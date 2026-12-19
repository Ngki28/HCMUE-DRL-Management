using HCMUE.DRL.DAL.Database;
using HCMUE.DRL.DAL.Records;
using Npgsql;

namespace HCMUE.DRL.DAL.Repositories;

public sealed class SinhVienDB : ISinhVienDB
{
    private readonly DbConnectionFactory _factory;

    public SinhVienDB(DbConnectionFactory factory) => _factory = factory;

    public async Task<SinhVienRecord?> GetByMaSVAsync(string maSV, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT MaSV, HoTen, Lop, Khoa, Email, SoDienThoai, MatKhauHash, TrangThai
            FROM SinhVien WHERE MaSV = @maSV;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maSV", maSV);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<List<SinhVienRecord>> GetAllAsync(CancellationToken ct = default)
    {
        const string sql = @"
            SELECT MaSV, HoTen, Lop, Khoa, Email, SoDienThoai, MatKhauHash, TrangThai
            FROM SinhVien ORDER BY Khoa, Lop, MaSV;";
        var list = new List<SinhVienRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(Map(reader));
        return list;
    }

    public async Task<List<SinhVienRecord>> GetByLopAsync(string lop, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT MaSV, HoTen, Lop, Khoa, Email, SoDienThoai, MatKhauHash, TrangThai
            FROM SinhVien WHERE Lop = @lop ORDER BY MaSV;";
        var list = new List<SinhVienRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("lop", lop);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(Map(reader));
        return list;
    }

    public async Task<bool> UpdatePasswordHashAsync(string maSV, string newHash, CancellationToken ct = default)
    {
        const string sql = "UPDATE SinhVien SET MatKhauHash = @hash WHERE MaSV = @maSV;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("hash", newHash);
        cmd.Parameters.AddWithValue("maSV", maSV);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    private static SinhVienRecord Map(NpgsqlDataReader r) => new()
    {
        MaSV = r.GetString(0),
        HoTen = r.GetString(1),
        Lop = r.GetString(2),
        Khoa = r.GetString(3),
        Email = r.GetString(4),
        SoDienThoai = r.IsDBNull(5) ? null : r.GetString(5),
        MatKhauHash = r.GetString(6),
        TrangThai = r.GetBoolean(7)
    };
}
