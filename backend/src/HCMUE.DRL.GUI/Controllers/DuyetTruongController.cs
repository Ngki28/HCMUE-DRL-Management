using HCMUE.DRL.BUS.Services;
using HCMUE.DRL.GUI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HCMUE.DRL.GUI.Controllers;

[ApiController]
[Route("api/duyet-truong")]
[Authorize(Roles = "ChuyenVienCTHSSV")]
public sealed class DuyetTruongController : ControllerBase
{
    private readonly NguoiQuanLyBUS _nqlBUS;

    public DuyetTruongController(NguoiQuanLyBUS nqlBUS) => _nqlBUS = nqlBUS;

    [HttpGet("tong-hop")]
    public async Task<IActionResult> Summary([FromQuery] string maDot, [FromQuery] string? search = null, CancellationToken ct = default)
    {
        var (faculties, pending, totalFac, approvedCls, totalCls, totalSv, avg) =
            await _nqlBUS.LayTongHopTruongAsync(maDot, search, ct);

        return Ok(new
        {
            totalFaculties = totalFac,
            approvedClasses = approvedCls,
            totalClasses = totalCls,
            totalStudents = totalSv,
            avgScore = avg,
            faculties,
            pendingClasses = pending
        });
    }

    [HttpPost("phe-duyet-cong-bo")]
    public async Task<IActionResult> ApproveAndPublish([FromQuery] string maDot, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        var count = await _nqlBUS.PheDuyetTongHopTruongAsync(user, maDot, ct);
        return Ok(new
        {
            approvedCount = count,
            message = $"Đã phê duyệt cấp Trường cho {count} phiếu và công bố kết quả. Đợt đánh giá chuyển sang trạng thái 'Đang phúc khảo' để sinh viên gửi khiếu nại đến hạn."
        });
    }
}
