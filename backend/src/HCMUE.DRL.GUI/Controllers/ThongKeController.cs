using HCMUE.DRL.BUS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HCMUE.DRL.GUI.Controllers;

[ApiController]
[Route("api/thong-ke")]
[Authorize(Roles = "ChuyenVienCTHSSV")]
public sealed class ThongKeController : ControllerBase
{
    private readonly ThongKeBaoCaoBUS _thongKeBUS;
    private readonly SinhVienBUS _svBUS;

    public ThongKeController(ThongKeBaoCaoBUS thongKeBUS, SinhVienBUS svBUS)
    {
        _thongKeBUS = thongKeBUS;
        _svBUS = svBUS;
    }

    [HttpGet("bo-loc")]
    public async Task<IActionResult> Filters(CancellationToken ct)
    {
        var students = await _svBUS.LayTatCaAsync(ct);
        var faculties = students.Select(s => s.Khoa).Distinct().OrderBy(x => x).ToList();
        var classes = students.Select(s => new { s.Khoa, s.Lop }).Distinct().OrderBy(x => x.Khoa).ThenBy(x => x.Lop).ToList();
        return Ok(new { faculties, classes });
    }

    [HttpGet]
    public async Task<IActionResult> GetStats(
        [FromQuery] string maDot,
        [FromQuery] string? khoa = null,
        [FromQuery] string? lop = null,
        [FromQuery] string? xepLoai = null,
        CancellationToken ct = default)
    {
        return Ok(await _thongKeBUS.LayThongKeAsync(maDot, khoa, lop, xepLoai, ct));
    }

    [HttpGet("xuat-excel")]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] string maDot,
        [FromQuery] string? khoa = null,
        [FromQuery] string? lop = null,
        [FromQuery] string? xepLoai = null,
        CancellationToken ct = default)
    {
        var file = await _thongKeBUS.XuatBaoCaoExcelAsync(maDot, khoa, lop, xepLoai, ct);
        return File(file.Data, file.ContentType, file.FileName);
    }

    [HttpGet("xuat-pdf")]
    public async Task<IActionResult> ExportPdf(
        [FromQuery] string maDot,
        [FromQuery] string? khoa = null,
        [FromQuery] string? lop = null,
        [FromQuery] string? xepLoai = null,
        CancellationToken ct = default)
    {
        var file = await _thongKeBUS.XuatBaoCaoPdfAsync(maDot, khoa, lop, xepLoai, ct);
        return File(file.Data, file.ContentType, file.FileName);
    }
}
