using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Records;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.BUS.Services;

/// <summary>
/// UC 2.7, UC 2.8, UC 2.10 - Quản lý minh chứng hoạt động (RBTV7, RBTV8).
/// </summary>
public sealed class MinhChungHoatDongBUS
{
    private readonly IMinhChungHoatDongDB _mcDB;
    private readonly IPhieuDanhGiaDB _phieuDB;
    private readonly IDotDanhGiaDB _dotDB;
    private readonly ITieuChiDB _tieuChiDB;
    private readonly PhieuDanhGiaBUS _phieuBUS;

    private static readonly HashSet<string> ValidReviewStatuses = new(StringComparer.Ordinal)
    {
        "ChoKiemTra", "HopLe", "KhongHopLe"
    };

    public MinhChungHoatDongBUS(
        IMinhChungHoatDongDB mcDB,
        IPhieuDanhGiaDB phieuDB,
        IDotDanhGiaDB dotDB,
        ITieuChiDB tieuChiDB,
        PhieuDanhGiaBUS phieuBUS)
    {
        _mcDB = mcDB;
        _phieuDB = phieuDB;
        _dotDB = dotDB;
        _tieuChiDB = tieuChiDB;
        _phieuBUS = phieuBUS;
    }

    public async Task<List<MinhChungHoatDong>> LayDanhSachAsync(AuthUserInfo user, int maPhieu, string? maTC = null, CancellationToken ct = default)
    {
        var phieu = await _phieuDB.GetByIdAsync(maPhieu, ct)
            ?? throw new BusinessException($"Không tìm thấy phiếu đánh giá #{maPhieu}.", 404);
        EnsureCanViewSheetFile(user, phieu);

        var list = await _mcDB.GetByPhieuAsync(maPhieu, string.IsNullOrWhiteSpace(maTC) ? null : maTC.Trim(), ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }

    public async Task<List<MinhChungHoatDong>> LayDanhSachAsync(int maPhieu, string? maTC = null, CancellationToken ct = default)
    {
        var list = await _mcDB.GetByPhieuAsync(maPhieu, string.IsNullOrWhiteSpace(maTC) ? null : maTC.Trim(), ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }

    public async Task<MinhChungHoatDong> ThemMinhChungAsync(
        string maSV,
        int maPhieu,
        string maTC,
        string? moTaHoatDong,
        string fileName,
        byte[] fileData,
        DateTime? nowOverride = null,
        CancellationToken ct = default)
    {
        var now = nowOverride ?? DateTime.Now;
        var phieu = await _phieuDB.GetByIdAsync(maPhieu, ct)
            ?? throw new BusinessException($"Không tìm thấy phiếu đánh giá #{maPhieu}.", 404);
        if (!string.Equals(phieu.MaSV, maSV, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Bạn không có quyền tải minh chứng lên phiếu của sinh viên khác.", 403);

        var dot = await _dotDB.GetByMaDotAsync(phieu.MaDot, ct)!;
        var (canEdit, reason) = PhieuDanhGiaBUS.EvaluateSvEditPermission(dot!.TrangThai, dot.NgayBatDau, dot.NgayKetThuc, phieu.TrangThai, now);
        if (!canEdit)
            throw new BusinessException(reason!, 403);

        var tc = await _tieuChiDB.GetByMaTCAsync(maTC, ct)
            ?? throw new BusinessException($"Không tìm thấy tiêu chí {maTC}.", 404);
        if (tc.MaTCCha is null)
            throw new BusinessException("Vui lòng chọn tiêu chí con cụ thể để đính kèm minh chứng.");

        var (ext, sizeKB) = FileValidator.ValidateEvidenceOrSupplement(fileName, fileData);
        var cleanName = FileValidator.SanitizeFileName(fileName);
        var rec = new MinhChungHoatDongRecord
        {
            MaPhieu = maPhieu,
            MaTC = maTC,
            MoTaHoatDong = string.IsNullOrWhiteSpace(moTaHoatDong) ? null : moTaHoatDong.Trim(),
            TenTep = cleanName,
            DuongDan = $"db://minhchung/{maPhieu}/{cleanName}",
            DinhDang = ext,
            DungLuongKB = sizeKB,
            NgayTaiLen = now,
            TrangThaiKiemTra = "ChoKiemTra"
        };
        var id = await _mcDB.InsertAsync(rec, fileData, ct);

        // UC 2.8: Tự động gọi lại tính điểm tự động
        await _phieuBUS.TaiLaiTinhDiemTuDongAsync(maPhieu, ct);

        var created = await _mcDB.GetByIdAsync(id, ct);
        return ModelMapper.ToModel(created!);
    }

    public async Task<MinhChungHoatDong> ThayTheMinhChungAsync(
        string maSV,
        int maMC,
        string? moTaHoatDong,
        string fileName,
        byte[] fileData,
        DateTime? nowOverride = null,
        CancellationToken ct = default)
    {
        var now = nowOverride ?? DateTime.Now;
        var mc = await _mcDB.GetByIdAsync(maMC, ct)
            ?? throw new BusinessException($"Không tìm thấy minh chứng #{maMC}.", 404);
        var phieu = await _phieuDB.GetByIdAsync(mc.MaPhieu, ct)
            ?? throw new BusinessException($"Không tìm thấy phiếu đánh giá #{mc.MaPhieu}.", 404);

        if (!string.Equals(phieu.MaSV, maSV, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Bạn không có quyền thay thế minh chứng của sinh viên khác.", 403);

        var dot = await _dotDB.GetByMaDotAsync(phieu.MaDot, ct)!;
        var (canEdit, reason) = PhieuDanhGiaBUS.EvaluateSvEditPermission(dot!.TrangThai, dot.NgayBatDau, dot.NgayKetThuc, phieu.TrangThai, now);
        if (!canEdit)
            throw new BusinessException(reason!, 403);

        var (ext, sizeKB) = FileValidator.ValidateEvidenceOrSupplement(fileName, fileData);
        var cleanName = FileValidator.SanitizeFileName(fileName);
        var duongDan = $"db://minhchung/{phieu.MaPhieu}/{cleanName}";
        await _mcDB.ReplaceFileAsync(maMC, cleanName, duongDan, ext, sizeKB, fileData,
            string.IsNullOrWhiteSpace(moTaHoatDong) ? null : moTaHoatDong.Trim(), ct);

        // UC 2.7: Tự động gọi lại tính điểm tự động
        await _phieuBUS.TaiLaiTinhDiemTuDongAsync(phieu.MaPhieu, ct);

        var updated = await _mcDB.GetByIdAsync(maMC, ct);
        return ModelMapper.ToModel(updated!);
    }

    public async Task XoaMinhChungAsync(string maSV, int maMC, DateTime? nowOverride = null, CancellationToken ct = default)
    {
        var now = nowOverride ?? DateTime.Now;
        var mc = await _mcDB.GetByIdAsync(maMC, ct)
            ?? throw new BusinessException($"Không tìm thấy minh chứng #{maMC}.", 404);
        var phieu = await _phieuDB.GetByIdAsync(mc.MaPhieu, ct)
            ?? throw new BusinessException($"Không tìm thấy phiếu đánh giá #{mc.MaPhieu}.", 404);

        if (!string.Equals(phieu.MaSV, maSV, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Bạn không có quyền xóa minh chứng của sinh viên khác.", 403);

        var dot = await _dotDB.GetByMaDotAsync(phieu.MaDot, ct)!;
        var (canEdit, reason) = PhieuDanhGiaBUS.EvaluateSvEditPermission(dot!.TrangThai, dot.NgayBatDau, dot.NgayKetThuc, phieu.TrangThai, now);
        if (!canEdit)
            throw new BusinessException(reason!, 403);

        await _mcDB.DeleteAsync(maMC, ct);
        await _phieuBUS.TaiLaiTinhDiemTuDongAsync(phieu.MaPhieu, ct);
    }

    public async Task<MinhChungHoatDong> KiemTraMinhChungAsync(
        string vaiTroNQL,
        string? lopPhuTrach,
        int maMC,
        string trangThaiKiemTra,
        string? ghiChuKiemTra,
        CancellationToken ct = default)
    {
        if (!ValidReviewStatuses.Contains(trangThaiKiemTra))
            throw new BusinessException("Trạng thái kiểm tra minh chứng không hợp lệ.");

        var mc = await _mcDB.GetByIdAsync(maMC, ct)
            ?? throw new BusinessException($"Không tìm thấy minh chứng #{maMC}.", 404);
        var phieu = await _phieuDB.GetByIdAsync(mc.MaPhieu, ct)
            ?? throw new BusinessException($"Không tìm thấy phiếu #{mc.MaPhieu}.", 404);

        if (vaiTroNQL is "CanSuLop" or "CoVanHocTap")
        {
            if (!string.Equals(lopPhuTrach, phieu.Lop, StringComparison.OrdinalIgnoreCase))
                throw new BusinessException("Bạn chỉ được rà soát minh chứng của sinh viên thuộc lớp mình phụ trách (RBTV6).", 403);
        }
        else if (vaiTroNQL != "ChuyenVienCTHSSV")
        {
            throw new BusinessException("Bạn không có quyền rà soát minh chứng.", 403);
        }

        if (vaiTroNQL == "CanSuLop" && phieu.TrangThai is "CVHTDaDuyet" or "TruongDaDuyet")
            throw new BusinessException("Phiếu đã được CVHT hoặc cấp Trường duyệt, Ban cán sự lớp không thể thay đổi trạng thái minh chứng (RBTV7).", 403);
        if (vaiTroNQL == "CoVanHocTap" && phieu.TrangThai == "TruongDaDuyet")
            throw new BusinessException("Phiếu đã được cấp Trường phê duyệt, không thể thay đổi trạng thái minh chứng trực tiếp (RBTV7).", 403);

        await _mcDB.UpdateReviewAsync(maMC, trangThaiKiemTra, ghiChuKiemTra?.Trim(), ct);
        var updated = await _mcDB.GetByIdAsync(maMC, ct);
        return ModelMapper.ToModel(updated!);
    }

    public async Task<FileDownloadDto> TaiTepMinhChungAsync(AuthUserInfo user, int maMC, CancellationToken ct = default)
    {
        var mc = await _mcDB.GetByIdAsync(maMC, ct)
            ?? throw new BusinessException($"Không tìm thấy minh chứng #{maMC}.", 404);
        var phieu = await _phieuDB.GetByIdAsync(mc.MaPhieu, ct)
            ?? throw new BusinessException($"Không tìm thấy phiếu #{mc.MaPhieu}.", 404);

        EnsureCanViewSheetFile(user, phieu);

        var file = await _mcDB.GetFileAsync(maMC, ct)
            ?? throw new BusinessException("Tệp minh chứng này chưa có dữ liệu nhị phân lưu trong CSDL.", 404);
        return new FileDownloadDto
        {
            FileName = file.TenTep,
            ContentType = FileValidator.GetContentType(file.DinhDang),
            Data = file.DuLieu
        };
    }

    private static void EnsureCanViewSheetFile(AuthUserInfo user, PhieuDanhGiaRecord phieu)
    {
        if (user.VaiTro == "ChuyenVienCTHSSV") return;
        if (user.VaiTro == "SinhVien" && string.Equals(user.MaSV, phieu.MaSV, StringComparison.OrdinalIgnoreCase)) return;
        if (user.VaiTro is "CanSuLop" or "CoVanHocTap")
        {
            if (string.Equals(user.LopPhuTrach, phieu.Lop, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(user.MaSV, phieu.MaSV, StringComparison.OrdinalIgnoreCase))
                return;
        }
        throw new BusinessException("Bạn không có quyền xem tệp của phiếu đánh giá này.", 403);
    }
}
