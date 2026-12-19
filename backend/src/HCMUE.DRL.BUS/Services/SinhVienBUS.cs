using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.BUS.Services;

public sealed class SinhVienBUS
{
    private readonly ISinhVienDB _sinhVienDB;

    public SinhVienBUS(ISinhVienDB sinhVienDB) => _sinhVienDB = sinhVienDB;

    public async Task<SinhVien> LayThongTinAsync(string maSV, CancellationToken ct = default)
    {
        var sv = await _sinhVienDB.GetByMaSVAsync(maSV, ct)
            ?? throw new BusinessException($"Không tìm thấy sinh viên {maSV}.", 404);
        return ModelMapper.ToModel(sv);
    }

    public async Task<List<SinhVien>> LayDanhSachTheoLopAsync(string lop, CancellationToken ct = default)
    {
        var list = await _sinhVienDB.GetByLopAsync(lop, ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }

    public async Task<List<SinhVien>> LayTatCaAsync(CancellationToken ct = default)
    {
        var list = await _sinhVienDB.GetAllAsync(ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }
}
