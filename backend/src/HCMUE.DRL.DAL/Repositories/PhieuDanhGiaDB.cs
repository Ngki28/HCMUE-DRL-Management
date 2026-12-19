using HCMUE.DRL.DAL.Database;
using HCMUE.DRL.DAL.Records;
using Npgsql;

namespace HCMUE.DRL.DAL.Repositories;

public sealed class PhieuDanhGiaDB : IPhieuDanhGiaDB
{
    private readonly DbConnectionFactory _factory;

    public PhieuDanhGiaDB(DbConnectionFactory factory) => _factory = factory;

    private const string BaseSelect = @"
        SELECT p.MaPhieu, p.MaSV, sv.HoTen, sv.Lop, sv.Khoa,
               p.MaDot, d.TenDot, d.TrangThai, d.NgayBatDau, d.NgayKetThuc, d.HanKhieuNai,
               p.NgayNop, p.DiemSVTuCham, p.DiemLopDuyet, p.DiemCVHTDuyet, p.DiemTruongDuyet,
               p.TongDiem, p.XepLoai, p.TrangThai,
               p.DuongDanBienBan, p.BienBanTenTep, p.BienBanDungLuongKB,
               (p.BienBanDuLieu IS NOT NULL) AS CoDuLieuBienBan
        FROM PhieuDanhGia p
        JOIN SinhVien sv ON sv.MaSV = p.MaSV
        JOIN DotDanhGia d ON d.MaDot = p.MaDot ";

    public async Task<PhieuDanhGiaRecord?> GetByIdAsync(int maPhieu, CancellationToken ct = default)
    {
        var sql = BaseSelect + "WHERE p.MaPhieu = @id;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", maPhieu);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<PhieuDanhGiaRecord?> GetBySinhVienAndDotAsync(string maSV, string maDot, CancellationToken ct = default)
    {
        var sql = BaseSelect + "WHERE p.MaSV = @maSV AND p.MaDot = @maDot;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maSV", maSV);
        cmd.Parameters.AddWithValue("maDot", maDot);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<List<PhieuDanhGiaRecord>> GetBySinhVienAsync(string maSV, CancellationToken ct = default)
    {
        var sql = BaseSelect + "WHERE p.MaSV = @maSV ORDER BY d.NamHoc DESC, d.HocKy DESC;";
        var list = new List<PhieuDanhGiaRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maSV", maSV);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(Map(r));
        return list;
    }

    public async Task<List<PhieuDanhGiaRecord>> GetByDotAsync(string maDot, string? khoa = null, string? lop = null, CancellationToken ct = default)
    {
        var sql = BaseSelect + @"
            WHERE p.MaDot = @maDot
              AND (@khoa IS NULL OR sv.Khoa = @khoa)
              AND (@lop IS NULL OR sv.Lop = @lop)
            ORDER BY sv.Khoa, sv.Lop, sv.MaSV;";
        var list = new List<PhieuDanhGiaRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maDot", maDot);
        cmd.Parameters.AddWithValue("khoa", (object?)khoa ?? DBNull.Value);
        cmd.Parameters.AddWithValue("lop", (object?)lop ?? DBNull.Value);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(Map(r));
        return list;
    }

