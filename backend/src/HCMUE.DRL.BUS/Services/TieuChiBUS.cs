using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Records;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.BUS.Services;

/// <summary>
/// UC 2.14 - Quản lý khung tiêu chí đánh giá & kiểm tra RBTV3.
/// </summary>
public sealed class TieuChiBUS
{
    private readonly ITieuChiDB _tieuChiDB;

    private static readonly HashSet<string> ValidTypes = new(StringComparer.Ordinal)
    {
        "TieuChuanChinh", "TieuChiCon", "DiemThuong", "DiemTru"
    };

    public TieuChiBUS(ITieuChiDB tieuChiDB) => _tieuChiDB = tieuChiDB;

    public async Task<List<TieuChi>> LayCayTieuChiAsync(bool onlyActive = false, CancellationToken ct = default)
    {
        var list = await _tieuChiDB.GetAllAsync(onlyActive, ct);
        return list.Select(ModelMapper.ToModel).ToList();
    }

    public async Task<TieuChi> ThemTieuChiAsync(TieuChi input, CancellationToken ct = default)
    {
        var all = await _tieuChiDB.GetAllAsync(false, ct);
        var maTC = string.IsNullOrWhiteSpace(input.MaTC)
            ? $"TC_{input.MaHienThi.Trim().Replace('.', '_').ToUpperInvariant()}"
            : input.MaTC.Trim().ToUpperInvariant();

        if (all.Any(x => string.Equals(x.MaTC, maTC, StringComparison.OrdinalIgnoreCase)))
            throw new BusinessException($"Mã tiêu chí '{maTC}' đã tồn tại.");

        var candidate = new TieuChiRecord
        {
            MaTC = maTC,
            MaTCCha = string.IsNullOrWhiteSpace(input.MaTCCha) ? null : input.MaTCCha.Trim(),
            MaHienThi = input.MaHienThi.Trim(),
            TenTC = input.TenTC.Trim(),
            NoiDung = input.NoiDung?.Trim(),
            LoaiTieuChi = input.LoaiTieuChi.Trim(),
            DiemToiThieu = input.DiemToiThieu,
            DiemToiDa = input.DiemToiDa,
            YeuCauMinhChung = input.YeuCauMinhChung,
            TrangThai = input.TrangThai
        };

        ValidateRbtv3(all, candidate, isNew: true);
        await _tieuChiDB.InsertAsync(candidate, ct);
        return ModelMapper.ToModel(candidate);
    }

    public async Task<TieuChi> CapNhatTieuChiAsync(string maTC, TieuChi input, CancellationToken ct = default)
    {
        var all = await _tieuChiDB.GetAllAsync(false, ct);
        var existing = all.FirstOrDefault(x => string.Equals(x.MaTC, maTC, StringComparison.OrdinalIgnoreCase))
            ?? throw new BusinessException($"Không tìm thấy tiêu chí {maTC}.", 404);

        var candidate = new TieuChiRecord
        {
            MaTC = existing.MaTC,
            MaTCCha = string.IsNullOrWhiteSpace(input.MaTCCha) ? null : input.MaTCCha.Trim(),
            MaHienThi = input.MaHienThi.Trim(),
            TenTC = input.TenTC.Trim(),
            NoiDung = input.NoiDung?.Trim(),
            LoaiTieuChi = input.LoaiTieuChi.Trim(),
            DiemToiThieu = input.DiemToiThieu,
            DiemToiDa = input.DiemToiDa,
            YeuCauMinhChung = input.YeuCauMinhChung,
            TrangThai = input.TrangThai
        };

        ValidateRbtv3(all, candidate, isNew: false);
        await _tieuChiDB.UpdateAsync(candidate, ct);
        return ModelMapper.ToModel(candidate);
    }

    public async Task XoaTieuChiAsync(string maTC, CancellationToken ct = default)
    {
        var all = await _tieuChiDB.GetAllAsync(false, ct);
        var existing = all.FirstOrDefault(x => string.Equals(x.MaTC, maTC, StringComparison.OrdinalIgnoreCase))
            ?? throw new BusinessException($"Không tìm thấy tiêu chí {maTC}.", 404);

        if (existing.MaTCCha is null)
            throw new BusinessException("Không được xóa tiêu chuẩn chính (5 mặt đánh giá gốc I–V theo RBTV3).", 409);

        if (await _tieuChiDB.IsReferencedAsync(existing.MaTC, ct))
            throw new BusinessException($"Không thể xóa tiêu chí {existing.MaHienThi} vì đã có dữ liệu phiếu/minh chứng/khiếu nại tham chiếu. Vui lòng tắt cờ 'Đang áp dụng' thay thế.", 409);

        await _tieuChiDB.DeleteAsync(existing.MaTC, ct);
    }

