using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Security;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.BUS.Services;

public sealed class AuthBUS
{
    private readonly ISinhVienDB _sinhVienDB;
    private readonly INguoiQuanLyDB _nguoiQuanLyDB;

    public AuthBUS(ISinhVienDB sinhVienDB, INguoiQuanLyDB nguoiQuanLyDB)
    {
        _sinhVienDB = sinhVienDB;
        _nguoiQuanLyDB = nguoiQuanLyDB;
    }

    public async Task<AuthUserInfo> DangNhapAsync(string role, string username, string password, CancellationToken ct = default)
    {
        var user = username?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(password))
            throw new BusinessException("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.");

        if (string.Equals(role, "SinhVien", StringComparison.OrdinalIgnoreCase))
        {
            var sv = await _sinhVienDB.GetByMaSVAsync(user, ct);
            if (sv is null || !sv.TrangThai || !PasswordHasher.Verify(password, sv.MatKhauHash))
                throw new BusinessException("Sai mã sinh viên, mật khẩu hoặc tài khoản đang bị khóa.", 401);

            return new AuthUserInfo
            {
                UserId = sv.MaSV,
                HoTen = sv.HoTen,
                VaiTro = "SinhVien",
                Email = sv.Email,
                DonVi = sv.Khoa,
                Lop = sv.Lop,
                MaSV = sv.MaSV
            };
        }

        var nql = await _nguoiQuanLyDB.GetByMaNQLAsync(user, ct);
        if (nql is null || !nql.TrangThai || !PasswordHasher.Verify(password, nql.MatKhauHash))
            throw new BusinessException("Sai mã tài khoản quản lý, mật khẩu hoặc tài khoản đang bị khóa.", 401);

        if (!string.IsNullOrWhiteSpace(role) && !string.Equals(role, nql.VaiTro, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException($"Tài khoản {user} không thuộc vai trò đã chọn. Vui lòng chọn đúng vai trò truy cập.", 403);

        return new AuthUserInfo
        {
            UserId = nql.MaNQL,
            HoTen = nql.HoTen,
            VaiTro = nql.VaiTro,
            Email = nql.Email,
            DonVi = nql.DonVi,
            Lop = nql.LopPhuTrach,
            LopPhuTrach = nql.LopPhuTrach,
            MaSV = nql.MaSV
        };
    }

    public async Task DoiMatKhauAsync(string role, string userId, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
            throw new BusinessException("Vui lòng nhập đầy đủ mật khẩu hiện tại và mật khẩu mới.");
        if (newPassword.Length < 6)
            throw new BusinessException("Mật khẩu mới phải có ít nhất 6 ký tự.");
        if (string.Equals(currentPassword, newPassword, StringComparison.Ordinal))
            throw new BusinessException("Mật khẩu mới phải khác mật khẩu hiện tại.");

        if (string.Equals(role, "SinhVien", StringComparison.OrdinalIgnoreCase))
        {
            var sv = await _sinhVienDB.GetByMaSVAsync(userId, ct)
                ?? throw new BusinessException("Không tìm thấy tài khoản sinh viên.", 404);
            if (!PasswordHasher.Verify(currentPassword, sv.MatKhauHash))
                throw new BusinessException("Mật khẩu hiện tại không đúng.", 400);
            await _sinhVienDB.UpdatePasswordHashAsync(userId, PasswordHasher.Hash(newPassword), ct);
            return;
        }

        var nql = await _nguoiQuanLyDB.GetByMaNQLAsync(userId, ct)
            ?? throw new BusinessException("Không tìm thấy tài khoản quản lý.", 404);
        if (!PasswordHasher.Verify(currentPassword, nql.MatKhauHash))
            throw new BusinessException("Mật khẩu hiện tại không đúng.", 400);
        await _nguoiQuanLyDB.UpdatePasswordHashAsync(userId, PasswordHasher.Hash(newPassword), ct);
    }
}
