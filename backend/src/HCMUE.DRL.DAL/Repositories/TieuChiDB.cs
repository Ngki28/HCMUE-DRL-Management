using HCMUE.DRL.DAL.Database;
using HCMUE.DRL.DAL.Records;
using Npgsql;

namespace HCMUE.DRL.DAL.Repositories;

public sealed class TieuChiDB : ITieuChiDB
{
    private readonly DbConnectionFactory _factory;

    public TieuChiDB(DbConnectionFactory factory) => _factory = factory;

    public async Task<List<TieuChiRecord>> GetAllAsync(bool onlyActive = false, CancellationToken ct = default)
    {
        var sql = @"
            SELECT MaTC, MaTCCha, MaHienThi, TenTC, NoiDung, LoaiTieuChi, DiemToiThieu, DiemToiDa, YeuCauMinhChung, TrangThai
            FROM TieuChi " + (onlyActive ? "WHERE TrangThai = TRUE " : "") + "ORDER BY MaHienThi, MaTC;";
        var list = new List<TieuChiRecord>();
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(Map(r));
        return list;
    }

    public async Task<TieuChiRecord?> GetByMaTCAsync(string maTC, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT MaTC, MaTCCha, MaHienThi, TenTC, NoiDung, LoaiTieuChi, DiemToiThieu, DiemToiDa, YeuCauMinhChung, TrangThai
            FROM TieuChi WHERE MaTC = @maTC;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maTC", maTC);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<bool> IsReferencedAsync(string maTC, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT
                (SELECT COUNT(*) FROM TieuChi WHERE MaTCCha = @maTC) +
                (SELECT COUNT(*) FROM ChiTietPhieuDanhGia WHERE MaTC = @maTC) +
                (SELECT COUNT(*) FROM MinhChungHoatDong WHERE MaTC = @maTC) +
                (SELECT COUNT(*) FROM DonKhieuNai WHERE MaTC = @maTC);";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maTC", maTC);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    public async Task InsertAsync(TieuChiRecord tc, CancellationToken ct = default)
    {
        const string sql = @"
            INSERT INTO TieuChi (MaTC, MaTCCha, MaHienThi, TenTC, NoiDung, LoaiTieuChi, DiemToiThieu, DiemToiDa, YeuCauMinhChung, TrangThai)
            VALUES (@maTC, @maTCCha, @maHienThi, @tenTC, @noiDung, @loai, @min, @max, @yeuCauMC, @trangThai);";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        Bind(cmd, tc);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task UpdateAsync(TieuChiRecord tc, CancellationToken ct = default)
    {
        const string sql = @"
            UPDATE TieuChi
            SET MaTCCha = @maTCCha, MaHienThi = @maHienThi, TenTC = @tenTC, NoiDung = @noiDung,
                LoaiTieuChi = @loai, DiemToiThieu = @min, DiemToiDa = @max,
                YeuCauMinhChung = @yeuCauMC, TrangThai = @trangThai
            WHERE MaTC = @maTC;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        Bind(cmd, tc);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteAsync(string maTC, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM TieuChi WHERE MaTC = @maTC;";
        await using var conn = await _factory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("maTC", maTC);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static void Bind(NpgsqlCommand cmd, TieuChiRecord tc)
    {
        cmd.Parameters.AddWithValue("maTC", tc.MaTC);
        cmd.Parameters.AddWithValue("maTCCha", (object?)tc.MaTCCha ?? DBNull.Value);
        cmd.Parameters.AddWithValue("maHienThi", tc.MaHienThi);
        cmd.Parameters.AddWithValue("tenTC", tc.TenTC);
        cmd.Parameters.AddWithValue("noiDung", (object?)tc.NoiDung ?? DBNull.Value);
        cmd.Parameters.AddWithValue("loai", tc.LoaiTieuChi);
        cmd.Parameters.AddWithValue("min", tc.DiemToiThieu);
        cmd.Parameters.AddWithValue("max", tc.DiemToiDa);
        cmd.Parameters.AddWithValue("yeuCauMC", tc.YeuCauMinhChung);
        cmd.Parameters.AddWithValue("trangThai", tc.TrangThai);
    }

    private static TieuChiRecord Map(NpgsqlDataReader r) => new()
    {
        MaTC = r.GetString(0),
        MaTCCha = r.IsDBNull(1) ? null : r.GetString(1),
        MaHienThi = r.GetString(2),
        TenTC = r.GetString(3),
        NoiDung = r.IsDBNull(4) ? null : r.GetString(4),
        LoaiTieuChi = r.GetString(5),
        DiemToiThieu = r.GetDouble(6),
        DiemToiDa = r.GetDouble(7),
        YeuCauMinhChung = r.GetBoolean(8),
        TrangThai = r.GetBoolean(9)
    };
}
