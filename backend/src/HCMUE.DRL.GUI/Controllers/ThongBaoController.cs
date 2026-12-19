using HCMUE.DRL.BUS.Services;
using HCMUE.DRL.GUI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HCMUE.DRL.GUI.Controllers;

[ApiController]
[Route("api/thong-bao")]
[Authorize]
public sealed class ThongBaoController : ControllerBase
{
    private readonly ThongBaoBUS _tbBUS;

    public ThongBaoController(ThongBaoBUS tbBUS) => _tbBUS = tbBUS;

    [HttpGet]
    public async Task<IActionResult> ListMine(CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        if (string.IsNullOrWhiteSpace(user.MaSV))
            return Ok(Array.Empty<object>());
        return Ok(await _tbBUS.LayCuaSinhVienAsync(user.MaSV, ct));
    }

    [HttpPost("{maTB:int}/da-doc")]
    public async Task<IActionResult> MarkRead(int maTB, CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        if (!string.IsNullOrWhiteSpace(user.MaSV))
            await _tbBUS.DanhDauDaDocAsync(maTB, user.MaSV, ct);
        return Ok(new { ok = true });
    }

    [HttpPost("doc-tat-ca")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        var user = JwtHelper.ReadUser(User);
        if (!string.IsNullOrWhiteSpace(user.MaSV))
            await _tbBUS.DanhDauTatCaDaDocAsync(user.MaSV, ct);
        return Ok(new { ok = true });
    }
}
