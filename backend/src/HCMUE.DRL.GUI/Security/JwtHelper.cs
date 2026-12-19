using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HCMUE.DRL.BUS.Models;
using Microsoft.IdentityModel.Tokens;

namespace HCMUE.DRL.GUI.Security;

public static class JwtHelper
{
    public const string ClaimUserId = "uid";
    public const string ClaimRole = ClaimTypes.Role;
    public const string ClaimName = ClaimTypes.Name;
    public const string ClaimEmail = ClaimTypes.Email;
    public const string ClaimDonVi = "donVi";
    public const string ClaimLop = "lop";
    public const string ClaimLopPhuTrach = "lopPhuTrach";
    public const string ClaimMaSV = "maSV";

    public static string GenerateToken(AuthUserInfo user, string secret, string issuer, string audience, int expireHours = 12)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimUserId, user.UserId),
            new(ClaimRole, user.VaiTro),
            new(ClaimName, user.HoTen),
            new(ClaimEmail, user.Email),
            new(ClaimDonVi, user.DonVi),
        };
        if (!string.IsNullOrWhiteSpace(user.Lop))
            claims.Add(new Claim(ClaimLop, user.Lop));
        if (!string.IsNullOrWhiteSpace(user.LopPhuTrach))
            claims.Add(new Claim(ClaimLopPhuTrach, user.LopPhuTrach));
        if (!string.IsNullOrWhiteSpace(user.MaSV))
            claims.Add(new Claim(ClaimMaSV, user.MaSV));

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(expireHours),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static AuthUserInfo ReadUser(ClaimsPrincipal principal) => new()
    {
        UserId = principal.FindFirstValue(ClaimUserId) ?? string.Empty,
        HoTen = principal.FindFirstValue(ClaimName) ?? string.Empty,
        VaiTro = principal.FindFirstValue(ClaimRole) ?? string.Empty,
        Email = principal.FindFirstValue(ClaimEmail) ?? string.Empty,
        DonVi = principal.FindFirstValue(ClaimDonVi) ?? string.Empty,
        Lop = principal.FindFirstValue(ClaimLop),
        LopPhuTrach = principal.FindFirstValue(ClaimLopPhuTrach),
        MaSV = principal.FindFirstValue(ClaimMaSV)
    };
}
