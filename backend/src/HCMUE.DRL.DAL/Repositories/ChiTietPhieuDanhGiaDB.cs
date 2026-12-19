using HCMUE.DRL.DAL.Database;
using HCMUE.DRL.DAL.Records;
using Npgsql;

namespace HCMUE.DRL.DAL.Repositories;

public sealed class ChiTietPhieuDanhGiaDB : IChiTietPhieuDanhGiaDB
{
    private readonly DbConnectionFactory _factory;

    public ChiTietPhieuDanhGiaDB(DbConnectionFactory factory) => _factory = factory;

    public async Task<List<ChiTietPhieuDanhGiaRecord>> GetByPhieuAsync(int maPhieu, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT ct.MaChiTiet, ct.MaPhieu, tc.MaTC, tc.MaTCCha, tc.MaHienThi, tc.TenTC,
                   tc.LoaiTieuChi, tc.DiemToiThieu, tc.DiemToiDa, tc.YeuCauMinhChung,
                   ct.DiemSVTuCham, ct.DiemLopDuyet, ct.DiemCVHTDuyet, ct.GhiChu,
                   (SELECT COUNT(*) FROM MinhChungHoatDong mc WHERE mc.MaPhieu = ct.MaPhieu AND mc.MaTC = tc.MaTC)::int AS SoMC,
                   (SELECT COUNT(*) FROM MinhChungHoatDong mc WHERE mc.MaPhieu = ct.MaPhieu AND mc.MaTC = tc.MaTC AND mc.TrangThaiKiemTra = 'HopLe')::int AS SoMCHopLe
            FROM ChiTietPhieuDanhGia ct
            JOIN TieuChi tc ON tc.MaTC = ct.MaTC
            WHERE ct.MaPhieu = @maPhieu
            ORDER BY tc.MaHienThi, tc.MaTC;";
        var list = new List<ChiTietPhieuDanhGiaRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maPhieu", maPhieu);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(Map(r));
        return list;
    }

    public async Task<ChiTietPhieuDanhGiaRecord?> GetByPhieuAndTCAsync(int maPhieu, string maTC, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT ct.MaChiTiet, ct.MaPhieu, tc.MaTC, tc.MaTCCha, tc.MaHienThi, tc.TenTC,
                   tc.LoaiTieuChi, tc.DiemToiThieu, tc.DiemToiDa, tc.YeuCauMinhChung,
                   ct.DiemSVTuCham, ct.DiemLopDuyet, ct.DiemCVHTDuyet, ct.GhiChu,
                   (SELECT COUNT(*) FROM MinhChungHoatDong mc WHERE mc.MaPhieu = ct.MaPhieu AND mc.MaTC = tc.MaTC)::int AS SoMC,
                   (SELECT COUNT(*) FROM MinhChungHoatDong mc WHERE mc.MaPhieu = ct.MaPhieu AND mc.MaTC = tc.MaTC AND mc.TrangThaiKiemTra = 'HopLe')::int AS SoMCHopLe
            FROM ChiTietPhieuDanhGia ct
            JOIN TieuChi tc ON tc.MaTC = ct.MaTC
            WHERE ct.MaPhieu = @maPhieu AND ct.MaTC = @maTC;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maPhieu", maPhieu);
        cmd.Parameters.AddWithValue("maTC", maTC);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task UpsertAsync(int maPhieu, string maTC, double diemSVTuCham, double? diemLopDuyet, double? diemCVHTDuyet, string? ghiChu, CancellationToken ct = default)
    {
        const string sql = @"
            INSERT INTO ChiTietPhieuDanhGia (MaPhieu, MaTC, DiemSVTuCham, DiemLopDuyet, DiemCVHTDuyet, GhiChu)
            VALUES (@maPhieu, @maTC, @diemSV, @diemLop, @diemCVHT, @ghiChu)
            ON CONFLICT (MaPhieu, MaTC) DO UPDATE
            SET DiemSVTuCham = EXCLUDED.DiemSVTuCham,
                DiemLopDuyet = EXCLUDED.DiemLopDuyet,
                DiemCVHTDuyet = EXCLUDED.DiemCVHTDuyet,
                GhiChu = EXCLUDED.GhiChu;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maPhieu", maPhieu);
        cmd.Parameters.AddWithValue("maTC", maTC);
        cmd.Parameters.AddWithValue("diemSV", diemSVTuCham);
        cmd.Parameters.AddWithValue("diemLop", (object?)diemLopDuyet ?? DBNull.Value);
        cmd.Parameters.AddWithValue("diemCVHT", (object?)diemCVHTDuyet ?? DBNull.Value);
        cmd.Parameters.AddWithValue("ghiChu", (object?)ghiChu ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static ChiTietPhieuDanhGiaRecord Map(NpgsqlDataReader r) => new()
    {
        MaChiTiet = r.GetInt32(0),
        MaPhieu = r.GetInt32(1),
        MaTC = r.GetString(2),
        MaTCCha = r.IsDBNull(3) ? null : r.GetString(3),
        MaHienThi = r.GetString(4),
        TenTC = r.GetString(5),
        LoaiTieuChi = r.GetString(6),
        DiemToiThieu = r.GetDouble(7),
        DiemToiDa = r.GetDouble(8),
        YeuCauMinhChung = r.GetBoolean(9),
        DiemSVTuCham = r.GetDouble(10),
        DiemLopDuyet = r.IsDBNull(11) ? null : r.GetDouble(11),
        DiemCVHTDuyet = r.IsDBNull(12) ? null : r.GetDouble(12),
        GhiChu = r.IsDBNull(13) ? null : r.GetString(13),
        SoMinhChung = r.GetInt32(14),
        SoMinhChungHopLe = r.GetInt32(15)
    };
}
