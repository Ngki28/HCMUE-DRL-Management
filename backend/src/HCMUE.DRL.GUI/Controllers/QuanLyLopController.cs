using HCMUE.DRL.BUS.Services;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.GUI.DTOs;
using HCMUE.DRL.GUI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HCMUE.DRL.GUI.Controllers;

[ApiController]
[Route("api/quan-ly-lop")]
[Authorize(Roles = "CanSuLop,CoVanHocTap,ChuyenVienCTHSSV")]
public sealed class QuanLyLopController : ControllerBase
{
    private readonly NguoiQuanLyBUS _nqlBUS;
    private readonly ThongKeBaoCaoBUS _thongKeBUS;

    public QuanLyLopController(NguoiQuanLyBUS nqlBUS, ThongKeBaoCaoBUS thongKeBUS)
    {
        _nqlBUS = nqlBUS;
        _thongKeBUS = thongKeBUS;
    }

    private string ResolveTargetClass(string? lopQuery)
    {
        var user = JwtHelper.ReadUser(User);
        if (user.VaiTro is "CanSuLop" or "CoVanHocTap")
        {
            if (string.IsNullOrWhiteSpace(user.LopPhuTrach))
                throw new BusinessException("Tài khoản chưa được phân công lớp phụ trách.");
            return user.LopPhuTrach;
        }
        if (string.IsNullOrWhiteSpace(lopQuery))
            throw new BusinessException("Vui lòng chỉ định mã lớp.");
        return lopQuery.Trim();
    }

    [HttpGet("phieu")]
    public async Task<IActionResult> ListClassSheets(
        [FromQuery] string maDot,
        [FromQuery] string? lop = null,
        [FromQuery] string? search = null,
        [FromQuery] string? trangThai = null,
        CancellationToken ct = default)
    {
        var targetLop = ResolveTargetClass(lop);
        return Ok(await _nqlBUS.LayDanhSachPhieuLopAsync(targetLop, maDot, search, trangThai, ct));
    }

    [HttpPost("nhac-chua-nop")]
    [Authorize(Roles = "CanSuLop,CoVanHocTap")]
    public async Task<IActionResult> RemindUnsubmitted([FromBody] RemindClassRequest req, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        var sent = await _nqlBUS.NhacNhoSinhVienChuaNopAsync(user, req.MaDot, req.NoiDung, ct);
        return Ok(new
        {
            count = sent,
            message = sent > 0
                ? $"Đã gửi thông báo nhắc nhở đến {sent} sinh viên chưa nộp phiếu."
                : "Tất cả sinh viên trong lớp đã nộp phiếu!"
        });
    }

    [HttpPost("gui-phan-hoi")]
    [Authorize(Roles = "CanSuLop,CoVanHocTap")]
    public async Task<IActionResult> SendFeedback([FromBody] FeedbackStudentRequest req, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        await _nqlBUS.GuiPhanHoiSinhVienAsync(user, req.MaSV, req.MaDot, req.NoiDung, ct);
        return Ok(new { message = $"Đã gửi phản hồi đến sinh viên {req.MaSV}." });
    }

    [HttpPost("bien-ban")]
    [Authorize(Roles = "CanSuLop,CoVanHocTap")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadBienBan([FromForm] string maDot, [FromForm] IFormFile file, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        if (file is null || file.Length == 0)
            throw new BusinessException("Vui lòng chọn tệp PDF biên bản họp lớp.");
        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        await _nqlBUS.UploadBienBanLopAsync(user, maDot, file.FileName, ms.ToArray(), ct);
        return Ok(new { message = $"Đã đính kèm biên bản họp lớp '{file.FileName}' cho đợt {maDot}." });
    }

    [HttpPost("duyet-cap-lop")]
    [Authorize(Roles = "CanSuLop")]
    public async Task<IActionResult> ApproveClass([FromBody] ClassActionRequest req, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        await _nqlBUS.DuyetCapLopAsync(user, req.MaDot, req.MaPhieuIds, req.GhiChu, null, null, ct);
        return Ok(new { message = "Đã duyệt điểm cấp lớp thành công và lưu vết LichSuDuyetPhieu." });
    }

    [HttpPost("duyet-cap-cvht")]
    [Authorize(Roles = "CoVanHocTap")]
    public async Task<IActionResult> ApproveCvht([FromBody] ClassActionRequest req, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        await _nqlBUS.DuyetCapCVHTAsync(user, req.MaDot, req.MaPhieuIds, req.GhiChu, ct);
        return Ok(new { message = "Đã xác nhận duyệt bảng điểm lớp cấp Cố vấn học tập." });
    }

    [HttpPost("yeu-cau-chinh-sua")]
    [Authorize(Roles = "CoVanHocTap")]
    public async Task<IActionResult> RequestRevision([FromBody] ClassActionRequest req, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        await _nqlBUS.YeuCauChinhSuaAsync(user, req.MaDot, req.MaPhieuIds, req.GhiChu ?? string.Empty, ct);
        return Ok(new { message = "Đã trả hồ sơ yêu cầu Ban cán sự lớp chỉnh sửa." });
    }

    [HttpGet("xuat-excel")]
    public async Task<IActionResult> ExportClassExcel([FromQuery] string maDot, [FromQuery] string? lop = null, CancellationToken ct = default)
    {
        var targetLop = ResolveTargetClass(lop);
        var file = await _thongKeBUS.XuatBangDiemLopExcelAsync(targetLop, maDot, ct);
        return File(file.Data, file.ContentType, file.FileName);
    }
}
