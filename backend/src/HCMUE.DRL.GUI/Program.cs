using System.Security.Cryptography;
using System.Text;
using HCMUE.DRL.BUS;
using HCMUE.DRL.GUI.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

// Load .env from repo root or current working directory if present (never overwrites existing env vars)
var cwd = Directory.GetCurrentDirectory();
DependencyInjection.LoadDotEnv(
    Path.Combine(cwd, ".env"),
    Path.Combine(cwd, "..", ".env"),
    Path.Combine(cwd, "..", "..", ".env"),
    Path.Combine(cwd, "..", "..", "..", ".env"));

var builder = WebApplication.CreateBuilder(args);

var portEnv = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(portEnv) && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{portEnv.Trim()}");
}

var connectionString =
    Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? string.Empty;

var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");
if (string.IsNullOrWhiteSpace(jwtSecret) || jwtSecret.Length < 32)
{
    jwtSecret = builder.Configuration["Jwt:Secret"];
}
if (string.IsNullOrWhiteSpace(jwtSecret) || jwtSecret.Length < 32)
{
    // Ephemeral dev key only when JWT_SECRET is not configured in env/settings
    jwtSecret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
}

var jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER") ?? builder.Configuration["Jwt:Issuer"] ?? "HCMUE.DRL.API";
var jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? builder.Configuration["Jwt:Audience"] ?? "HCMUE.DRL.Web";

builder.Services.AddSingleton(new JwtSettings(jwtSecret, jwtIssuer, jwtAudience));
builder.Services.AddDrlServices(connectionString);

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

var corsRaw = Environment.GetEnvironmentVariable("CORS_ORIGINS") ?? "http://localhost:5173,http://127.0.0.1:5173";
var corsOrigins = corsRaw
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Select(o => o.TrimEnd('/'))
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.SetIsOriginAllowed(origin => IsOriginAllowed(origin, corsOrigins))
              .AllowAnyHeader()
              .AllowAnyMethod()
              .WithExposedHeaders("Content-Disposition");
    });
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2)
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// CLI support: dotnet run --project src/HCMUE.DRL.GUI -- --init-db|--reset-db [path-to-sql]
var isResetDb = args.Contains("--reset-db", StringComparer.OrdinalIgnoreCase);
var isInitDb = args.Contains("--init-db", StringComparer.OrdinalIgnoreCase);
if (isResetDb || isInitDb)
{
    var flag = isResetDb ? "--reset-db" : "--init-db";
    var idx = Array.FindIndex(args, a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));
    var sqlPath = (idx >= 0 && idx + 1 < args.Length && !args[idx + 1].StartsWith("--"))
        ? args[idx + 1]
        : FindDefaultSqlPath();

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        Console.Error.WriteLine("[ERROR] Chưa cấu hình DATABASE_URL. Hãy sao chép .env.example thành .env và điền chuỗi kết nối Neon PostgreSQL.");
        Environment.ExitCode = 1;
        return;
    }

    Console.WriteLine($"[INFO] Đang {(isResetDb ? "RESET & " : "")}chạy tệp khởi tạo CSDL: {sqlPath}");
    using var scope = app.Services.CreateScope();
    if (isResetDb)
        await DependencyInjection.ResetDatabaseAsync(scope.ServiceProvider, sqlPath);
    else
        await DependencyInjection.InitializeDatabaseAsync(scope.ServiceProvider, sqlPath);
    Console.WriteLine("[OK] Đã khởi tạo 9 bảng chuẩn hóa, bảng ThongBao, 68 tiêu chí chính thức HCMUE, RBTV, chỉ mục và dữ liệu mẫu thành công!");
    return;
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/api/health", async (IServiceProvider sp) =>
{
    var dbConfigured = !string.IsNullOrWhiteSpace(connectionString);
    var dbOk = false;
    if (dbConfigured)
    {
        try { dbOk = await DependencyInjection.TestDatabaseAsync(sp); }
        catch { dbOk = false; }
    }
    return Results.Ok(new { status = "ok", dbConfigured, dbConnected = dbOk, serverTime = DateTime.Now });
});

app.Run();

static string FindDefaultSqlPath()
{
    var candidates = new[]
    {
        Path.Combine(Directory.GetCurrentDirectory(), "database", "QL_DiemRenLuyen_HCMUE_PostgreSQL.sql"),
        Path.Combine(Directory.GetCurrentDirectory(), "..", "database", "QL_DiemRenLuyen_HCMUE_PostgreSQL.sql"),
        Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "database", "QL_DiemRenLuyen_HCMUE_PostgreSQL.sql"),
        Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "database", "QL_DiemRenLuyen_HCMUE_PostgreSQL.sql"),
    };
    return candidates.FirstOrDefault(File.Exists) ?? candidates[0];
}

static bool IsOriginAllowed(string origin, string[] patterns)
{
    if (string.IsNullOrWhiteSpace(origin)) return false;
    var normalized = origin.Trim().TrimEnd('/');
    foreach (var pattern in patterns)
    {
        if (string.Equals(pattern, "*", StringComparison.Ordinal))
            return true;
        if (string.Equals(normalized, pattern, StringComparison.OrdinalIgnoreCase))
            return true;
        if (pattern.StartsWith("https://*.", StringComparison.OrdinalIgnoreCase) ||
            pattern.StartsWith("http://*.", StringComparison.OrdinalIgnoreCase))
        {
            var schemeEnd = pattern.IndexOf("://", StringComparison.Ordinal);
            var expectedScheme = pattern[..schemeEnd];
            var suffix = pattern[(schemeEnd + 4)..]; // keeps leading '.'
            if (Uri.TryCreate(normalized, UriKind.Absolute, out var uri) &&
                string.Equals(uri.Scheme, expectedScheme, StringComparison.OrdinalIgnoreCase) &&
                uri.Host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
    }
    return false;
}

public sealed record JwtSettings(string Secret, string Issuer, string Audience);
