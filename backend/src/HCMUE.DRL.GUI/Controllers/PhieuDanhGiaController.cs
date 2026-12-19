using HCMUE.DRL.BUS.Services;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.GUI.DTOs;
using HCMUE.DRL.GUI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HCMUE.DRL.GUI.Controllers;

[ApiController]
[Route("api/phieu-danh-gia")]
[Authorize]
public sealed class PhieuDanhGiaController : ControllerBase
{
    private readonly PhieuDanhGiaBUS _phieuBUS;
    private readonly NguoiQuanLyBUS _nqlBUS;

    public PhieuDanhGiaController(PhieuDanhGiaBUS phieuBUS, NguoiQuanLyBUS nqlBUS)
    {
        _phieuBUS = phieuBUS;
        _nqlBUS = nqlBUS;
    }

    private string RequireLinkedMaSV()
    {
        var user = JwtHelper.ReadUser(User);
        if (string.IsNullOrWhiteSpace(user.MaSV))
            throw new BusinessException("Tài khoản này chưa liên kết với Mã số sinh viên để mở Phiếu cá nhân.", 403);
        return user.MaSV;
    }

    [HttpGet("ca-nhan")]
    [Authorize(Roles = "SinhVien,CanSuLop")]
    public async Task<IActionResult> GetMySheet([FromQuery] string maDot, CancellationToken ct)
    {
        var maSV = RequireLinkedMaSV();
        return Ok(await _phieuBUS.LayHoacKhoiTaoPhieuSVAsync(maSV, maDot, null, ct));
    }

    [HttpGet("lich-su-ca-nhan")]
    [Authorize(Roles = "SinhVien,CanSuLop")]
    public async Task<IActionResult> GetMyHistory(CancellationToken ct)
    {
        var maSV = RequireLinkedMaSV();
        return Ok(await _phieuBUS.LayLichSuPhieuSVAsync(maSV, ct));
    }

    [HttpPost("ca-nhan/luu")]
    [Authorize(Roles = "SinhVien,CanSuLop")]
    public async Task<IActionResult> SaveMySheet([FromBody] SaveScoresRequest req, CancellationToken ct)
    {
        var maSV = RequireLinkedMaSV();
        var result = await _phieuBUS.LuuTuDanhGiaSVAsync(maSV, req.MaDot, req.Items, req.Submit, null, ct);
        return Ok(result);
    }

    [HttpGet("{maPhieu:int}")]
    public async Task<IActionResult> GetById(int maPhieu, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        var phieu = await _phieuBUS.LayChiTietPhieuAsync(maPhieu, null, ct);

        if (user.VaiTro != "ChuyenVienCTHSSV")
        {
            var isOwner = !string.IsNullOrWhiteSpace(user.MaSV) && string.Equals(user.MaSV, phieu.MaSV, StringComparison.OrdinalIgnoreCase);
            var isClassManager = user.VaiTro is "CanSuLop" or "CoVanHocTap" &&
                                 string.Equals(user.LopPhuTrach, phieu.Lop, StringComparison.OrdinalIgnoreCase);
            if (!isOwner && !isClassManager)
                throw new BusinessException("Bạn không có quyền xem phiếu đánh giá này.", 403);
        }
        return Ok(phieu);
    }

    [HttpPut("{maPhieu:int}/diem-duyet")]
    [Authorize(Roles = "CanSuLop,CoVanHocTap,ChuyenVienCTHSSV")]
    public async Task<IActionResult> UpdateApprovalScores(int maPhieu, [FromBody] UpdateApprovalScoresRequest req, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        return Ok(await _phieuBUS.CapNhatDiemCapDuyetAsync(maPhieu, user.VaiTro, user.LopPhuTrach, req.Items, ct));
    }

    [HttpGet("{maPhieu:int}/bien-ban")]
    public async Task<IActionResult> DownloadBienBan(int maPhieu, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        var file = await _nqlBUS.TaiBienBanAsync(user, maPhieu, ct);
        Response.Headers.ContentDisposition = $"inline; filename=\"{file.FileName}\"";
        return File(file.Data, file.ContentType);
    }
}
