using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Records;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.BUS.Services;

/// <summary>
/// Quản lý Phiếu đánh giá rèn luyện - thực thi RBTV2, RBTV4, RBTV5, RBTV6, RBTV7, RBTV8 & UC 2.6, 2.11, 2.15, 2.17.
/// </summary>
public sealed class PhieuDanhGiaBUS
{
    private readonly IPhieuDanhGiaDB _phieuDB;
    private readonly IChiTietPhieuDanhGiaDB _chiTietDB;
    private readonly ITieuChiDB _tieuChiDB;
    private readonly IDotDanhGiaDB _dotDB;
    private readonly IMinhChungHoatDongDB _minhChungDB;
    private readonly ILichSuDuyetPhieuDB _lichSuDB;
    private readonly ISinhVienDB _sinhVienDB;

    private static readonly HashSet<string> SvEditableStatuses = new(StringComparer.Ordinal)
    {
        "Nhap", "DaNop", "YeuCauChinhSua"
    };

    public PhieuDanhGiaBUS(
        IPhieuDanhGiaDB phieuDB,
        IChiTietPhieuDanhGiaDB chiTietDB,
        ITieuChiDB tieuChiDB,
        IDotDanhGiaDB dotDB,
        IMinhChungHoatDongDB minhChungDB,
        ILichSuDuyetPhieuDB lichSuDB,
        ISinhVienDB sinhVienDB)
    {
        _phieuDB = phieuDB;
        _chiTietDB = chiTietDB;
        _tieuChiDB = tieuChiDB;
        _dotDB = dotDB;
        _minhChungDB = minhChungDB;
        _lichSuDB = lichSuDB;
        _sinhVienDB = sinhVienDB;
    }

    public static (bool CanEdit, string? Reason) EvaluateSvEditPermission(string dotStatus, DateTime ngayBatDau, DateTime ngayKetThuc, string phieuStatus, DateTime now)
    {
        if (!string.Equals(dotStatus, "DangMo", StringComparison.Ordinal))
            return (false, $"Đợt đánh giá hiện ở trạng thái '{dotStatus}', không còn mở chỉnh sửa (RBTV7).");
        if (now < ngayBatDau)
            return (false, $"Đợt đánh giá chưa tới thời gian mở nộp ({ngayBatDau:dd/MM/yyyy}) (RBTV7).");
        if (now > ngayKetThuc)
            return (false, $"Đã quá hạn nộp phiếu tự đánh giá ({ngayKetThuc:dd/MM/yyyy}) (RBTV7).");
        if (!SvEditableStatuses.Contains(phieuStatus))
            return (false, $"Phiếu đã ở trạng thái '{phieuStatus}' nên đã khóa chỉnh sửa trực tiếp (RBTV7).");
        return (true, null);
    }

    public async Task<PhieuDanhGia> LayHoacKhoiTaoPhieuSVAsync(string maSV, string maDot, DateTime? nowOverride = null, CancellationToken ct = default)
    {
        var now = nowOverride ?? DateTime.Now;
        var dot = await _dotDB.GetByMaDotAsync(maDot, ct)
            ?? throw new BusinessException($"Không tìm thấy đợt đánh giá {maDot}.", 404);
        var sv = await _sinhVienDB.GetByMaSVAsync(maSV, ct)
            ?? throw new BusinessException($"Không tìm thấy sinh viên {maSV}.", 404);

        var phieuRec = await _phieuDB.GetBySinhVienAndDotAsync(maSV, maDot, ct);
        if (phieuRec is null)
        {
            // RBTV2: Tạo duy nhất 1 phiếu cho (MaSV, MaDot)
            var newId = await _phieuDB.InsertAsync(new PhieuDanhGiaRecord
            {
                MaSV = maSV,
                MaDot = maDot,
                DiemSVTuCham = 0,
                TongDiem = 0,
                XepLoai = "Kém",
                TrangThai = "Nhap"
            }, ct);

            var activeLeaves = (await _tieuChiDB.GetAllAsync(true, ct))
                .Where(c => c.MaTCCha is not null).ToList();
            foreach (var tc in activeLeaves)
            {
                await _chiTietDB.UpsertAsync(newId, tc.MaTC, 0, null, null, null, ct);
            }

            phieuRec = await _phieuDB.GetByIdAsync(newId, ct)
                ?? throw new BusinessException("Không thể khởi tạo phiếu đánh giá mới.", 500);
        }

        // Ensure any newly added active sub-criteria appear in details
        await EnsureAllActiveCriteriaExistAsync(phieuRec.MaPhieu, ct);
        return await BuildFullModelAsync(phieuRec, now, ct);
    }

