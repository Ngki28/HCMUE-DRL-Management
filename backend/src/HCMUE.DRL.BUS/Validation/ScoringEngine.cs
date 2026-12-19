using HCMUE.DRL.DAL.Records;

namespace HCMUE.DRL.BUS.Validation;

public enum ScoringLevel
{
    SinhVien,
    CapLop,
    CapCVHT
}

public sealed class ScoringResult
{
    public double TongDiem { get; set; }
    public string XepLoai { get; set; } = "Kém";
    public Dictionary<string, double> DiemTheoMat { get; set; } = new();
}

/// <summary>
/// UC 2.17 - Tính điểm tự động, chặn trần từng tiêu chí (RBTV4), chặn trần từng mặt và toàn phiếu (RBTV5).
/// </summary>
public static class ScoringEngine
{
    public static double ClampCriterionScore(double score, double min, double max)
    {
        if (double.IsNaN(score) || double.IsInfinity(score))
            return min;
        return Math.Round(Math.Clamp(score, min, max), 2);
    }

    public static string XacDinhXepLoai(double tongDiem)
    {
        var clamped = Math.Clamp(tongDiem, 0, 100);
        if (clamped >= 90) return "Xuất sắc";
        if (clamped >= 80) return "Tốt";
        if (clamped >= 65) return "Khá";
        if (clamped >= 50) return "Trung bình";
        if (clamped >= 35) return "Yếu";
        return "Kém";
    }

    public static ScoringResult TinhDiemTuDong(
        IEnumerable<TieuChiRecord> allCriteria,
        IEnumerable<ChiTietPhieuDanhGiaRecord> details,
        ScoringLevel level)
    {
        var criteriaList = allCriteria.ToList();
        var roots = criteriaList
            .Where(c => c.MaTCCha == null && c.TrangThai)
            .OrderBy(c => c.MaHienThi)
            .ToList();

        var detailMap = details.ToDictionary(d => d.MaTC, d => d, StringComparer.OrdinalIgnoreCase);

        var total = 0.0;
        var byCategory = new Dictionary<string, double>();

        foreach (var root in roots)
        {
            var children = criteriaList
                .Where(c => string.Equals(c.MaTCCha, root.MaTC, StringComparison.OrdinalIgnoreCase) && c.TrangThai)
                .ToList();

            var catSum = 0.0;
            foreach (var child in children)
            {
                if (!detailMap.TryGetValue(child.MaTC, out var ct))
                    continue;

                var rawScore = level switch
                {
                    ScoringLevel.SinhVien => ct.DiemSVTuCham,
                    ScoringLevel.CapLop => ct.DiemLopDuyet ?? ct.DiemSVTuCham,
                    ScoringLevel.CapCVHT => ct.DiemCVHTDuyet ?? ct.DiemLopDuyet ?? ct.DiemSVTuCham,
                    _ => ct.DiemSVTuCham
                };

                catSum += ClampCriterionScore(rawScore, child.DiemToiThieu, child.DiemToiDa);
            }

            // RBTV5: Chặn trần từng mặt trong đoạn [0, DiemToiDa_Mat]
            var clampedCat = Math.Round(Math.Clamp(catSum, 0, root.DiemToiDa), 2);
            byCategory[root.MaTC] = clampedCat;
            total += clampedCat;
        }

        // RBTV5: Tổng điểm toàn phiếu trong [0, 100]
        var finalTotal = Math.Round(Math.Clamp(total, 0, 100), 2);
        return new ScoringResult
        {
            TongDiem = finalTotal,
            XepLoai = XacDinhXepLoai(finalTotal),
            DiemTheoMat = byCategory
        };
    }

    /// <summary>
    /// Computes effective total from details using the highest available approved level for each row.
    /// </summary>
    public static ScoringResult TinhDiemHieuLuc(
        IEnumerable<TieuChiRecord> allCriteria,
        IEnumerable<ChiTietPhieuDanhGiaRecord> details,
        string trangThaiPhieu)
    {
        var level = trangThaiPhieu switch
        {
            "CVHTDaDuyet" or "TruongDaDuyet" => ScoringLevel.CapCVHT,
            "LopDaDuyet" => ScoringLevel.CapLop,
            _ => ScoringLevel.SinhVien
        };
        return TinhDiemTuDong(allCriteria, details, level);
    }
}
