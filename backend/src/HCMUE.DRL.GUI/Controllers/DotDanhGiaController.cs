using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HCMUE.DRL.GUI.Controllers;

[ApiController]
[Route("api/dot-danh-gia")]
[Authorize]
public sealed class DotDanhGiaController : ControllerBase
{
    private readonly DotDanhGiaBUS _dotBUS;

    public DotDanhGiaController(DotDanhGiaBUS dotBUS) => _dotBUS = dotBUS;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        Ok(await _dotBUS.LayDanhSachDotAsync(ct));

    [HttpGet("{maDot}")]
    public async Task<IActionResult> GetOne(string maDot, CancellationToken ct) =>
        Ok(await _dotBUS.LayChiTietAsync(maDot, ct));

    [HttpPost]
    [Authorize(Roles = "ChuyenVienCTHSSV")]
    public async Task<IActionResult> Create([FromBody] DotDanhGia input, CancellationToken ct) =>
        Ok(await _dotBUS.ThemDotAsync(input, ct));

    [HttpPut("{maDot}")]
    [Authorize(Roles = "ChuyenVienCTHSSV")]
    public async Task<IActionResult> Update(string maDot, [FromBody] DotDanhGia input, CancellationToken ct) =>
        Ok(await _dotBUS.CapNhatDotAsync(maDot, input, ct));

    [HttpPost("{maDot}/mo-dot")]
    [Authorize(Roles = "ChuyenVienCTHSSV")]
    public async Task<IActionResult> Open(string maDot, CancellationToken ct) =>
        Ok(await _dotBUS.MoDotAsync(maDot, ct));

    [HttpPost("{maDot}/khoa-dot")]
    [Authorize(Roles = "ChuyenVienCTHSSV")]
    public async Task<IActionResult> Lock(string maDot, CancellationToken ct) =>
        Ok(await _dotBUS.KhoaDotAsync(maDot, ct));

    [HttpDelete("{maDot}")]
    [Authorize(Roles = "ChuyenVienCTHSSV")]
    public async Task<IActionResult> Delete(string maDot, CancellationToken ct)
    {
        await _dotBUS.XoaDotAsync(maDot, ct);
        return Ok(new { message = $"Đã xóa đợt đánh giá {maDot}." });
    }
}
