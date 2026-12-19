using HCMUE.DRL.DAL.Database;
using HCMUE.DRL.DAL.Records;
using Npgsql;

namespace HCMUE.DRL.DAL.Repositories;

public sealed class LichSuDuyetPhieuDB : ILichSuDuyetPhieuDB
{
    private readonly DbConnectionFactory _factory;

    public LichSuDuyetPhieuDB(DbConnectionFactory factory) => _factory = factory;

    public async Task<List<LichSuDuyetPhieuRecord>> GetByPhieuAsync(int maPhieu, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT ls.MaLichSuDuyet, ls.MaPhieu, ls.MaNQL, nql.HoTen,
                   ls.CapDuyet, ls.ThoiGianDuyet, ls.TrangThaiDuyet, ls.GhiChu
            FROM LichSuDuyetPhieu ls
            JOIN NguoiQuanLy nql ON nql.MaNQL = ls.MaNQL
            WHERE ls.MaPhieu = @maPhieu
            ORDER BY ls.ThoiGianDuyet ASC, ls.MaLichSuDuyet ASC;";
        var list = new List<LichSuDuyetPhieuRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maPhieu", maPhieu);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new LichSuDuyetPhieuRecord
            {
                MaLichSuDuyet = r.GetInt32(0),
                MaPhieu = r.GetInt32(1),
                MaNQL = r.GetString(2),
                TenNQL = r.GetString(3),
                CapDuyet = r.GetString(4),
                ThoiGianDuyet = r.GetDateTime(5),
                TrangThaiDuyet = r.GetString(6),
                GhiChu = r.IsDBNull(7) ? null : r.GetString(7)
            });
        }
        return list;
    }

    public async Task InsertAsync(LichSuDuyetPhieuRecord ls, CancellationToken ct = default)
    {
        const string sql = @"
            INSERT INTO LichSuDuyetPhieu (MaPhieu, MaNQL, CapDuyet, ThoiGianDuyet, TrangThaiDuyet, GhiChu)
            VALUES (@maPhieu, @maNQL, @capDuyet, @thoiGian, @trangThai, @ghiChu);";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddInt("maPhieu", ls.MaPhieu);
        cmd.AddVarchar("maNQL", ls.MaNQL);
        cmd.AddVarchar("capDuyet", ls.CapDuyet);
        cmd.AddTimestamp("thoiGian", ls.ThoiGianDuyet);
        cmd.AddVarchar("trangThai", ls.TrangThaiDuyet);
        cmd.AddVarchar("ghiChu", ls.GhiChu);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
