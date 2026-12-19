using HCMUE.DRL.BUS.Models;

namespace HCMUE.DRL.GUI.DTOs;

public sealed class LoginRequest
{
    public string VaiTro { get; set; } = "SinhVien";
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DonVi { get; set; } = string.Empty;
    public string? Lop { get; set; }
    public string? LopPhuTrach { get; set; }
    public string? MaSV { get; set; }
}

public sealed class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class SaveScoresRequest
{
    public string MaDot { get; set; } = string.Empty;
    public bool Submit { get; set; }
    public List<ScoreItemInput> Items { get; set; } = new();
}

public sealed class UpdateApprovalScoresRequest
{
    public List<ScoreItemInput> Items { get; set; } = new();
}

public sealed class ReviewEvidenceRequest
{
    public string TrangThaiKiemTra { get; set; } = "ChoKiemTra";
    public string? GhiChuKiemTra { get; set; }
}

public sealed class ClassActionRequest
{
    public string MaDot { get; set; } = string.Empty;
    public List<int>? MaPhieuIds { get; set; }
    public string? GhiChu { get; set; }
}

public sealed class RemindClassRequest
{
    public string MaDot { get; set; } = string.Empty;
    public string? NoiDung { get; set; }
}

public sealed class FeedbackStudentRequest
{
    public string MaSV { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
}

public sealed class ResolveAppealRequest
{
    public bool ChapNhan { get; set; }
    public string KetQuaXuLy { get; set; } = string.Empty;
    public double? DiemMoi { get; set; }
}
