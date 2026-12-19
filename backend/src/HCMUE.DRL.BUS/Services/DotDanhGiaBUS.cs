using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Records;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.BUS.Services;

/// <summary>
/// UC 2.13 - Quản lý đợt đánh giá & kiểm tra RBTV1.
/// </summary>
public sealed class DotDanhGiaBUS
{
    private readonly IDotDanhGiaDB _dotDB;

    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal)
    {
        "ChuaMo", "DangMo", "DangXetDuyet", "DangPhucKhao", "DaKhoaSo"
    };

    public DotDanhGiaBUS(IDotDanhGiaDB dotDB) => _dotDB = dotDB;

    public async Task<List<DotDanhGia>> LayDanhSachDotAsync(CancellationToken ct = default)
    {
        var list = await _dotDB.GetAllAsync(ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }

    public async Task<DotDanhGia> LayChiTietAsync(string maDot, CancellationToken ct = default)
    {
        var d = await _dotDB.GetByMaDotAsync(maDot, ct)
            ?? throw new BusinessException($"Không tìm thấy đợt đánh giá {maDot}.", 404);
        return ModelMapper.ToModel(d);
    }

    public async Task<DotDanhGia> ThemDotAsync(DotDanhGia input, CancellationToken ct = default)
    {
        ValidateRbtv1(input);
        var maDot = input.MaDot.Trim().ToUpperInvariant();
        if (await _dotDB.GetByMaDotAsync(maDot, ct) is not null)
            throw new BusinessException($"Mã đợt đánh giá '{maDot}' đã tồn tại.");
        if (await _dotDB.ExistsHocKyNamHocAsync(input.HocKy, input.NamHoc.Trim(), null, ct))
            throw new BusinessException($"Đã tồn tại đợt đánh giá cho Học kỳ {input.HocKy} năm học {input.NamHoc} (RBTV1).");

        var rec = new DotDanhGiaRecord
        {
            MaDot = maDot,
            TenDot = input.TenDot.Trim(),
            HocKy = input.HocKy,
            NamHoc = input.NamHoc.Trim(),
            NgayBatDau = input.NgayBatDau,
            NgayKetThuc = input.NgayKetThuc,
            HanKhieuNai = input.HanKhieuNai,
            TrangThai = string.IsNullOrWhiteSpace(input.TrangThai) ? "ChuaMo" : input.TrangThai
        };
        await _dotDB.InsertAsync(rec, ct);
        return ModelMapper.ToModel(rec);
    }

    public async Task<DotDanhGia> CapNhatDotAsync(string maDot, DotDanhGia input, CancellationToken ct = default)
    {
        var existing = await _dotDB.GetByMaDotAsync(maDot, ct)
            ?? throw new BusinessException($"Không tìm thấy đợt đánh giá {maDot}.", 404);

        input.MaDot = maDot;
        ValidateRbtv1(input);
        if (await _dotDB.ExistsHocKyNamHocAsync(input.HocKy, input.NamHoc.Trim(), maDot, ct))
            throw new BusinessException($"Đã tồn tại đợt đánh giá khác cho Học kỳ {input.HocKy} năm học {input.NamHoc} (RBTV1).");

        existing.TenDot = input.TenDot.Trim();
        existing.HocKy = input.HocKy;
        existing.NamHoc = input.NamHoc.Trim();
        existing.NgayBatDau = input.NgayBatDau;
        existing.NgayKetThuc = input.NgayKetThuc;
        existing.HanKhieuNai = input.HanKhieuNai;
        existing.TrangThai = input.TrangThai;

        await _dotDB.UpdateAsync(existing, ct);
        return ModelMapper.ToModel(existing);
    }

    public async Task<DotDanhGia> MoDotAsync(string maDot, CancellationToken ct = default)
    {
        var existing = await _dotDB.GetByMaDotAsync(maDot, ct)
            ?? throw new BusinessException($"Không tìm thấy đợt đánh giá {maDot}.", 404);
        await _dotDB.UpdateTrangThaiAsync(maDot, "DangMo", ct);
        existing.TrangThai = "DangMo";
        return ModelMapper.ToModel(existing);
    }

    public async Task<DotDanhGia> KhoaDotAsync(string maDot, CancellationToken ct = default)
    {
        var existing = await _dotDB.GetByMaDotAsync(maDot, ct)
            ?? throw new BusinessException($"Không tìm thấy đợt đánh giá {maDot}.", 404);
        await _dotDB.UpdateTrangThaiAsync(maDot, "DaKhoaSo", ct);
        existing.TrangThai = "DaKhoaSo";
        return ModelMapper.ToModel(existing);
    }

    public async Task XoaDotAsync(string maDot, CancellationToken ct = default)
    {
        var existing = await _dotDB.GetByMaDotAsync(maDot, ct)
            ?? throw new BusinessException($"Không tìm thấy đợt đánh giá {maDot}.", 404);
        var count = await _dotDB.CountPhieuInDotAsync(maDot, ct);
        if (count > 0)
            throw new BusinessException($"Không thể xóa đợt {existing.MaDot} vì đã phát sinh {count} phiếu đánh giá. Vui lòng dùng chức năng Khóa sổ đợt.", 409);
        await _dotDB.DeleteAsync(maDot, ct);
    }

    public static void ValidateRbtv1(DotDanhGia input)
    {
        if (string.IsNullOrWhiteSpace(input.MaDot))
            throw new BusinessException("Mã đợt đánh giá không được để trống.");
        if (string.IsNullOrWhiteSpace(input.TenDot))
            throw new BusinessException("Tên đợt đánh giá không được để trống.");
        if (input.HocKy is < 1 or > 3)
            throw new BusinessException("Học kỳ phải thuộc {1, 2, 3} (RBTV1).");
        if (string.IsNullOrWhiteSpace(input.NamHoc))
            throw new BusinessException("Năm học không được để trống.");
        if (!(input.NgayBatDau < input.NgayKetThuc && input.NgayKetThuc < input.HanKhieuNai))
            throw new BusinessException("Mốc thời gian không hợp lệ: bắt buộc Ngày bắt đầu < Ngày kết thúc < Hạn khiếu nại (RBTV1).");
        if (!ValidStatuses.Contains(input.TrangThai))
            throw new BusinessException($"Trạng thái đợt '{input.TrangThai}' không hợp lệ.");
    }
}
