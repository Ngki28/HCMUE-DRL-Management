using HCMUE.DRL.DAL.Database;
using HCMUE.DRL.DAL.Records;
using Npgsql;

namespace HCMUE.DRL.DAL.Repositories;

public sealed class NguoiQuanLyDB : INguoiQuanLyDB
{
    private readonly DbConnectionFactory _factory;

    public NguoiQuanLyDB(DbConnectionFactory factory) => _factory = factory;

    public async Task<NguoiQuanLyRecord?> GetByMaNQLAsync(string maNQL, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT MaNQL, HoTen, VaiTro, DonVi, LopPhuTrach, Email, SoDienThoai, MatKhauHash, MaSV, TrangThai
            FROM NguoiQuanLy WHERE MaNQL = @maNQL;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maNQL", maNQL);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<List<NguoiQuanLyRecord>> GetAllAsync(CancellationToken ct = default)
    {
        const string sql = @"
            SELECT MaNQL, HoTen, VaiTro, DonVi, LopPhuTrach, Email, SoDienThoai, MatKhauHash, MaSV, TrangThai
            FROM NguoiQuanLy ORDER BY VaiTro, DonVi, MaNQL;";
        var list = new List<NguoiQuanLyRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(Map(r));
        return list;
    }

    public async Task<bool> UpdatePasswordHashAsync(string maNQL, string newHash, CancellationToken ct = default)
    {
        const string sql = "UPDATE NguoiQuanLy SET MatKhauHash = @hash WHERE MaNQL = @maNQL;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("hash", newHash);
        cmd.Parameters.AddWithValue("maNQL", maNQL);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    private static NguoiQuanLyRecord Map(NpgsqlDataReader r) => new()
    {
        MaNQL = r.GetString(0),
        HoTen = r.GetString(1),
        VaiTro = r.GetString(2),
        DonVi = r.GetString(3),
        LopPhuTrach = r.IsDBNull(4) ? null : r.GetString(4),
        Email = r.GetString(5),
        SoDienThoai = r.IsDBNull(6) ? null : r.GetString(6),
        MatKhauHash = r.GetString(7),
        MaSV = r.IsDBNull(8) ? null : r.GetString(8),
        TrangThai = r.GetBoolean(9)
    };
}