    public async Task<PhieuDanhGia> LayChiTietPhieuAsync(int maPhieu, DateTime? nowOverride = null, CancellationToken ct = default)
    {
        var rec = await _phieuDB.GetByIdAsync(maPhieu, ct)
            ?? throw new BusinessException($"Không tìm thấy phiếu đánh giá #{maPhieu}.", 404);
        await EnsureAllActiveCriteriaExistAsync(rec.MaPhieu, ct);
        return await BuildFullModelAsync(rec, nowOverride ?? DateTime.Now, ct);
    }

    public async Task<List<PhieuDanhGia>> LayLichSuPhieuSVAsync(string maSV, CancellationToken ct = default)
    {
        var list = await _phieuDB.GetBySinhVienAsync(maSV, ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }

    public async Task<PhieuDanhGia> LuuTuDanhGiaSVAsync(
        string maSV,
        string maDot,
        List<ScoreItemInput> items,
        bool submit,
        DateTime? nowOverride = null,
        CancellationToken ct = default)
    {
        var now = nowOverride ?? DateTime.Now;
        var phieuModel = await LayHoacKhoiTaoPhieuSVAsync(maSV, maDot, now, ct);
        var phieuRec = await _phieuDB.GetByIdAsync(phieuModel.MaPhieu, ct)!;
        var dot = await _dotDB.GetByMaDotAsync(maDot, ct)!;

        // RBTV7: Kiểm tra hạn nộp và trạng thái phiếu
        var (canEdit, reason) = EvaluateSvEditPermission(dot!.TrangThai, dot.NgayBatDau, dot.NgayKetThuc, phieuRec!.TrangThai, now);
        if (!canEdit)
            throw new BusinessException(reason!, 403);

        var allCriteria = await _tieuChiDB.GetAllAsync(false, ct);
        var tcMap = allCriteria.ToDictionary(c => c.MaTC, StringComparer.OrdinalIgnoreCase);
        var existingDetails = (await _chiTietDB.GetByPhieuAsync(phieuRec.MaPhieu, ct))
            .ToDictionary(d => d.MaTC, StringComparer.OrdinalIgnoreCase);

        foreach (var item in items)
        {
            if (!tcMap.TryGetValue(item.MaTC, out var tc) || tc.MaTCCha is null)
                continue;

            // RBTV4 & UC 2.6: Tự động khống chế trong [DiemToiThieu, DiemToiDa]
            var clamped = ScoringEngine.ClampCriterionScore(item.Diem, tc.DiemToiThieu, tc.DiemToiDa);
            existingDetails.TryGetValue(item.MaTC, out var old);
            await _chiTietDB.UpsertAsync(
                phieuRec.MaPhieu,
                tc.MaTC,
                clamped,
                old?.DiemLopDuyet,
                old?.DiemCVHTDuyet,
                item.GhiChu?.Trim() ?? old?.GhiChu,
                ct);
        }

        // UC 2.17: Tính điểm tự động
        var updatedDetails = await _chiTietDB.GetByPhieuAsync(phieuRec.MaPhieu, ct);
        var score = ScoringEngine.TinhDiemTuDong(allCriteria, updatedDetails, ScoringLevel.SinhVien);

        phieuRec.DiemSVTuCham = score.TongDiem;
        if (phieuRec.DiemLopDuyet is null && phieuRec.DiemCVHTDuyet is null)
        {
            phieuRec.TongDiem = score.TongDiem;
            phieuRec.XepLoai = score.XepLoai;
        }
        if (submit)
        {
            phieuRec.TrangThai = "DaNop";
            phieuRec.NgayNop = now;
        }

        await _phieuDB.UpdateScoresAndStatusAsync(phieuRec, ct);
        return await BuildFullModelAsync(phieuRec, now, ct);
    }

    public async Task<PhieuDanhGia> TaiLaiTinhDiemTuDongAsync(int maPhieu, CancellationToken ct = default)
    {
        var phieuRec = await _phieuDB.GetByIdAsync(maPhieu, ct)
            ?? throw new BusinessException($"Không tìm thấy phiếu đánh giá #{maPhieu}.", 404);
        var allCriteria = await _tieuChiDB.GetAllAsync(false, ct);
        var details = await _chiTietDB.GetByPhieuAsync(maPhieu, ct);

        var svScore = ScoringEngine.TinhDiemTuDong(allCriteria, details, ScoringLevel.SinhVien);
        phieuRec.DiemSVTuCham = svScore.TongDiem;

        if (phieuRec.DiemLopDuyet is not null)
        {
            var lopScore = ScoringEngine.TinhDiemTuDong(allCriteria, details, ScoringLevel.CapLop);
            phieuRec.DiemLopDuyet = lopScore.TongDiem;
        }
        if (phieuRec.DiemCVHTDuyet is not null)
        {
            var cvhtScore = ScoringEngine.TinhDiemTuDong(allCriteria, details, ScoringLevel.CapCVHT);
            phieuRec.DiemCVHTDuyet = cvhtScore.TongDiem;
        }

        var eff = ScoringEngine.TinhDiemHieuLuc(allCriteria, details, phieuRec.TrangThai);
        phieuRec.TongDiem = eff.TongDiem;
        phieuRec.XepLoai = eff.XepLoai;
        if (phieuRec.TrangThai == "TruongDaDuyet")
            phieuRec.DiemTruongDuyet = eff.TongDiem;

        await _phieuDB.UpdateScoresAndStatusAsync(phieuRec, ct);
        return await BuildFullModelAsync(phieuRec, DateTime.Now, ct);
    }

    public async Task<PhieuDanhGia> CapNhatDiemCapDuyetAsync(
        int maPhieu,
        string vaiTroNQL,
        string? lopPhuTrach,
        List<ScoreItemInput> items,
        CancellationToken ct = default)
    {
        var phieuRec = await _phieuDB.GetByIdAsync(maPhieu, ct)
            ?? throw new BusinessException($"Không tìm thấy phiếu đánh giá #{maPhieu}.", 404);

        if (vaiTroNQL is "CanSuLop" or "CoVanHocTap")
        {
            if (!string.Equals(lopPhuTrach, phieuRec.Lop, StringComparison.OrdinalIgnoreCase))
                throw new BusinessException("Bạn chỉ được chỉnh sửa điểm của sinh viên thuộc đúng lớp mình phụ trách (RBTV6).", 403);
        }
        else if (vaiTroNQL != "ChuyenVienCTHSSV")
        {
            throw new BusinessException("Không có quyền chỉnh sửa điểm cấp duyệt.", 403);
        }

        if (phieuRec.TrangThai == "TruongDaDuyet" && vaiTroNQL != "ChuyenVienCTHSSV")
            throw new BusinessException("Phiếu đã được phê duyệt cấp Trường, không thể chỉnh sửa trực tiếp (RBTV7).", 403);
        if (vaiTroNQL == "CanSuLop" && phieuRec.TrangThai == "CVHTDaDuyet")
            throw new BusinessException("Phiếu đã được CVHT xác nhận duyệt, Ban cán sự lớp không thể chỉnh sửa điểm (RBTV6, RBTV7).", 403);
        if (vaiTroNQL == "CoVanHocTap" && phieuRec.TrangThai == "Nhap")
            throw new BusinessException("Phiếu đang ở trạng thái Nháp (sinh viên chưa nộp), CVHT chưa thể chấm duyệt.", 400);

        var allCriteria = await _tieuChiDB.GetAllAsync(false, ct);
        var tcMap = allCriteria.ToDictionary(c => c.MaTC, StringComparer.OrdinalIgnoreCase);
        var existingDetails = (await _chiTietDB.GetByPhieuAsync(maPhieu, ct))
            .ToDictionary(d => d.MaTC, StringComparer.OrdinalIgnoreCase);

        foreach (var item in items)
        {
            if (!tcMap.TryGetValue(item.MaTC, out var tc) || tc.MaTCCha is null)
                continue;

            var clamped = ScoringEngine.ClampCriterionScore(item.Diem, tc.DiemToiThieu, tc.DiemToiDa);

            // RBTV8: Tiêu chí yêu cầu minh chứng bắt buộc phải có ít nhất 1 minh chứng HopLe mới được chấm > 0
            if (tc.YeuCauMinhChung && clamped > 0)
            {
                var hasValid = await _minhChungDB.HasValidEvidenceAsync(maPhieu, tc.MaTC, ct);
                if (!hasValid)
                    throw new BusinessException($"Tiêu chí {tc.MaHienThi} yêu cầu minh chứng bắt buộc: chưa có minh chứng 'Hợp lệ' nên không được duyệt điểm > 0 (RBTV8).");
            }

            existingDetails.TryGetValue(tc.MaTC, out var old);
            var lopScore = vaiTroNQL == "CanSuLop" ? clamped : old?.DiemLopDuyet;
            var cvhtScore = vaiTroNQL is "CoVanHocTap" or "ChuyenVienCTHSSV" ? clamped : old?.DiemCVHTDuyet;

            await _chiTietDB.UpsertAsync(
                maPhieu, tc.MaTC, old?.DiemSVTuCham ?? 0, lopScore, cvhtScore,
                item.GhiChu?.Trim() ?? old?.GhiChu, ct);
        }

        var updatedDetails = await _chiTietDB.GetByPhieuAsync(maPhieu, ct);
        var level = vaiTroNQL == "CanSuLop" ? ScoringLevel.CapLop : ScoringLevel.CapCVHT;
        var calc = ScoringEngine.TinhDiemTuDong(allCriteria, updatedDetails, level);

        if (vaiTroNQL == "CanSuLop")
            phieuRec.DiemLopDuyet = calc.TongDiem;
        else
            phieuRec.DiemCVHTDuyet = calc.TongDiem;

        if (vaiTroNQL == "CanSuLop" && phieuRec.DiemCVHTDuyet is not null)
        {
            var eff = ScoringEngine.TinhDiemHieuLuc(allCriteria, updatedDetails, phieuRec.TrangThai);
            phieuRec.TongDiem = eff.TongDiem;
            phieuRec.XepLoai = eff.XepLoai;
        }
        else
        {
            phieuRec.TongDiem = calc.TongDiem;
            phieuRec.XepLoai = calc.XepLoai;
        }
        if (vaiTroNQL == "ChuyenVienCTHSSV" && phieuRec.TrangThai == "TruongDaDuyet")
            phieuRec.DiemTruongDuyet = calc.TongDiem;
        await _phieuDB.UpdateScoresAndStatusAsync(phieuRec, ct);

        return await BuildFullModelAsync(phieuRec, DateTime.Now, ct);
    }

    private async Task EnsureAllActiveCriteriaExistAsync(int maPhieu, CancellationToken ct)
    {
        var allLeaves = (await _tieuChiDB.GetAllAsync(true, ct)).Where(c => c.MaTCCha is not null).ToList();
        var existing = (await _chiTietDB.GetByPhieuAsync(maPhieu, ct))
            .Select(d => d.MaTC)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var leaf in allLeaves)
        {
            if (!existing.Contains(leaf.MaTC))
                await _chiTietDB.UpsertAsync(maPhieu, leaf.MaTC, 0, null, null, null, ct);
        }
    }

    private async Task<PhieuDanhGia> BuildFullModelAsync(PhieuDanhGiaRecord rec, DateTime now, CancellationToken ct)
    {
        var model = ModelMapper.ToModel(rec);
        var details = await _chiTietDB.GetByPhieuAsync(rec.MaPhieu, ct);
        var evidence = await _minhChungDB.GetByPhieuAsync(rec.MaPhieu, null, ct);
        var history = await _lichSuDB.GetByPhieuAsync(rec.MaPhieu, ct);

        model.ChiTiet = details.Select(ModelMapper.ToModel).ToList();
        model.MinhChung = evidence.Select(ModelMapper.ToModel).ToList();
        model.LichSuDuyet = history.Select(ModelMapper.ToModel).ToList();

        var (canEdit, reason) = EvaluateSvEditPermission(
            rec.TrangThaiDot ?? "ChuaMo",
            rec.NgayBatDau ?? DateTime.MinValue,
            rec.NgayKetThuc ?? DateTime.MinValue,
            rec.TrangThai,
            now);
        model.CoTheChinhSuaSV = canEdit;
        model.LyDoKhoaSV = reason;
        return model;
    }
}
