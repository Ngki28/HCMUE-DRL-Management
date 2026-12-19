using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HCMUE.DRL.GUI.Controllers;

[ApiController]
[Route("api/tieu-chi")]
[Authorize]
public sealed class TieuChiController : ControllerBase
{
    private readonly TieuChiBUS _tieuChiBUS;

    public TieuChiController(TieuChiBUS tieuChiBUS) => _tieuChiBUS = tieuChiBUS;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool onlyActive = false, CancellationToken ct = default) =>
        Ok(await _tieuChiBUS.LayCayTieuChiAsync(onlyActive, ct));

    [HttpPost]
    [Authorize(Roles = "ChuyenVienCTHSSV")]
    public async Task<IActionResult> Create([FromBody] TieuChi input, CancellationToken ct) =>
        Ok(await _tieuChiBUS.ThemTieuChiAsync(input, ct));

    [HttpPut("{maTC}")]
    [Authorize(Roles = "ChuyenVienCTHSSV")]
    public async Task<IActionResult> Update(string maTC, [FromBody] TieuChi input, CancellationToken ct) =>
        Ok(await _tieuChiBUS.CapNhatTieuChiAsync(maTC, input, ct));

    [HttpDelete("{maTC}")]
    [Authorize(Roles = "ChuyenVienCTHSSV")]
    public async Task<IActionResult> Delete(string maTC, CancellationToken ct)
    {
        await _tieuChiBUS.XoaTieuChiAsync(maTC, ct);
        return Ok(new { message = $"Đã xóa tiêu chí {maTC}." });
    }
}
