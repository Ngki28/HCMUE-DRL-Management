using HCMUE.DRL.DAL.Database;
using HCMUE.DRL.DAL.Records;
using Npgsql;

namespace HCMUE.DRL.DAL.Repositories;

public sealed class DonKhieuNaiDB : IDonKhieuNaiDB
{
    private readonly DbConnectionFactory _factory;

    public DonKhieuNaiDB(DbConnectionFactory factory) => _factory = factory;

    private const string BaseSelect = @"
        SELECT kn.MaDon, kn.MaSV, sv.HoTen, sv.Lop,
               kn.MaPhieu, p.MaDot, d.TenDot,
               kn.MaTC, tc.MaHienThi, tc.TenTC, tc.DiemToiDa, tc.DiemToiThieu,
               COALESCE(ct.DiemCVHTDuyet, ct.DiemLopDuyet, ct.DiemSVTuCham) AS DiemHienTaiTC,
               p.TongDiem,
               kn.MaNQL, nql.HoTen, nql.VaiTro,
               kn.NoiDungKhieuNai, kn.MinhChungBoSung, kn.MinhChungTenTep, kn.MinhChungDinhDang, kn.MinhChungDungLuongKB,
               (kn.MinhChungDuLieu IS NOT NULL) AS CoDuLieuMC,
               kn.NgayGui, kn.TrangThai, kn.KetQuaXuLy, kn.NgayXuLy
        FROM DonKhieuNai kn
        JOIN SinhVien sv ON sv.MaSV = kn.MaSV
        JOIN PhieuDanhGia p ON p.MaPhieu = kn.MaPhieu
        JOIN DotDanhGia d ON d.MaDot = p.MaDot
        LEFT JOIN TieuChi tc ON tc.MaTC = kn.MaTC
        LEFT JOIN ChiTietPhieuDanhGia ct ON ct.MaPhieu = kn.MaPhieu AND ct.MaTC = kn.MaTC
        LEFT JOIN NguoiQuanLy nql ON nql.MaNQL = kn.MaNQL ";

    public async Task<List<DonKhieuNaiRecord>> GetBySinhVienAsync(string maSV, CancellationToken ct = default)
    {
        var sql = BaseSelect + "WHERE kn.MaSV = @maSV ORDER BY kn.NgayGui DESC, kn.MaDon DESC;";
        var list = new List<DonKhieuNaiRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maSV", maSV);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(Map(r));
        return list;
    }

    public async Task<List<DonKhieuNaiRecord>> GetForManagerAsync(string? lopPhuTrach, string? trangThai = null, CancellationToken ct = default)
    {
        var sql = BaseSelect + @"
            WHERE (@lop IS NULL OR sv.Lop = @lop)
              AND (@trangThai IS NULL OR kn.TrangThai = @trangThai)
            ORDER BY CASE WHEN kn.TrangThai IN ('ChoXuLy', 'DangXuLy') THEN 0 ELSE 1 END,
                     kn.NgayGui DESC, kn.MaDon DESC;";
        var list = new List<DonKhieuNaiRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("lop", (object?)lopPhuTrach ?? DBNull.Value);
        cmd.Parameters.AddWithValue("trangThai", (object?)trangThai ?? DBNull.Value);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(Map(r));
        return list;
    }

    public async Task<DonKhieuNaiRecord?> GetByIdAsync(int maDon, CancellationToken ct = default)
    {
        var sql = BaseSelect + "WHERE kn.MaDon = @id;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", maDon);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<FilePayloadRecord?> GetFileAsync(int maDon, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT MinhChungTenTep, MinhChungDinhDang, MinhChungDuLieu
            FROM DonKhieuNai
            WHERE MaDon = @id AND MinhChungDuLieu IS NOT NULL;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", maDon);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        return new FilePayloadRecord
        {
            TenTep = r.IsDBNull(0) ? "MinhChungBoSung.pdf" : r.GetString(0),
            DinhDang = r.IsDBNull(1) ? "PDF" : r.GetString(1),
            DuLieu = (byte[])r[2]
        };
    }

