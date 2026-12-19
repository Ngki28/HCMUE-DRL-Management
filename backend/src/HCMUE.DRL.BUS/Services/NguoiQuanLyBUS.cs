using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Records;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.BUS.Services;

/// <summary>
/// Điều phối nghiệp vụ xét duyệt đa cấp & quản lý lớp / toàn trường (RBTV6, RBTV7, RBTV8, UC 2.10, 2.11, 2.15).
/// </summary>
public sealed class NguoiQuanLyBUS
{
    private readonly ISinhVienDB _sinhVienDB;
    private readonly IPhieuDanhGiaDB _phieuDB;
    private readonly IChiTietPhieuDanhGiaDB _chiTietDB;
    private readonly ITieuChiDB _tieuChiDB;
    private readonly IMinhChungHoatDongDB _mcDB;
    private readonly ILichSuDuyetPhieuDB _lichSuDB;
    private readonly IDotDanhGiaDB _dotDB;
    private readonly IThongBaoDB _thongBaoDB;

    public NguoiQuanLyBUS(
        ISinhVienDB sinhVienDB,
        IPhieuDanhGiaDB phieuDB,
        IChiTietPhieuDanhGiaDB chiTietDB,
        ITieuChiDB tieuChiDB,
        IMinhChungHoatDongDB mcDB,
        ILichSuDuyetPhieuDB lichSuDB,
        IDotDanhGiaDB dotDB,
        IThongBaoDB thongBaoDB)
    {
        _sinhVienDB = sinhVienDB;
        _phieuDB = phieuDB;
        _chiTietDB = chiTietDB;
        _tieuChiDB = tieuChiDB;
        _mcDB = mcDB;
        _lichSuDB = lichSuDB;
        _dotDB = dotDB;
        _thongBaoDB = thongBaoDB;
    }