    public async Task<int> InsertAsync(PhieuDanhGiaRecord p, CancellationToken ct = default)
    {
        const string sql = @"
            INSERT INTO PhieuDanhGia (MaSV, MaDot, NgayNop, DiemSVTuCham, DiemLopDuyet, DiemCVHTDuyet, DiemTruongDuyet, TongDiem, XepLoai, TrangThai, DuongDanBienBan)
            VALUES (@maSV, @maDot, @ngayNop, @diemSV, @diemLop, @diemCVHT, @diemTruong, @tong, @xepLoai, @trangThai, @bienBan)
            RETURNING MaPhieu;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maSV", p.MaSV);
        cmd.Parameters.AddWithValue("maDot", p.MaDot);
        cmd.Parameters.AddWithValue("ngayNop", (object?)p.NgayNop ?? DBNull.Value);
        cmd.Parameters.AddWithValue("diemSV", p.DiemSVTuCham);
        cmd.Parameters.AddWithValue("diemLop", (object?)p.DiemLopDuyet ?? DBNull.Value);
        cmd.Parameters.AddWithValue("diemCVHT", (object?)p.DiemCVHTDuyet ?? DBNull.Value);
        cmd.Parameters.AddWithValue("diemTruong", (object?)p.DiemTruongDuyet ?? DBNull.Value);
        cmd.Parameters.AddWithValue("tong", p.TongDiem);
        cmd.Parameters.AddWithValue("xepLoai", (object?)p.XepLoai ?? DBNull.Value);
        cmd.Parameters.AddWithValue("trangThai", p.TrangThai);
        cmd.Parameters.AddWithValue("bienBan", (object?)p.DuongDanBienBan ?? DBNull.Value);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task UpdateScoresAndStatusAsync(PhieuDanhGiaRecord p, CancellationToken ct = default)
    {
        const string sql = @"
            UPDATE PhieuDanhGia
            SET NgayNop = @ngayNop,
                DiemSVTuCham = @diemSV,
                DiemLopDuyet = @diemLop,
                DiemCVHTDuyet = @diemCVHT,
                DiemTruongDuyet = @diemTruong,
                TongDiem = @tong,
                XepLoai = @xepLoai,
                TrangThai = @trangThai,
                DuongDanBienBan = @bienBan
            WHERE MaPhieu = @id;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", p.MaPhieu);
        cmd.Parameters.AddWithValue("ngayNop", (object?)p.NgayNop ?? DBNull.Value);
        cmd.Parameters.AddWithValue("diemSV", p.DiemSVTuCham);
        cmd.Parameters.AddWithValue("diemLop", (object?)p.DiemLopDuyet ?? DBNull.Value);
        cmd.Parameters.AddWithValue("diemCVHT", (object?)p.DiemCVHTDuyet ?? DBNull.Value);
        cmd.Parameters.AddWithValue("diemTruong", (object?)p.DiemTruongDuyet ?? DBNull.Value);
        cmd.Parameters.AddWithValue("tong", p.TongDiem);
        cmd.Parameters.AddWithValue("xepLoai", (object?)p.XepLoai ?? DBNull.Value);
        cmd.Parameters.AddWithValue("trangThai", p.TrangThai);
        cmd.Parameters.AddWithValue("bienBan", (object?)p.DuongDanBienBan ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task UpdateBienBanAsync(int maPhieu, string duongDan, string tenTep, int dungLuongKB, byte[] data, CancellationToken ct = default)
    {
        const string sql = @"
            UPDATE PhieuDanhGia
            SET DuongDanBienBan = @duongDan, BienBanTenTep = @tenTep,
                BienBanDungLuongKB = @size, BienBanDuLieu = @data
            WHERE MaPhieu = @id;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", maPhieu);
        cmd.Parameters.AddWithValue("duongDan", duongDan);
        cmd.Parameters.AddWithValue("tenTep", tenTep);
        cmd.Parameters.AddWithValue("size", dungLuongKB);
        cmd.Parameters.AddWithValue("data", data);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<FilePayloadRecord?> GetBienBanFileAsync(int maPhieu, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT BienBanTenTep, BienBanDuLieu
            FROM PhieuDanhGia
            WHERE MaPhieu = @id AND BienBanDuLieu IS NOT NULL;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", maPhieu);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        return new FilePayloadRecord
        {
            TenTep = r.IsDBNull(0) ? "BienBanHopLop.pdf" : r.GetString(0),
            DinhDang = "PDF",
            DuLieu = (byte[])r[1]
        };
    }

    private static PhieuDanhGiaRecord Map(NpgsqlDataReader r) => new()
    {
        MaPhieu = r.GetInt32(0),
        MaSV = r.GetString(1),
        HoTenSV = r.GetString(2),
        Lop = r.GetString(3),
        Khoa = r.GetString(4),
        MaDot = r.GetString(5),
        TenDot = r.GetString(6),
        TrangThaiDot = r.GetString(7),
        NgayBatDau = r.GetDateTime(8),
        NgayKetThuc = r.GetDateTime(9),
        HanKhieuNai = r.GetDateTime(10),
        NgayNop = r.IsDBNull(11) ? null : r.GetDateTime(11),
        DiemSVTuCham = r.GetDouble(12),
        DiemLopDuyet = r.IsDBNull(13) ? null : r.GetDouble(13),
        DiemCVHTDuyet = r.IsDBNull(14) ? null : r.GetDouble(14),
        DiemTruongDuyet = r.IsDBNull(15) ? null : r.GetDouble(15),
        TongDiem = r.GetDouble(16),
        XepLoai = r.IsDBNull(17) ? null : r.GetString(17),
        TrangThai = r.GetString(18),
        DuongDanBienBan = r.IsDBNull(19) ? null : r.GetString(19),
        BienBanTenTep = r.IsDBNull(20) ? null : r.GetString(20),
        BienBanDungLuongKB = r.IsDBNull(21) ? null : r.GetInt32(21),
        CoDuLieuBienBan = r.GetBoolean(22)
    };
}
