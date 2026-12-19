using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Records;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.BUS.Services;

public sealed class LichSuDuyetPhieuBUS
{
    private readonly ILichSuDuyetPhieuDB _lichSuDB;

    public LichSuDuyetPhieuBUS(ILichSuDuyetPhieuDB lichSuDB) => _lichSuDB = lichSuDB;

    public async Task<List<LichSuDuyetPhieu>> LayLichSuTheoPhieuAsync(int maPhieu, CancellationToken ct = default)
    {
        var list = await _lichSuDB.GetByPhieuAsync(maPhieu, ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }

    public Task GhiNhanLuotDuyetAsync(int maPhieu, string maNQL, string capDuyet, string trangThaiDuyet, string? ghiChu, CancellationToken ct = default)
    {
        return _lichSuDB.InsertAsync(new LichSuDuyetPhieuRecord
        {
            MaPhieu = maPhieu,
            MaNQL = maNQL,
            CapDuyet = capDuyet,
            ThoiGianDuyet = DateTime.Now,
            TrangThaiDuyet = trangThaiDuyet,
            GhiChu = ghiChu?.Trim()
        }, ct);
    }
}
