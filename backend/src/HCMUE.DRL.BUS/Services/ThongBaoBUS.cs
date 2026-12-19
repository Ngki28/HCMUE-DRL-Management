using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Records;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.BUS.Services;

public sealed class ThongBaoBUS
{
    private readonly IThongBaoDB _thongBaoDB;

    public ThongBaoBUS(IThongBaoDB thongBaoDB) => _thongBaoDB = thongBaoDB;

    public async Task<List<ThongBaoItem>> LayCuaSinhVienAsync(string maSV, CancellationToken ct = default)
    {
        var list = await _thongBaoDB.GetBySinhVienAsync(maSV, ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }

    public Task GuiThongBaoAsync(string maSV, string? maDot, string? maNQL, string tieuDe, string noiDung, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(tieuDe) || string.IsNullOrWhiteSpace(noiDung))
            throw new BusinessException("Tiêu đề và nội dung thông báo không được để trống.");
        return _thongBaoDB.InsertAsync(new ThongBaoRecord
        {
            MaSV = maSV,
            MaDot = maDot,
            MaNQL = maNQL,
            TieuDe = tieuDe.Trim(),
            NoiDung = noiDung.Trim(),
            NgayTao = DateTime.Now
        }, ct);
    }

    public Task DanhDauDaDocAsync(int maTB, string maSV, CancellationToken ct = default) =>
        _thongBaoDB.MarkReadAsync(maTB, maSV, ct);

    public Task DanhDauTatCaDaDocAsync(string maSV, CancellationToken ct = default) =>
        _thongBaoDB.MarkAllReadAsync(maSV, ct);
}
