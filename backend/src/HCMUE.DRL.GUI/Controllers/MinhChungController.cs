using HCMUE.DRL.BUS.Services;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.GUI.DTOs;
using HCMUE.DRL.GUI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HCMUE.DRL.GUI.Controllers;

[ApiController]
[Route("api/minh-chung")]
[Authorize]
public sealed class MinhChungController : ControllerBase
{
    private readonly MinhChungHoatDongBUS _mcBUS;

    public MinhChungController(MinhChungHoatDongBUS mcBUS) => _mcBUS = mcBUS;

    private string RequireLinkedMaSV()
    {
        var user = JwtHelper.ReadUser(User);
        if (string.IsNullOrWhiteSpace(user.MaSV))
            throw new BusinessException("Tài khoản chưa liên kết với Mã số sinh viên.", 403);
        return user.MaSV;
    }

    [HttpGet("phieu/{maPhieu:int}")]
    public async Task<IActionResult> ListBySheet(int maPhieu, [FromQuery] string? maTC = null, CancellationToken ct = default)
    {
        var user = JwtHelper.ReadUser(User);
        return Ok(await _mcBUS.LayDanhSachAsync(user, maPhieu, maTC, ct));
    }

    [HttpPost("phieu/{maPhieu:int}")]
    [Authorize(Roles = "SinhVien,CanSuLop")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        int maPhieu,
        [FromForm] string maTC,
        [FromForm] string? moTaHoatDong,
        [FromForm] IFormFile file,
        CancellationToken ct)
    {
        var maSV = RequireLinkedMaSV();
        if (file is null || file.Length == 0)
            throw new BusinessException("Vui lòng chọn tệp minh chứng để tải lên.");

        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var created = await _mcBUS.ThemMinhChungAsync(maSV, maPhieu, maTC, moTaHoatDong, file.FileName, ms.ToArray(), null, ct);
        return Ok(created);
    }

    [HttpPut("{maMC:int}/thay-the")]
    [Authorize(Roles = "SinhVien,CanSuLop")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Replace(
        int maMC,
        [FromForm] string? moTaHoatDong,
        [FromForm] IFormFile file,
        CancellationToken ct)
    {
        var maSV = RequireLinkedMaSV();
        if (file is null || file.Length == 0)
            throw new BusinessException("Vui lòng chọn tệp mới để thay thế.");

        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var updated = await _mcBUS.ThayTheMinhChungAsync(maSV, maMC, moTaHoatDong, file.FileName, ms.ToArray(), null, ct);
        return Ok(updated);
    }

    [HttpDelete("{maMC:int}")]
    [Authorize(Roles = "SinhVien,CanSuLop")]
    public async Task<IActionResult> Delete(int maMC, CancellationToken ct)
    {
        var maSV = RequireLinkedMaSV();
        await _mcBUS.XoaMinhChungAsync(maSV, maMC, null, ct);
        return Ok(new { message = "Đã xóa minh chứng thành công." });
    }

    [HttpPut("{maMC:int}/kiem-tra")]
    [Authorize(Roles = "CanSuLop,CoVanHocTap,ChuyenVienCTHSSV")]
    public async Task<IActionResult> Review(int maMC, [FromBody] ReviewEvidenceRequest req, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        return Ok(await _mcBUS.KiemTraMinhChungAsync(user.VaiTro, user.LopPhuTrach, maMC, req.TrangThaiKiemTra, req.GhiChuKiemTra, ct));
    }

    [HttpGet("{maMC:int}/file")]
    public async Task<IActionResult> GetFile(int maMC, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        var file = await _mcBUS.TaiTepMinhChungAsync(user, maMC, ct);
        HeaderHelper.SetInlineFileDisposition(Response, file.FileName);
        return File(file.Data, file.ContentType);
    }
}