    public static void ValidateRbtv3(List<TieuChiRecord> currentAll, TieuChiRecord candidate, bool isNew)
    {
        if (string.IsNullOrWhiteSpace(candidate.MaHienThi))
            throw new BusinessException("Mã hiển thị không được để trống.");
        if (string.IsNullOrWhiteSpace(candidate.TenTC))
            throw new BusinessException("Tên tiêu chí không được để trống.");
        if (!ValidTypes.Contains(candidate.LoaiTieuChi))
            throw new BusinessException($"Loại tiêu chí '{candidate.LoaiTieuChi}' không hợp lệ.");
        if (candidate.DiemToiThieu > candidate.DiemToiDa)
            throw new BusinessException("Điểm tối thiểu không được lớn hơn điểm tối đa (RBTV3).");
        if (candidate.MaTCCha is not null && string.Equals(candidate.MaTC, candidate.MaTCCha, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Tiêu chí không được tự tham chiếu làm cha của chính nó (RBTV3).");

        if (candidate.LoaiTieuChi == "TieuChuanChinh" && candidate.MaTCCha is not null)
            throw new BusinessException("Tiêu chuẩn chính (cấp gốc) không được chọn tiêu chuẩn cha.");
        if (candidate.LoaiTieuChi != "TieuChuanChinh" && candidate.MaTCCha is null)
            throw new BusinessException("Tiêu chí con / Điểm thưởng / Điểm trừ phải thuộc về một tiêu chuẩn chính (mặt I–V).");
        if (candidate.LoaiTieuChi == "DiemTru" && candidate.DiemToiThieu >= 0)
            throw new BusinessException("Tiêu chí điểm trừ phải có Điểm tối thiểu âm (< 0).");
        if (candidate.LoaiTieuChi == "DiemTru" && candidate.DiemToiDa > 0)
            throw new BusinessException("Tiêu chí điểm trừ phải có Điểm tối đa <= 0.");
        if (candidate.LoaiTieuChi == "DiemThuong" && candidate.DiemToiDa <= 0)
            throw new BusinessException("Tiêu chí điểm thưởng phải có Điểm tối đa > 0.");

        var simulated = currentAll
            .Where(x => isNew || !string.Equals(x.MaTC, candidate.MaTC, StringComparison.OrdinalIgnoreCase))
            .Concat(new[] { candidate })
            .ToList();

        // Cycle check
        if (HasCycle(simulated, candidate.MaTC))
            throw new BusinessException("Phát hiện vòng lặp phân cấp cha–con trong cây tiêu chí (RBTV3).");

        // Validate root sum == 100
        var activeRoots = simulated.Where(x => x.MaTCCha is null && x.TrangThai).ToList();
        var rootSum = activeRoots.Sum(x => x.DiemToiDa);
        if (candidate.MaTCCha is null && Math.Abs(rootSum - 100.0) > 0.001)
            throw new BusinessException($"Tổng điểm tối đa của các tiêu chuẩn chính đang áp dụng phải đúng bằng 100 điểm (hiện tại: {rootSum:0.##} điểm - RBTV3).");

        // Validate children cap per parent (exclude DiemThuong / DiemTru per RBTV3!)
        if (candidate.MaTCCha is not null)
        {
            var parent = simulated.FirstOrDefault(x => string.Equals(x.MaTC, candidate.MaTCCha, StringComparison.OrdinalIgnoreCase))
                ?? throw new BusinessException($"Không tìm thấy tiêu chuẩn cha '{candidate.MaTCCha}'.");
            if (parent.MaTCCha is not null || parent.LoaiTieuChi != "TieuChuanChinh")
                throw new BusinessException("Tiêu chuẩn cha bắt buộc phải là một trong 5 mặt đánh giá gốc (TieuChuanChinh I–V - RBTV3).");

            var subSum = simulated
                .Where(x => string.Equals(x.MaTCCha, parent.MaTC, StringComparison.OrdinalIgnoreCase)
                            && x.LoaiTieuChi == "TieuChiCon" && x.TrangThai)
                .Sum(x => x.DiemToiDa);

            if (subSum > parent.DiemToiDa + 0.001)
                throw new BusinessException($"Tổng điểm tối đa của các tiêu chí con thuộc Mặt {parent.MaHienThi} ({subSum:0.##}đ) vượt quá trần của tiêu chuẩn cha ({parent.DiemToiDa:0.##}đ) (RBTV3).");
        }
        else
        {
            // Parent max lowered below its active children
            var subSum = simulated
                .Where(x => string.Equals(x.MaTCCha, candidate.MaTC, StringComparison.OrdinalIgnoreCase)
                            && x.LoaiTieuChi == "TieuChiCon" && x.TrangThai)
                .Sum(x => x.DiemToiDa);
            if (subSum > candidate.DiemToiDa + 0.001)
                throw new BusinessException($"Không thể giảm trần Mặt {candidate.MaHienThi} xuống {candidate.DiemToiDa:0.##}đ vì tổng điểm các tiêu chí con đang là {subSum:0.##}đ (RBTV3).");
        }
    }

    private static bool HasCycle(List<TieuChiRecord> list, string startMaTC)
    {
        var map = list.ToDictionary(x => x.MaTC, x => x.MaTCCha, StringComparer.OrdinalIgnoreCase);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var current = startMaTC;
        while (current is not null)
        {
            if (!visited.Add(current))
                return true;
            if (!map.TryGetValue(current, out current!))
                break;
        }
        return false;
    }
}
