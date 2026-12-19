using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Records;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.BUS.Services;

/// <summary>
/// Quản lý điểm chi tiết từng tiêu chí theo RBTV4.
/// </summary>
public sealed class ChiTietPhieuDanhGiaBUS
{
    private readonly IChiTietPhieuDanhGiaDB _chiTietDB;
    private readonly ITieuChiDB _tieuChiDB;

    public ChiTietPhieuDanhGiaBUS(IChiTietPhieuDanhGiaDB chiTietDB, ITieuChiDB tieuChiDB)
    {
        _chiTietDB = chiTietDB;
        _tieuChiDB = tieuChiDB;
    }

    public async Task<List<ChiTietPhieuDanhGia>> LayTheoPhieuAsync(int maPhieu, CancellationToken ct = default)
    {
        var list = await _chiTietDB.GetByPhieuAsync(maPhieu, ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }

    public async Task<double> ChuanHoaVaValidateDiemAsync(string maTC, double diem, CancellationToken ct = default)
    {
        var tc = await _tieuChiDB.GetByMaTCAsync(maTC, ct)
            ?? throw new BusinessException($"Không tìm thấy tiêu chí {maTC}.", 404);
        return ScoringEngine.ClampCriterionScore(diem, tc.DiemToiThieu, tc.DiemToiDa);
    }
}
