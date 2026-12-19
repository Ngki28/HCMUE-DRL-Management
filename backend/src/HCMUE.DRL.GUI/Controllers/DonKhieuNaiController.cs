using HCMUE.DRL.BUS.Services;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.GUI.DTOs;
using HCMUE.DRL.GUI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HCMUE.DRL.GUI.Controllers;

[ApiController]
[Route("api/don-khieu-nai")]
[Authorize]
public sealed class DonKhieuNaiController : ControllerBase
{
    private readonly DonKhieuNaiBUS _donBUS;

    public DonKhieuNaiController(DonKhieuNaiBUS donBUS) => _donBUS = donBUS;

    private string RequireLinkedMaSV()
    {
        var user = JwtHelper.ReadUser(User);
        if (string.IsNullOrWhiteSpace(user.MaSV))
            throw new BusinessException("Tài khoản chưa liên kết với Mã số sinh viên.", 403);
        return user.MaSV;
    }

    [HttpGet("ca-nhan")]
    [Authorize(Roles = "SinhVien,CanSuLop")]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var maSV = RequireLinkedMaSV();
        return Ok(await _donBUS.LayDonCuaSinhVienAsync(maSV, ct));
    }

    [HttpPost]
    [Authorize(Roles = "SinhVien,CanSuLop")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Create(
        [FromForm] int maPhieu,
        [FromForm] string? maTC,
        [FromForm] string noiDungKhieuNai,
        [FromForm] IFormFile? file,
        CancellationToken ct)
    {
        var maSV = RequireLinkedMaSV();
        byte[]? data = null;
        string? name = null;
        if (file is not null && file.Length > 0)
        {
            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms, ct);
            data = ms.ToArray();
            name = file.FileName;
        }
        return Ok(await _donBUS.TaoDonKhieuNaiAsync(maSV, maPhieu, maTC, noiDungKhieuNai, name, data, null, ct));
    }

    [HttpGet("quan-ly")]
    [Authorize(Roles = "CoVanHocTap,ChuyenVienCTHSSV")]
    public async Task<IActionResult> ListForManager([FromQuery] string? trangThai = null, CancellationToken ct = default)
    {
        var user = JwtHelper.ReadUser(User);
        return Ok(await _donBUS.LayDanhSachChoQuanLyAsync(user, trangThai, ct));
    }

    [HttpPost("{maDon:int}/xu-ly")]
    [Authorize(Roles = "CoVanHocTap,ChuyenVienCTHSSV")]
    public async Task<IActionResult> Resolve(int maDon, [FromBody] ResolveAppealRequest req, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        return Ok(await _donBUS.XuLyPhucKhaoAsync(user, maDon, req.ChapNhan, req.KetQuaXuLy, req.DiemMoi, null, ct));
    }

    [HttpGet("{maDon:int}/file")]
    public async Task<IActionResult> DownloadFile(int maDon, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        var file = await _donBUS.TaiMinhChungBoSungAsync(user, maDon, ct);
        Response.Headers.ContentDisposition = $"inline; filename=\"{file.FileName}\"";
        return File(file.Data, file.ContentType);
    }
}
