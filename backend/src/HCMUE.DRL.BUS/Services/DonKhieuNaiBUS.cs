using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Records;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.BUS.Services;

/// <summary>
/// UC 2.9 & UC 2.12 - Quản lý đơn khiếu nại / phúc khảo điểm (RBTV9).
/// Hỗ trợ cả CoVanHocTap (đúng lớp phụ trách) và ChuyenVienCTHSSV xử lý đơn.
/// </summary>
public sealed class DonKhieuNaiBUS
{
    private readonly IDonKhieuNaiDB _donDB;
    private readonly IPhieuDanhGiaDB _phieuDB;
    private readonly IChiTietPhieuDanhGiaDB _chiTietDB;
    private readonly ITieuChiDB _tieuChiDB;
    private readonly IDotDanhGiaDB _dotDB;
    private readonly ILichSuDuyetPhieuDB _lichSuDB;

    public DonKhieuNaiBUS(
        IDonKhieuNaiDB donDB,
        IPhieuDanhGiaDB phieuDB,
        IChiTietPhieuDanhGiaDB chiTietDB,
        ITieuChiDB tieuChiDB,
        IDotDanhGiaDB dotDB,
        ILichSuDuyetPhieuDB lichSuDB)
    {
        _donDB = donDB;
        _phieuDB = phieuDB;
        _chiTietDB = chiTietDB;
        _tieuChiDB = tieuChiDB;
        _dotDB = dotDB;
        _lichSuDB = lichSuDB;
    }