    public async Task<List<ClassSheetRow>> LayDanhSachPhieuLopAsync(string lop, string maDot, string? search = null, string? trangThai = null, CancellationToken ct = default)
    {
        var students = await _sinhVienDB.GetByLopAsync(lop, ct);
        var sheets = await _phieuDB.GetByDotAsync(maDot, null, lop, ct);
        var sheetMap = sheets.ToDictionary(s => s.MaSV, StringComparer.OrdinalIgnoreCase);

        var rows = new List<ClassSheetRow>();
        foreach (var sv in students)
        {
            sheetMap.TryGetValue(sv.MaSV, out var p);
            int totalMc = 0, pendingMc = 0, invalidMc = 0;
            if (p is not null)
            {
                var mcs = await _mcDB.GetByPhieuAsync(p.MaPhieu, null, ct);
                totalMc = mcs.Count;
                pendingMc = mcs.Count(m => m.TrangThaiKiemTra == "ChoKiemTra");
                invalidMc = mcs.Count(m => m.TrangThaiKiemTra == "KhongHopLe");
            }

            rows.Add(new ClassSheetRow
            {
                MaSV = sv.MaSV,
                HoTen = sv.HoTen,
                Lop = sv.Lop,
                Khoa = sv.Khoa,
                MaPhieu = p?.MaPhieu,
                NgayNop = p?.NgayNop,
                DiemSVTuCham = p?.DiemSVTuCham,
                DiemLopDuyet = p?.DiemLopDuyet,
                DiemCVHTDuyet = p?.DiemCVHTDuyet,
                TongDiem = p?.TongDiem,
                XepLoai = p?.XepLoai,
                TrangThaiPhieu = p?.TrangThai,
                SoMinhChung = totalMc,
                SoMinhChungCho = pendingMc,
                SoMinhChungKhongHopLe = invalidMc,
                DuongDanBienBan = p?.DuongDanBienBan,
                BienBanTenTep = p?.BienBanTenTep,
                CoDuLieuBienBan = p?.CoDuLieuBienBan ?? false
            });
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            rows = rows.Where(r =>
                r.MaSV.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                r.HoTen.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(trangThai) && trangThai != "ALL")
        {
            rows = trangThai == "ChuaNop"
                ? rows.Where(r => r.MaPhieu is null || r.TrangThaiPhieu == "Nhap").ToList()
                : rows.Where(r => string.Equals(r.TrangThaiPhieu, trangThai, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return rows;
    }

    public async Task<int> NhacNhoSinhVienChuaNopAsync(AuthUserInfo manager, string maDot, string? customMessage = null, CancellationToken ct = default)
    {
        if (manager.VaiTro is not ("CanSuLop" or "CoVanHocTap"))
            throw new BusinessException("Chỉ Ban cán sự lớp hoặc Cố vấn học tập mới có thể gửi thông báo nhắc lớp.", 403);
        if (string.IsNullOrWhiteSpace(manager.LopPhuTrach))
            throw new BusinessException("Tài khoản chưa được gán lớp phụ trách.");

        var dot = await _dotDB.GetByMaDotAsync(maDot, ct)
            ?? throw new BusinessException($"Không tìm thấy đợt đánh giá {maDot}.", 404);

        var rows = await LayDanhSachPhieuLopAsync(manager.LopPhuTrach, maDot, null, null, ct);
        var notSubmitted = rows.Where(r => r.MaPhieu is null || r.TrangThaiPhieu == "Nhap").ToList();
        if (notSubmitted.Count == 0)
            return 0;

        var msg = string.IsNullOrWhiteSpace(customMessage)
            ? $"Em chưa hoàn tất nộp phiếu tự đánh giá ĐRL đợt {dot.TenDot}. Hạn nộp: {dot.NgayKetThuc:dd/MM/yyyy}."
            : customMessage.Trim();

        foreach (var sv in notSubmitted)
        {
            await _thongBaoDB.InsertAsync(new ThongBaoRecord
            {
                MaSV = sv.MaSV,
                MaDot = maDot,
                MaNQL = manager.UserId,
                TieuDe = $"Nhắc nộp phiếu tự đánh giá ({maDot})",
                NoiDung = msg,
                NgayTao = DateTime.Now
            }, ct);
        }
        return notSubmitted.Count;
    }

    public async Task GuiPhanHoiSinhVienAsync(AuthUserInfo manager, string maSV, string maDot, string noiDung, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(noiDung))
            throw new BusinessException("Vui lòng nhập nội dung phản hồi gửi sinh viên.");

        var sv = await _sinhVienDB.GetByMaSVAsync(maSV, ct)
            ?? throw new BusinessException($"Không tìm thấy sinh viên {maSV}.", 404);
        if (manager.VaiTro is "CanSuLop" or "CoVanHocTap" &&
            !string.Equals(manager.LopPhuTrach, sv.Lop, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Bạn chỉ được gửi phản hồi cho sinh viên thuộc lớp mình phụ trách (RBTV6).", 403);

        await _thongBaoDB.InsertAsync(new ThongBaoRecord
        {
            MaSV = maSV,
            MaDot = maDot,
            MaNQL = manager.UserId,
            TieuDe = $"Phản hồi rà soát minh chứng ({maDot})",
            NoiDung = noiDung.Trim(),
            NgayTao = DateTime.Now
        }, ct);
    }

    public async Task UploadBienBanLopAsync(AuthUserInfo manager, string maDot, string fileName, byte[] fileData, CancellationToken ct = default)
    {
        if (manager.VaiTro is not ("CanSuLop" or "CoVanHocTap"))
            throw new BusinessException("Chỉ Ban cán sự lớp hoặc CVHT mới được tải biên bản họp lớp.", 403);
        if (string.IsNullOrWhiteSpace(manager.LopPhuTrach))
            throw new BusinessException("Tài khoản chưa được gán lớp phụ trách.");

        var (_, sizeKB) = FileValidator.ValidateEvidenceOrSupplement(fileName, fileData, pdfOnly: true);
        var cleanName = FileValidator.SanitizeFileName(fileName);
        var sheets = await _phieuDB.GetByDotAsync(maDot, null, manager.LopPhuTrach, ct);
        if (sheets.Count == 0)
            throw new BusinessException($"Lớp {manager.LopPhuTrach} chưa có phiếu đánh giá nào trong đợt {maDot}.");

        foreach (var s in sheets)
        {
            var path = $"db://bienban/{s.MaPhieu}/{cleanName}";
            await _phieuDB.UpdateBienBanAsync(s.MaPhieu, path, cleanName, sizeKB, fileData, ct);
        }
    }

    public async Task<FileDownloadDto> TaiBienBanAsync(AuthUserInfo user, int maPhieu, CancellationToken ct = default)
    {
        var phieu = await _phieuDB.GetByIdAsync(maPhieu, ct)
            ?? throw new BusinessException($"Không tìm thấy phiếu #{maPhieu}.", 404);

        if (user.VaiTro != "ChuyenVienCTHSSV")
        {
            var sameClass = user.VaiTro is "CanSuLop" or "CoVanHocTap" &&
                            string.Equals(user.LopPhuTrach, phieu.Lop, StringComparison.OrdinalIgnoreCase);
            var ownSheet = string.Equals(user.MaSV, phieu.MaSV, StringComparison.OrdinalIgnoreCase);
            if (!sameClass && !ownSheet)
                throw new BusinessException("Bạn không có quyền xem biên bản họp lớp này.", 403);
        }

        var file = await _phieuDB.GetBienBanFileAsync(maPhieu, ct)
            ?? throw new BusinessException("Phiếu này chưa có dữ liệu tệp PDF biên bản họp lớp lưu trong CSDL.", 404);

        return new FileDownloadDto
        {
            FileName = file.TenTep,
            ContentType = "application/pdf",
            Data = file.DuLieu
        };
    }

    /// <summary>
    /// Ban cán sự lớp duyệt điểm cấp lớp (RBTV6, RBTV8). Bắt buộc có biên bản họp lớp.
    /// </summary>
    public async Task DuyetCapLopAsync(AuthUserInfo manager, string maDot, List<int>? maPhieuIds, string? ghiChu, string? bienBanTenTep = null, byte[]? bienBanData = null, CancellationToken ct = default)
    {
        if (manager.VaiTro != "CanSuLop")
            throw new BusinessException("Chỉ Ban cán sự lớp mới có quyền duyệt cấp lớp (RBTV6).", 403);
        if (string.IsNullOrWhiteSpace(manager.LopPhuTrach))
            throw new BusinessException("Tài khoản chưa được gán lớp phụ trách.");

        var sheets = await _phieuDB.GetByDotAsync(maDot, null, manager.LopPhuTrach, ct);
        if (maPhieuIds is { Count: > 0 })
            sheets = sheets.Where(s => maPhieuIds.Contains(s.MaPhieu)).ToList();

        var targets = sheets.Where(s => s.TrangThai is "DaNop" or "YeuCauChinhSua").ToList();
        if (targets.Count == 0)
            throw new BusinessException("Không có phiếu nào ở trạng thái 'Đã nộp' hoặc 'Yêu cầu chỉnh sửa' để duyệt cấp lớp.");

        // Upload minutes if attached now
        if (bienBanData is { Length: > 0 } && !string.IsNullOrWhiteSpace(bienBanTenTep))
        {
            var (_, sizeKB) = FileValidator.ValidateEvidenceOrSupplement(bienBanTenTep, bienBanData, pdfOnly: true);
            var clean = FileValidator.SanitizeFileName(bienBanTenTep);
            foreach (var p in targets)
            {
                var path = $"db://bienban/{p.MaPhieu}/{clean}";
                await _phieuDB.UpdateBienBanAsync(p.MaPhieu, path, clean, sizeKB, bienBanData, ct);
                p.DuongDanBienBan = path;
                p.BienBanTenTep = clean;
            }
        }

        // RBTV6: Check all targets have meeting minutes
        var missingMinutes = targets.Where(t => string.IsNullOrWhiteSpace(t.DuongDanBienBan)).ToList();
        if (missingMinutes.Count > 0)
            throw new BusinessException("Bắt buộc đính kèm tệp Biên bản họp lớp (PDF) trước khi duyệt điểm cấp lớp (RBTV6).");

        var allCriteria = await _tieuChiDB.GetAllAsync(false, ct);
        var tcMap = allCriteria.ToDictionary(c => c.MaTC, StringComparer.OrdinalIgnoreCase);

        foreach (var p in targets)
        {
            var details = await _chiTietDB.GetByPhieuAsync(p.MaPhieu, ct);
            if (details.Count == 0)
                throw new BusinessException($"Phiếu #{p.MaPhieu} ({p.MaSV}) chưa có dữ liệu chi tiết điểm tiêu chí. Vui lòng mở chi tiết phiếu để cập nhật trước khi duyệt cấp lớp.");

            // RBTV8: Ensure required-evidence criteria with DiemLopDuyet > 0 have HopLe evidence; otherwise cap to 0
            foreach (var d in details)
            {
                var lopVal = d.DiemLopDuyet ?? d.DiemSVTuCham;
                if (tcMap.TryGetValue(d.MaTC, out var tc) && tc.YeuCauMinhChung && lopVal > 0 && d.SoMinhChungHopLe == 0)
                    lopVal = 0;

                lopVal = ScoringEngine.ClampCriterionScore(lopVal, d.DiemToiThieu, d.DiemToiDa);
                await _chiTietDB.UpsertAsync(p.MaPhieu, d.MaTC, d.DiemSVTuCham, lopVal, d.DiemCVHTDuyet, d.GhiChu, ct);
            }

            var updated = await _chiTietDB.GetByPhieuAsync(p.MaPhieu, ct);
            var calc = ScoringEngine.TinhDiemTuDong(allCriteria, updated, ScoringLevel.CapLop);
            p.DiemLopDuyet = calc.TongDiem;
            p.TongDiem = calc.TongDiem;
            p.XepLoai = calc.XepLoai;
            p.TrangThai = "LopDaDuyet";

            await _phieuDB.UpdateScoresAndStatusAsync(p, ct);
            await _lichSuDB.InsertAsync(new LichSuDuyetPhieuRecord
            {
                MaPhieu = p.MaPhieu,
                MaNQL = manager.UserId,
                CapDuyet = "CapLop",
                ThoiGianDuyet = DateTime.Now,
                TrangThaiDuyet = "DaDuyet",
                GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? "Đã duyệt điểm cấp lớp kèm biên bản họp lớp." : ghiChu.Trim()
            }, ct);
        }
    }

    /// <summary>
    /// CVHT xác nhận duyệt cấp lớp/CVHT (RBTV6, RBTV8).
    /// </summary>
    public async Task DuyetCapCVHTAsync(AuthUserInfo manager, string maDot, List<int>? maPhieuIds, string? ghiChu, CancellationToken ct = default)
    {
        if (manager.VaiTro != "CoVanHocTap")
            throw new BusinessException("Chỉ Cố vấn học tập mới có quyền xác nhận duyệt cấp CVHT (RBTV6).", 403);
        if (string.IsNullOrWhiteSpace(manager.LopPhuTrach))
            throw new BusinessException("Tài khoản chưa được gán lớp phụ trách.");

        var sheets = await _phieuDB.GetByDotAsync(maDot, null, manager.LopPhuTrach, ct);
        if (maPhieuIds is { Count: > 0 })
            sheets = sheets.Where(s => maPhieuIds.Contains(s.MaPhieu)).ToList();

        var targets = sheets.Where(s => s.TrangThai == "LopDaDuyet").ToList();
        if (targets.Count == 0)
            throw new BusinessException("Không có phiếu nào ở trạng thái 'Lớp đã duyệt' để CVHT xác nhận (RBTV6).");

        var missingMinutes = targets.Where(t => string.IsNullOrWhiteSpace(t.DuongDanBienBan)).ToList();
        if (missingMinutes.Count > 0)
            throw new BusinessException("Thiếu tệp Biên bản họp lớp đính kèm. Không thể duyệt cấp CVHT (RBTV6).");

        var allCriteria = await _tieuChiDB.GetAllAsync(false, ct);
        var tcMap = allCriteria.ToDictionary(c => c.MaTC, StringComparer.OrdinalIgnoreCase);

        foreach (var p in targets)
        {
            var details = await _chiTietDB.GetByPhieuAsync(p.MaPhieu, ct);
            if (details.Count == 0)
                throw new BusinessException($"Phiếu #{p.MaPhieu} ({p.MaSV}) chưa có dữ liệu chi tiết điểm tiêu chí. Vui lòng kiểm tra trước khi duyệt cấp CVHT.");

            foreach (var d in details)
            {
                var cvhtVal = d.DiemCVHTDuyet ?? d.DiemLopDuyet ?? d.DiemSVTuCham;
                if (tcMap.TryGetValue(d.MaTC, out var tc) && tc.YeuCauMinhChung && cvhtVal > 0 && d.SoMinhChungHopLe == 0)
                    cvhtVal = 0;

                cvhtVal = ScoringEngine.ClampCriterionScore(cvhtVal, d.DiemToiThieu, d.DiemToiDa);
                await _chiTietDB.UpsertAsync(p.MaPhieu, d.MaTC, d.DiemSVTuCham, d.DiemLopDuyet ?? cvhtVal, cvhtVal, d.GhiChu, ct);
            }

            var updated = await _chiTietDB.GetByPhieuAsync(p.MaPhieu, ct);
            var calc = ScoringEngine.TinhDiemTuDong(allCriteria, updated, ScoringLevel.CapCVHT);
            p.DiemCVHTDuyet = calc.TongDiem;
            p.TongDiem = calc.TongDiem;
            p.XepLoai = calc.XepLoai;
            p.TrangThai = "CVHTDaDuyet";

            await _phieuDB.UpdateScoresAndStatusAsync(p, ct);
            await _lichSuDB.InsertAsync(new LichSuDuyetPhieuRecord
            {
                MaPhieu = p.MaPhieu,
                MaNQL = manager.UserId,
                CapDuyet = "CapCVHT",
                ThoiGianDuyet = DateTime.Now,
                TrangThaiDuyet = "DaDuyet",
                GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? "CVHT xác nhận bảng điểm rèn luyện lớp." : ghiChu.Trim()
            }, ct);
        }
    }

    public async Task YeuCauChinhSuaAsync(AuthUserInfo manager, string maDot, List<int>? maPhieuIds, string lyDo, CancellationToken ct = default)
    {
        if (manager.VaiTro != "CoVanHocTap")
            throw new BusinessException("Chỉ Cố vấn học tập mới có quyền trả hồ sơ yêu cầu chỉnh sửa (RBTV6).", 403);
        if (string.IsNullOrWhiteSpace(lyDo))
            throw new BusinessException("Vui lòng nhập lý do yêu cầu chỉnh sửa để Ban cán sự lớp cập nhật lại.");

        var sheets = await _phieuDB.GetByDotAsync(maDot, null, manager.LopPhuTrach, ct);
        if (maPhieuIds is { Count: > 0 })
            sheets = sheets.Where(s => maPhieuIds.Contains(s.MaPhieu)).ToList();

        var targets = sheets.Where(s => s.TrangThai == "LopDaDuyet").ToList();
        if (targets.Count == 0)
            throw new BusinessException("Không có phiếu nào ở trạng thái 'Lớp đã duyệt' để trả lại.");

        foreach (var p in targets)
        {
            p.TrangThai = "YeuCauChinhSua";
            await _phieuDB.UpdateScoresAndStatusAsync(p, ct);
            await _lichSuDB.InsertAsync(new LichSuDuyetPhieuRecord
            {
                MaPhieu = p.MaPhieu,
                MaNQL = manager.UserId,
                CapDuyet = "CapCVHT",
                ThoiGianDuyet = DateTime.Now,
                TrangThaiDuyet = "YeuCauChinhSua",
                GhiChu = lyDo.Trim()
            }, ct);
        }
    }

    public async Task<(List<SchoolSummaryRow> Faculties, List<PendingClassRow> PendingClasses, int TotalFaculties, int ApprovedClasses, int TotalClasses, int TotalStudents, double AvgScore)>
        LayTongHopTruongAsync(string maDot, string? search = null, CancellationToken ct = default)
    {
        var allStudents = await _sinhVienDB.GetAllAsync(ct);
        var sheets = await _phieuDB.GetByDotAsync(maDot, null, null, ct);
        var sheetMap = sheets.ToDictionary(s => s.MaSV, StringComparer.OrdinalIgnoreCase);

        var classes = allStudents
            .GroupBy(s => new { s.Khoa, s.Lop })
            .Select(g =>
            {
                var classSheets = g.Select(sv => sheetMap.TryGetValue(sv.MaSV, out var p) ? p : null)
                                   .Where(p => p is not null).Select(p => p!).ToList();
                var cvhtDone = classSheets.Count > 0 && classSheets.All(p => p.TrangThai is "CVHTDaDuyet" or "TruongDaDuyet");
                var schoolDone = classSheets.Count > 0 && classSheets.All(p => p.TrangThai == "TruongDaDuyet");
                var lopDone = classSheets.Count(p => p.TrangThai is "LopDaDuyet" or "CVHTDaDuyet" or "TruongDaDuyet");
                return new
                {
                    g.Key.Khoa,
                    g.Key.Lop,
                    TongSV = g.Count(),
                    DaNop = classSheets.Count(p => p.TrangThai != "Nhap"),
                    DaDuyetLop = lopDone,
                    DaDuyetCVHT = classSheets.Count(p => p.TrangThai is "CVHTDaDuyet" or "TruongDaDuyet"),
                    CvhtDone = cvhtDone,
                    SchoolDone = schoolDone,
                    Sheets = classSheets
                };
            })
            .ToList();

        var facultyRows = classes
            .GroupBy(c => c.Khoa)
            .Select(g =>
            {
                var allFacSheets = g.SelectMany(c => c.Sheets).ToList();
                var tongLop = g.Count();
                var cvhtCnt = g.Count(c => c.CvhtDone);
                var schoolCnt = g.Count(c => c.SchoolDone);
                var avg = allFacSheets.Count > 0 ? Math.Round(allFacSheets.Average(p => p.TongDiem), 1) : 0;
                var khaXs = allFacSheets.Count > 0
                    ? Math.Round(allFacSheets.Count(p => p.TongDiem >= 65) * 100.0 / allFacSheets.Count, 1)
                    : 0;
                var status = schoolCnt == tongLop && tongLop > 0
                    ? "Đã công bố cấp Trường"
                    : cvhtCnt == tongLop
                        ? "Sẵn sàng duyệt"
                        : $"Còn {tongLop - cvhtCnt} lớp chờ CVHT";
                return new SchoolSummaryRow
                {
                    Khoa = g.Key,
                    TongLop = tongLop,
                    LopDaDuyetCVHT = cvhtCnt,
                    LopDaDuyetTruong = schoolCnt,
                    TongSV = g.Sum(c => c.TongSV),
                    SoPhieuDaDuyet = allFacSheets.Count(p => p.TrangThai is "CVHTDaDuyet" or "TruongDaDuyet"),
                    DiemTB = avg,
                    TyLeKhaXS = khaXs,
                    TrangThaiCapTruong = status
                };
            })
            .OrderBy(f => f.Khoa)
            .ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            facultyRows = facultyRows.Where(f => f.Khoa.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var pendingClasses = classes
            .Where(c => !c.CvhtDone)
            .Select(c => new PendingClassRow
            {
                Khoa = c.Khoa,
                Lop = c.Lop,
                TongSV = c.TongSV,
                DaNop = c.DaNop,
                DaDuyetLop = c.DaDuyetLop,
                DaDuyetCVHT = c.DaDuyetCVHT,
                TrangThai = c.DaDuyetLop > 0 ? "Chờ CVHT duyệt" : "Chưa hoàn tất cấp lớp"
            })
            .OrderBy(p => p.Khoa).ThenBy(p => p.Lop)
            .ToList();

        var overallAvg = sheets.Count > 0 ? Math.Round(sheets.Average(p => p.TongDiem), 1) : 0;
        return (
            facultyRows,
            pendingClasses,
            classes.Select(c => c.Khoa).Distinct().Count(),
            classes.Count(c => c.CvhtDone),
            classes.Count,
            allStudents.Count,
            overallAvg
        );
    }

    /// <summary>
    /// UC 2.15 + Reconciliation:
    /// Chuyển các phiếu CVHTDaDuyet -> TruongDaDuyet (khóa chỉnh sửa SV theo RBTV7)
    /// và chuyển đợt -> DangPhucKhao (giữ mở nhận khiếu nại đến HanKhieuNai theo RBTV9).
    /// </summary>
    public async Task<int> PheDuyetTongHopTruongAsync(AuthUserInfo manager, string maDot, CancellationToken ct = default)
    {
        if (manager.VaiTro != "ChuyenVienCTHSSV")
            throw new BusinessException("Chỉ Chuyên viên Phòng CTHSSV mới có quyền phê duyệt tổng hợp cấp Trường (RBTV6).", 403);

        var dot = await _dotDB.GetByMaDotAsync(maDot, ct)
            ?? throw new BusinessException($"Không tìm thấy đợt đánh giá {maDot}.", 404);

        var sheets = await _phieuDB.GetByDotAsync(maDot, null, null, ct);
        var ready = sheets.Where(s => s.TrangThai == "CVHTDaDuyet").ToList();
        if (ready.Count == 0 && !sheets.Any(s => s.TrangThai == "TruongDaDuyet"))
            throw new BusinessException("Chưa có phiếu nào hoàn tất duyệt cấp CVHT để phê duyệt cấp Trường.");

        var count = 0;
        foreach (var p in ready)
        {
            if (string.IsNullOrWhiteSpace(p.DuongDanBienBan))
                throw new BusinessException($"Phiếu #{p.MaPhieu} ({p.MaSV}) thiếu biên bản họp lớp (RBTV6).");

            p.DiemTruongDuyet = p.DiemCVHTDuyet ?? p.TongDiem;
            p.TongDiem = p.DiemTruongDuyet.Value;
            p.XepLoai = ScoringEngine.XacDinhXepLoai(p.TongDiem);
            p.TrangThai = "TruongDaDuyet";

            await _phieuDB.UpdateScoresAndStatusAsync(p, ct);
            await _lichSuDB.InsertAsync(new LichSuDuyetPhieuRecord
            {
                MaPhieu = p.MaPhieu,
                MaNQL = manager.UserId,
                CapDuyet = "CapTruong",
                ThoiGianDuyet = DateTime.Now,
                TrangThaiDuyet = "DaDuyet",
                GhiChu = "Phòng CTHSSV phê duyệt tổng hợp cấp Trường và công bố kết quả."
            }, ct);
            count++;
        }

        // Chuyển đợt sang DangPhucKhao để SV vẫn gửi khiếu nại đến HanKhieuNai (RBTV9), đồng thời khóa sửa trực tiếp (RBTV7)
        if (dot.TrangThai != "DaKhoaSo")
            await _dotDB.UpdateTrangThaiAsync(maDot, "DangPhucKhao", ct);

        return count;
    }
}
