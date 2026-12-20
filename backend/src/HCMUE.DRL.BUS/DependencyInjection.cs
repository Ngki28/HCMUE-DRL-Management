using HCMUE.DRL.BUS.Services;
using HCMUE.DRL.DAL.Database;
using HCMUE.DRL.DAL.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace HCMUE.DRL.BUS;

public static class DependencyInjection
{
    public static IServiceCollection AddDrlServices(this IServiceCollection services, string? rawConnectionString)
    {
        var dbConfig = new DbConfig(rawConnectionString);
        services.AddSingleton(dbConfig);
        services.AddSingleton<DbConnectionFactory>();

        // 9 core *DB classes (Mục 3.4) + auxiliary ThongBaoDB
        services.AddScoped<ISinhVienDB, SinhVienDB>();
        services.AddScoped<IDotDanhGiaDB, DotDanhGiaDB>();
        services.AddScoped<ITieuChiDB, TieuChiDB>();
        services.AddScoped<IPhieuDanhGiaDB, PhieuDanhGiaDB>();
        services.AddScoped<IChiTietPhieuDanhGiaDB, ChiTietPhieuDanhGiaDB>();
        services.AddScoped<IMinhChungHoatDongDB, MinhChungHoatDongDB>();
        services.AddScoped<INguoiQuanLyDB, NguoiQuanLyDB>();
        services.AddScoped<ILichSuDuyetPhieuDB, LichSuDuyetPhieuDB>();
        services.AddScoped<IDonKhieuNaiDB, DonKhieuNaiDB>();
        services.AddScoped<IThongBaoDB, ThongBaoDB>();

        // *BUS layer
        services.AddScoped<AuthBUS>();
        services.AddScoped<SinhVienBUS>();
        services.AddScoped<DotDanhGiaBUS>();
        services.AddScoped<TieuChiBUS>();
        services.AddScoped<ChiTietPhieuDanhGiaBUS>();
        services.AddScoped<PhieuDanhGiaBUS>();
        services.AddScoped<MinhChungHoatDongBUS>();
        services.AddScoped<LichSuDuyetPhieuBUS>();
        services.AddScoped<NguoiQuanLyBUS>();
        services.AddScoped<DonKhieuNaiBUS>();
        services.AddScoped<ThongKeBaoCaoBUS>();
        services.AddScoped<ThongBaoBUS>();

        return services;
    }

    public static void LoadDotEnv(params string[] paths) => DbConfig.LoadDotEnvIfPresent(paths);

    public static async Task<int> InitializeDatabaseAsync(IServiceProvider sp, string sqlPath, CancellationToken ct = default)
    {
        var factory = sp.GetRequiredService<DbConnectionFactory>();
        return await DbInitializer.RunSqlFileAsync(factory, sqlPath, ct);
    }

    public static async Task<int> ResetDatabaseAsync(IServiceProvider sp, string sqlPath, CancellationToken ct = default)
    {
        var factory = sp.GetRequiredService<DbConnectionFactory>();
        return await DbInitializer.ResetAndRunSqlFileAsync(factory, sqlPath, ct);
    }

    public static async Task<bool> TestDatabaseAsync(IServiceProvider sp, CancellationToken ct = default)
    {
        var factory = sp.GetRequiredService<DbConnectionFactory>();
        if (!factory.IsConfigured) return false;
        return await DbInitializer.TestConnectionAsync(factory, ct);
    }
}