    public async Task<List<DonKhieuNai>> LayDonCuaSinhVienAsync(string maSV, CancellationToken ct = default)
    {
        var list = await _donDB.GetBySinhVienAsync(maSV, ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }

    public async Task<List<DonKhieuNai>> LayDanhSachChoQuanLyAsync(AuthUserInfo manager, string? trangThai = null, CancellationToken ct = default)
    {
        if (manager.VaiTro is not ("CoVanHocTap" or "ChuyenVienCTHSSV"))
            throw new BusinessException("Chỉ Cố vấn học tập hoặc Chuyên viên Phòng CTHSSV mới có quyền xử lý phúc khảo (RBTV9).", 403);

        var lopFilter = manager.VaiTro == "CoVanHocTap" ? manager.LopPhuTrach : null;
        var statusFilter = string.IsNullOrWhiteSpace(trangThai) || trangThai == "ALL" ? null : trangThai.Trim();
        var list = await _donDB.GetForManagerAsync(lopFilter, statusFilter, ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }

    public async Task<DonKhieuNai> TaoDonKhieuNaiAsync(
        string maSV,
        int maPhieu,
        string? maTC,
        string noiDungKhieuNai,
        string? fileName,
        byte[]? fileData,
        DateTime? nowOverride = null,
        CancellationToken ct = default)
    {
        var now = nowOverride ?? DateTime.Now;
        var phieu = await _phieuDB.GetByIdAsync(maPhieu, ct)
            ?? throw new BusinessException($"Không tìm thấy phiếu đánh giá #{maPhieu}.", 404);

        // RBTV9: Chỉ được khiếu nại phiếu của chính mình
        if (!string.Equals(phieu.MaSV, maSV, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Bạn chỉ được gửi khiếu nại cho phiếu đánh giá của chính mình (RBTV9).", 403);

        if (string.IsNullOrWhiteSpace(noiDungKhieuNai))
            throw new BusinessException("Nội dung giải trình khiếu nại không được để trống (RBTV9).");

        // RBTV9: Kết quả đã công bố hoặc đợt đang phúc khảo
        var dot = await _dotDB.GetByMaDotAsync(phieu.MaDot, ct)
            ?? throw new BusinessException("Không tìm thấy đợt đánh giá của phiếu.", 404);

        if (phieu.TrangThai != "TruongDaDuyet" && dot.TrangThai != "DangPhucKhao")
            throw new BusinessException("Chỉ được gửi khiếu nại khi kết quả điểm rèn luyện đã công bố (RBTV9).");

        // RBTV9: Còn trong hạn phúc khảo
        if (now > dot.HanKhieuNai)
            throw new BusinessException($"Đã hết hạn tiếp nhận đơn khiếu nại cho đợt {dot.MaDot} (Hạn: {dot.HanKhieuNai:dd/MM/yyyy} - RBTV9).");

        string? mcPath = null, mcName = null, mcExt = null;
        int? mcSize = null;
        if (fileData is { Length: > 0 } && !string.IsNullOrWhiteSpace(fileName))
        {
            var (ext, sizeKB) = FileValidator.ValidateEvidenceOrSupplement(fileName, fileData);
            mcName = FileValidator.SanitizeFileName(fileName);
            mcExt = ext;
            mcSize = sizeKB;
            mcPath = $"db://khieunai/{maPhieu}/{mcName}";
        }

        var id = await _donDB.InsertAsync(new DonKhieuNaiRecord
        {
            MaSV = maSV,
            MaPhieu = maPhieu,
            MaTC = string.IsNullOrWhiteSpace(maTC) ? null : maTC.Trim(),
            NoiDungKhieuNai = noiDungKhieuNai.Trim(),
            MinhChungBoSung = mcPath,
            MinhChungTenTep = mcName,
            MinhChungDinhDang = mcExt,
            MinhChungDungLuongKB = mcSize,
            NgayGui = now,
            TrangThai = "ChoXuLy"
        }, fileData, ct);

        var created = await _donDB.GetByIdAsync(id, ct);
        return ModelMapper.ToModel(created!);
    }

    public async Task<DonKhieuNai> XuLyPhucKhaoAsync(
        AuthUserInfo manager,
        int maDon,
        bool chapNhan,
        string ketQuaXuLy,
        double? diemMoi,
        DateTime? nowOverride = null,
        CancellationToken ct = default)
    {
        var now = nowOverride ?? DateTime.Now;

        // RBTV9: Thẩm quyền xử lý
        if (manager.VaiTro is not ("CoVanHocTap" or "ChuyenVienCTHSSV"))
            throw new BusinessException("Chỉ Cố vấn học tập hoặc Chuyên viên Phòng CTHSSV mới có quyền xử lý đơn phúc khảo (RBTV9).", 403);

        var don = await _donDB.GetByIdAsync(maDon, ct)
            ?? throw new BusinessException($"Không tìm thấy đơn khiếu nại #{maDon}.", 404);

        if (manager.VaiTro == "CoVanHocTap" &&
            !string.Equals(manager.LopPhuTrach, don.Lop, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Cố vấn học tập chỉ được xử lý đơn phúc khảo của sinh viên thuộc lớp mình phụ trách (RBTV6, RBTV9).", 403);

        if (don.TrangThai is "DaGiaiQuyet" or "TuChoi")
            throw new BusinessException($"Đơn khiếu nại #{maDon} đã ở trạng thái '{don.TrangThai}', không thể xử lý lại (RBTV9).", 409);

        if (string.IsNullOrWhiteSpace(ketQuaXuLy))
            throw new BusinessException("Vui lòng nhập đầy đủ nội dung kết quả xử lý đơn phúc khảo (RBTV9).");

        if (diemMoi.HasValue && (double.IsNaN(diemMoi.Value) || double.IsInfinity(diemMoi.Value)))
            throw new BusinessException("Điểm điều chỉnh không hợp lệ.");

        if (now < don.NgayGui)
            throw new BusinessException("Thời điểm xử lý không được trước thời điểm gửi đơn (RBTV9).");

        var newStatus = chapNhan ? "DaGiaiQuyet" : "TuChoi";
        await _donDB.UpdateResolutionAsync(maDon, manager.UserId, newStatus, ketQuaXuLy.Trim(), now, ct);

        // Nếu chấp nhận điều chỉnh điểm tiêu chí
        if (chapNhan && diemMoi.HasValue && !string.IsNullOrWhiteSpace(don.MaTC))
        {
            var phieu = await _phieuDB.GetByIdAsync(don.MaPhieu, ct)!;
            var allCriteria = await _tieuChiDB.GetAllAsync(false, ct);
            var tc = allCriteria.FirstOrDefault(c => string.Equals(c.MaTC, don.MaTC, StringComparison.OrdinalIgnoreCase))
                ?? throw new BusinessException($"Không tìm thấy tiêu chí {don.MaTC}.", 404);

            var clamped = ScoringEngine.ClampCriterionScore(diemMoi.Value, tc.DiemToiThieu, tc.DiemToiDa);
            var oldDetail = await _chiTietDB.GetByPhieuAndTCAsync(don.MaPhieu, don.MaTC, ct);

            await _chiTietDB.UpsertAsync(
                don.MaPhieu, don.MaTC,
                oldDetail?.DiemSVTuCham ?? 0,
                oldDetail?.DiemLopDuyet,
                clamped,
                $"Điều chỉnh sau phúc khảo #{maDon}: {ketQuaXuLy.Trim()}",
                ct);

            var updatedDetails = await _chiTietDB.GetByPhieuAsync(don.MaPhieu, ct);
            var calc = ScoringEngine.TinhDiemTuDong(allCriteria, updatedDetails, ScoringLevel.CapCVHT);
            phieu!.DiemCVHTDuyet = calc.TongDiem;
            phieu.TongDiem = calc.TongDiem;
            phieu.XepLoai = calc.XepLoai;
            if (phieu.TrangThai == "TruongDaDuyet")
                phieu.DiemTruongDuyet = calc.TongDiem;

            await _phieuDB.UpdateScoresAndStatusAsync(phieu, ct);

            var capDuyet = manager.VaiTro == "ChuyenVienCTHSSV" ? "CapTruong" : "CapCVHT";
            await _lichSuDB.InsertAsync(new LichSuDuyetPhieuRecord
            {
                MaPhieu = don.MaPhieu,
                MaNQL = manager.UserId,
                CapDuyet = capDuyet,
                ThoiGianDuyet = now,
                TrangThaiDuyet = "DaDuyet",
                GhiChu = $"Điều chỉnh điểm phúc khảo đơn #{maDon} (mục {tc.MaHienThi} -> {clamped}đ; Tổng: {calc.TongDiem}đ - {calc.XepLoai})."
            }, ct);
        }

        var updated = await _donDB.GetByIdAsync(maDon, ct);
        return ModelMapper.ToModel(updated!);
    }

    public async Task<FileDownloadDto> TaiMinhChungBoSungAsync(AuthUserInfo user, int maDon, CancellationToken ct = default)
    {
        var don = await _donDB.GetByIdAsync(maDon, ct)
            ?? throw new BusinessException($"Không tìm thấy đơn khiếu nại #{maDon}.", 404);

        var allowed = user.VaiTro == "ChuyenVienCTHSSV"
                      || (user.VaiTro == "CoVanHocTap" && string.Equals(user.LopPhuTrach, don.Lop, StringComparison.OrdinalIgnoreCase))
                      || string.Equals(user.MaSV, don.MaSV, StringComparison.OrdinalIgnoreCase);
        if (!allowed)
            throw new BusinessException("Bạn không có quyền xem tệp minh chứng bổ sung này.", 403);

        var file = await _donDB.GetFileAsync(maDon, ct)
            ?? throw new BusinessException("Đơn này chưa có dữ liệu tệp minh chứng bổ sung trong CSDL.", 404);

        return new FileDownloadDto
        {
            FileName = file.TenTep,
            ContentType = FileValidator.GetContentType(file.DinhDang),
            Data = file.DuLieu
        };
    }
}
