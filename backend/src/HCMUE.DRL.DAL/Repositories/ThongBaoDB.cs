using HCMUE.DRL.DAL.Database;
using HCMUE.DRL.DAL.Records;
using Npgsql;

namespace HCMUE.DRL.DAL.Repositories;

public sealed class ThongBaoDB : IThongBaoDB
{
    private readonly DbConnectionFactory _factory;

    public ThongBaoDB(DbConnectionFactory factory) => _factory = factory;

    public async Task<List<ThongBaoRecord>> GetBySinhVienAsync(string maSV, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT tb.MaTB, tb.MaSV, tb.MaDot, tb.MaNQL, nql.HoTen,
                   tb.TieuDe, tb.NoiDung, tb.NgayTao, tb.DaDoc
            FROM ThongBao tb
            LEFT JOIN NguoiQuanLy nql ON nql.MaNQL = tb.MaNQL
            WHERE tb.MaSV = @maSV
            ORDER BY tb.NgayTao DESC, tb.MaTB DESC;";
        var list = new List<ThongBaoRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maSV", maSV);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new ThongBaoRecord
            {
                MaTB = r.GetInt32(0),
                MaSV = r.GetString(1),
                MaDot = r.IsDBNull(2) ? null : r.GetString(2),
                MaNQL = r.IsDBNull(3) ? null : r.GetString(3),
                TenNguoiGui = r.IsDBNull(4) ? null : r.GetString(4),
                TieuDe = r.GetString(5),
                NoiDung = r.GetString(6),
                NgayTao = r.GetDateTime(7),
                DaDoc = r.GetBoolean(8)
            });
        }
        return list;
    }

    public async Task InsertAsync(ThongBaoRecord tb, CancellationToken ct = default)
    {
        const string sql = @"
            INSERT INTO ThongBao (MaSV, MaDot, MaNQL, TieuDe, NoiDung, NgayTao, DaDoc)
            VALUES (@maSV, @maDot, @maNQL, @tieuDe, @noiDung, @ngayTao, FALSE);";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maSV", tb.MaSV);
        cmd.Parameters.AddWithValue("maDot", (object?)tb.MaDot ?? DBNull.Value);
        cmd.Parameters.AddWithValue("maNQL", (object?)tb.MaNQL ?? DBNull.Value);
        cmd.Parameters.AddWithValue("tieuDe", tb.TieuDe);
        cmd.Parameters.AddWithValue("noiDung", tb.NoiDung);
        cmd.Parameters.AddWithValue("ngayTao", tb.NgayTao);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task MarkReadAsync(int maTB, string maSV, CancellationToken ct = default)
    {
        const string sql = "UPDATE ThongBao SET DaDoc = TRUE WHERE MaTB = @id AND MaSV = @maSV;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", maTB);
        cmd.Parameters.AddWithValue("maSV", maSV);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task MarkAllReadAsync(string maSV, CancellationToken ct = default)
    {
        const string sql = "UPDATE ThongBao SET DaDoc = TRUE WHERE MaSV = @maSV AND DaDoc = FALSE;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maSV", maSV);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
