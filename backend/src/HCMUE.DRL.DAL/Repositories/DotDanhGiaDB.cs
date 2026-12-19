using HCMUE.DRL.DAL.Database;
using HCMUE.DRL.DAL.Records;
using Npgsql;

namespace HCMUE.DRL.DAL.Repositories;

public sealed class DotDanhGiaDB : IDotDanhGiaDB
{
    private readonly DbConnectionFactory _factory;

    public DotDanhGiaDB(DbConnectionFactory factory) => _factory = factory;

    public async Task<List<DotDanhGiaRecord>> GetAllAsync(CancellationToken ct = default)
    {
        const string sql = @"
            SELECT d.MaDot, d.TenDot, d.HocKy, d.NamHoc, d.NgayBatDau, d.NgayKetThuc, d.HanKhieuNai, d.TrangThai,
                   (SELECT COUNT(*) FROM PhieuDanhGia p WHERE p.MaDot = d.MaDot)::int AS SoPhieu
            FROM DotDanhGia d
            ORDER BY d.NamHoc DESC, d.HocKy DESC, d.NgayBatDau DESC;";
        var list = new List<DotDanhGiaRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(Map(r));
        return list;
    }

    public async Task<DotDanhGiaRecord?> GetByMaDotAsync(string maDot, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT d.MaDot, d.TenDot, d.HocKy, d.NamHoc, d.NgayBatDau, d.NgayKetThuc, d.HanKhieuNai, d.TrangThai,
                   (SELECT COUNT(*) FROM PhieuDanhGia p WHERE p.MaDot = d.MaDot)::int AS SoPhieu
            FROM DotDanhGia d
            WHERE d.MaDot = @maDot;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maDot", maDot);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<bool> ExistsHocKyNamHocAsync(int hocKy, string namHoc, string? excludeMaDot = null, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT COUNT(*) FROM DotDanhGia
            WHERE HocKy = @hocKy AND NamHoc = @namHoc AND (@exclude IS NULL OR MaDot <> @exclude);";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("hocKy", (short)hocKy);
        cmd.Parameters.AddWithValue("namHoc", namHoc);
        cmd.Parameters.AddWithValue("exclude", (object?)excludeMaDot ?? DBNull.Value);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    public async Task<int> CountPhieuInDotAsync(string maDot, CancellationToken ct = default)
    {
        const string sql = "SELECT COUNT(*) FROM PhieuDanhGia WHERE MaDot = @maDot;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maDot", maDot);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task InsertAsync(DotDanhGiaRecord dot, CancellationToken ct = default)
    {
        const string sql = @"
            INSERT INTO DotDanhGia (MaDot, TenDot, HocKy, NamHoc, NgayBatDau, NgayKetThuc, HanKhieuNai, TrangThai)
            VALUES (@maDot, @tenDot, @hocKy, @namHoc, @ngayBatDau, @ngayKetThuc, @hanKhieuNai, @trangThai);";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maDot", dot.MaDot);
        cmd.Parameters.AddWithValue("tenDot", dot.TenDot);
        cmd.Parameters.AddWithValue("hocKy", (short)dot.HocKy);
        cmd.Parameters.AddWithValue("namHoc", dot.NamHoc);
        cmd.Parameters.AddWithValue("ngayBatDau", dot.NgayBatDau);
        cmd.Parameters.AddWithValue("ngayKetThuc", dot.NgayKetThuc);
        cmd.Parameters.AddWithValue("hanKhieuNai", dot.HanKhieuNai);
        cmd.Parameters.AddWithValue("trangThai", dot.TrangThai);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task UpdateAsync(DotDanhGiaRecord dot, CancellationToken ct = default)
    {
        const string sql = @"
            UPDATE DotDanhGia
            SET TenDot = @tenDot, HocKy = @hocKy, NamHoc = @namHoc,
                NgayBatDau = @ngayBatDau, NgayKetThuc = @ngayKetThuc,
                HanKhieuNai = @hanKhieuNai, TrangThai = @trangThai
            WHERE MaDot = @maDot;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maDot", dot.MaDot);
        cmd.Parameters.AddWithValue("tenDot", dot.TenDot);
        cmd.Parameters.AddWithValue("hocKy", (short)dot.HocKy);
        cmd.Parameters.AddWithValue("namHoc", dot.NamHoc);
        cmd.Parameters.AddWithValue("ngayBatDau", dot.NgayBatDau);
        cmd.Parameters.AddWithValue("ngayKetThuc", dot.NgayKetThuc);
        cmd.Parameters.AddWithValue("hanKhieuNai", dot.HanKhieuNai);
        cmd.Parameters.AddWithValue("trangThai", dot.TrangThai);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task UpdateTrangThaiAsync(string maDot, string trangThai, CancellationToken ct = default)
    {
        const string sql = "UPDATE DotDanhGia SET TrangThai = @trangThai WHERE MaDot = @maDot;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maDot", maDot);
        cmd.Parameters.AddWithValue("trangThai", trangThai);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteAsync(string maDot, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM DotDanhGia WHERE MaDot = @maDot;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maDot", maDot);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static DotDanhGiaRecord Map(NpgsqlDataReader r) => new()
    {
        MaDot = r.GetString(0),
        TenDot = r.GetString(1),
        HocKy = r.GetInt16(2),
        NamHoc = r.GetString(3),
        NgayBatDau = r.GetDateTime(4),
        NgayKetThuc = r.GetDateTime(5),
        HanKhieuNai = r.GetDateTime(6),
        TrangThai = r.GetString(7),
        SoPhieu = r.GetInt32(8)
    };
}