    public async Task<int> InsertAsync(DonKhieuNaiRecord don, byte[]? fileData, CancellationToken ct = default)
    {
        const string sql = @"
            INSERT INTO DonKhieuNai
                (MaSV, MaPhieu, MaTC, NoiDungKhieuNai, MinhChungBoSung, MinhChungTenTep, MinhChungDinhDang, MinhChungDungLuongKB, MinhChungDuLieu, NgayGui, TrangThai)
            VALUES
                (@maSV, @maPhieu, @maTC, @noiDung, @mcPath, @mcName, @mcExt, @mcSize, @mcData, @ngayGui, @trangThai)
            RETURNING MaDon;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maSV", don.MaSV);
        cmd.Parameters.AddWithValue("maPhieu", don.MaPhieu);
        cmd.Parameters.AddWithValue("maTC", (object?)don.MaTC ?? DBNull.Value);
        cmd.Parameters.AddWithValue("noiDung", don.NoiDungKhieuNai);
        cmd.Parameters.AddWithValue("mcPath", (object?)don.MinhChungBoSung ?? DBNull.Value);
        cmd.Parameters.AddWithValue("mcName", (object?)don.MinhChungTenTep ?? DBNull.Value);
        cmd.Parameters.AddWithValue("mcExt", (object?)don.MinhChungDinhDang ?? DBNull.Value);
        cmd.Parameters.AddWithValue("mcSize", (object?)don.MinhChungDungLuongKB ?? DBNull.Value);
        cmd.Parameters.AddWithValue("mcData", (object?)fileData ?? DBNull.Value);
        cmd.Parameters.AddWithValue("ngayGui", don.NgayGui);
        cmd.Parameters.AddWithValue("trangThai", don.TrangThai);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task UpdateResolutionAsync(int maDon, string maNQL, string trangThai, string ketQuaXuLy, DateTime ngayXuLy, CancellationToken ct = default)
    {
        const string sql = @"
            UPDATE DonKhieuNai
            SET MaNQL = @maNQL, TrangThai = @trangThai, KetQuaXuLy = @ketQua, NgayXuLy = @ngayXuLy
            WHERE MaDon = @maDon;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maDon", maDon);
        cmd.Parameters.AddWithValue("maNQL", maNQL);
        cmd.Parameters.AddWithValue("trangThai", trangThai);
        cmd.Parameters.AddWithValue("ketQua", ketQuaXuLy);
        cmd.Parameters.AddWithValue("ngayXuLy", ngayXuLy);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static DonKhieuNaiRecord Map(NpgsqlDataReader r) => new()
    {
        MaDon = r.GetInt32(0),
        MaSV = r.GetString(1),
        HoTenSV = r.GetString(2),
        Lop = r.GetString(3),
        MaPhieu = r.GetInt32(4),
        MaDot = r.GetString(5),
        TenDot = r.GetString(6),
        MaTC = r.IsDBNull(7) ? null : r.GetString(7),
        MaHienThiTC = r.IsDBNull(8) ? null : r.GetString(8),
        TenTC = r.IsDBNull(9) ? null : r.GetString(9),
        DiemToiDaTC = r.IsDBNull(10) ? null : r.GetDouble(10),
        DiemToiThieuTC = r.IsDBNull(11) ? null : r.GetDouble(11),
        DiemHienTaiTC = r.IsDBNull(12) ? null : r.GetDouble(12),
        TongDiemHienTai = r.GetDouble(13),
        MaNQL = r.IsDBNull(14) ? null : r.GetString(14),
        TenNQL = r.IsDBNull(15) ? null : r.GetString(15),
        VaiTroNQL = r.IsDBNull(16) ? null : r.GetString(16),
        NoiDungKhieuNai = r.GetString(17),
        MinhChungBoSung = r.IsDBNull(18) ? null : r.GetString(18),
        MinhChungTenTep = r.IsDBNull(19) ? null : r.GetString(19),
        MinhChungDinhDang = r.IsDBNull(20) ? null : r.GetString(20),
        MinhChungDungLuongKB = r.IsDBNull(21) ? null : r.GetInt32(21),
        CoDuLieuMinhChung = r.GetBoolean(22),
        NgayGui = r.GetDateTime(23),
        TrangThai = r.GetString(24),
        KetQuaXuLy = r.IsDBNull(25) ? null : r.GetString(25),
        NgayXuLy = r.IsDBNull(26) ? null : r.GetDateTime(26)
    };
}
