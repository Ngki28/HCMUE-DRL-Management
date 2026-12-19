using HCMUE.DRL.DAL.Database;
using HCMUE.DRL.DAL.Records;
using Npgsql;

namespace HCMUE.DRL.DAL.Repositories;

public sealed class MinhChungHoatDongDB : IMinhChungHoatDongDB
{
    private readonly DbConnectionFactory _factory;

    public MinhChungHoatDongDB(DbConnectionFactory factory) => _factory = factory;

    public async Task<List<MinhChungHoatDongRecord>> GetByPhieuAsync(int maPhieu, string? maTC = null, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT mc.MaMC, mc.MaPhieu, mc.MaTC, tc.MaHienThi, tc.TenTC,
                   mc.MoTaHoatDong, mc.TenTep, mc.DuongDan, mc.DinhDang, mc.DungLuongKB,
                   mc.NgayTaiLen, mc.TrangThaiKiemTra, mc.GhiChuKiemTra,
                   (mc.DuLieuTep IS NOT NULL) AS CoDuLieuTep
            FROM MinhChungHoatDong mc
            JOIN TieuChi tc ON tc.MaTC = mc.MaTC
            WHERE mc.MaPhieu = @maPhieu
              AND (@maTC IS NULL OR mc.MaTC = @maTC)
            ORDER BY tc.MaHienThi, mc.NgayTaiLen DESC, mc.MaMC DESC;";
        var list = new List<MinhChungHoatDongRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddInt("maPhieu", maPhieu);
        cmd.AddVarchar("maTC", maTC);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(Map(r));
        return list;
    }

    public async Task<MinhChungHoatDongRecord?> GetByIdAsync(int maMC, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT mc.MaMC, mc.MaPhieu, mc.MaTC, tc.MaHienThi, tc.TenTC,
                   mc.MoTaHoatDong, mc.TenTep, mc.DuongDan, mc.DinhDang, mc.DungLuongKB,
                   mc.NgayTaiLen, mc.TrangThaiKiemTra, mc.GhiChuKiemTra,
                   (mc.DuLieuTep IS NOT NULL) AS CoDuLieuTep
            FROM MinhChungHoatDong mc
            JOIN TieuChi tc ON tc.MaTC = mc.MaTC
            WHERE mc.MaMC = @maMC;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maMC", maMC);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<FilePayloadRecord?> GetFileAsync(int maMC, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT TenTep, DinhDang, DuLieuTep
            FROM MinhChungHoatDong
            WHERE MaMC = @maMC AND DuLieuTep IS NOT NULL;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maMC", maMC);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        return new FilePayloadRecord
        {
            TenTep = r.GetString(0),
            DinhDang = r.GetString(1),
            DuLieu = (byte[])r[2]
        };
    }

    public async Task<int> InsertAsync(MinhChungHoatDongRecord mc, byte[]? fileData, CancellationToken ct = default)
    {
        const string sql = @"
            INSERT INTO MinhChungHoatDong
                (MaPhieu, MaTC, MoTaHoatDong, TenTep, DuongDan, DinhDang, DungLuongKB, DuLieuTep, NgayTaiLen, TrangThaiKiemTra, GhiChuKiemTra)
            VALUES
                (@maPhieu, @maTC, @moTa, @tenTep, @duongDan, @dinhDang, @size, @data, @ngayTaiLen, @trangThai, @ghiChu)
            RETURNING MaMC;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddInt("maPhieu", mc.MaPhieu);
        cmd.AddVarchar("maTC", mc.MaTC);
        cmd.AddVarchar("moTa", mc.MoTaHoatDong);
        cmd.AddVarchar("tenTep", mc.TenTep);
        cmd.AddVarchar("duongDan", mc.DuongDan);
        cmd.AddVarchar("dinhDang", mc.DinhDang);
        cmd.AddInt("size", mc.DungLuongKB);
        cmd.AddBytea("data", fileData);
        cmd.AddTimestamp("ngayTaiLen", mc.NgayTaiLen);
        cmd.AddVarchar("trangThai", mc.TrangThaiKiemTra);
        cmd.AddVarchar("ghiChu", mc.GhiChuKiemTra);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task ReplaceFileAsync(int maMC, string tenTep, string duongDan, string dinhDang, int dungLuongKB, byte[] fileData, string? moTaHoatDong, CancellationToken ct = default)
    {
        const string sql = @"
            UPDATE MinhChungHoatDong
            SET TenTep = @tenTep, DuongDan = @duongDan, DinhDang = @dinhDang,
                DungLuongKB = @size, DuLieuTep = @data,
                MoTaHoatDong = COALESCE(@moTa, MoTaHoatDong),
                NgayTaiLen = @now,
                TrangThaiKiemTra = 'ChoKiemTra',
                GhiChuKiemTra = NULL
            WHERE MaMC = @maMC;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddInt("maMC", maMC);
        cmd.AddVarchar("tenTep", tenTep);
        cmd.AddVarchar("duongDan", duongDan);
        cmd.AddVarchar("dinhDang", dinhDang);
        cmd.AddInt("size", dungLuongKB);
        cmd.AddBytea("data", fileData);
        cmd.AddVarchar("moTa", moTaHoatDong);
        cmd.AddTimestamp("now", DateTime.Now);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task UpdateReviewAsync(int maMC, string trangThaiKiemTra, string? ghiChuKiemTra, CancellationToken ct = default)
    {
        const string sql = @"
            UPDATE MinhChungHoatDong
            SET TrangThaiKiemTra = @trangThai, GhiChuKiemTra = @ghiChu
            WHERE MaMC = @maMC;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddInt("maMC", maMC);
        cmd.AddVarchar("trangThai", trangThaiKiemTra);
        cmd.AddVarchar("ghiChu", ghiChuKiemTra);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteAsync(int maMC, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM MinhChungHoatDong WHERE MaMC = @maMC;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maMC", maMC);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> HasValidEvidenceAsync(int maPhieu, string maTC, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT COUNT(*) FROM MinhChungHoatDong
            WHERE MaPhieu = @maPhieu AND MaTC = @maTC AND TrangThaiKiemTra = 'HopLe';";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maPhieu", maPhieu);
        cmd.Parameters.AddWithValue("maTC", maTC);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    private static MinhChungHoatDongRecord Map(NpgsqlDataReader r) => new()
    {
        MaMC = r.GetInt32(0),
        MaPhieu = r.GetInt32(1),
        MaTC = r.GetString(2),
        MaHienThi = r.IsDBNull(3) ? null : r.GetString(3),
        TenTC = r.IsDBNull(4) ? null : r.GetString(4),
        MoTaHoatDong = r.IsDBNull(5) ? null : r.GetString(5),
        TenTep = r.GetString(6),
        DuongDan = r.GetString(7),
        DinhDang = r.GetString(8),
        DungLuongKB = r.GetInt32(9),
        NgayTaiLen = r.GetDateTime(10),
        TrangThaiKiemTra = r.GetString(11),
        GhiChuKiemTra = r.IsDBNull(12) ? null : r.GetString(12),
        CoDuLieuTep = r.GetBoolean(13)
    };
}
