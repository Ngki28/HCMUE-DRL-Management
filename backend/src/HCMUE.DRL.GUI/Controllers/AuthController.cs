using HCMUE.DRL.BUS.Services;
using HCMUE.DRL.GUI.DTOs;
using HCMUE.DRL.GUI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HCMUE.DRL.GUI.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthBUS _authBUS;
    private readonly DotDanhGiaBUS _dotBUS;
    private readonly JwtSettings _jwt;

    public AuthController(AuthBUS authBUS, DotDanhGiaBUS dotBUS, JwtSettings jwt)
    {
        _authBUS = authBUS;
        _dotBUS = dotBUS;
        _jwt = jwt;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        var user = await _authBUS.DangNhapAsync(req.VaiTro, req.Username, req.Password, ct);
        var token = JwtHelper.GenerateToken(user, _jwt.Secret, _jwt.Issuer, _jwt.Audience);
        return Ok(new LoginResponse
        {
            Token = token,
            UserId = user.UserId,
            HoTen = user.HoTen,
            VaiTro = user.VaiTro,
            Email = user.Email,
            DonVi = user.DonVi,
            Lop = user.Lop,
            LopPhuTrach = user.LopPhuTrach,
            MaSV = user.MaSV
        });
    }

    [HttpGet("banner-info")]
    [AllowAnonymous]
    public async Task<IActionResult> BannerInfo(CancellationToken ct)
    {
        var list = await _dotBUS.LayDanhSachDotAsync(ct);
        var active = list.FirstOrDefault(d => d.TrangThai == "DangMo")
                     ?? list.FirstOrDefault(d => d.TrangThai == "DangPhucKhao")
                     ?? list.FirstOrDefault();
        return Ok(active);
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        return Ok(JwtHelper.ReadUser(User));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        await _authBUS.DoiMatKhauAsync(user.VaiTro, user.UserId, req.CurrentPassword, req.NewPassword, ct);
        return Ok(new { message = "Đổi mật khẩu thành công." });
    }
}
