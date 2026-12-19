using HCMUE.DRL.DAL.Records;

namespace HCMUE.DRL.DAL.Repositories;

public interface ISinhVienDB
{
    Task<SinhVienRecord?> GetByMaSVAsync(string maSV, CancellationToken ct = default);
    Task<List<SinhVienRecord>> GetAllAsync(CancellationToken ct = default);
    Task<List<SinhVienRecord>> GetByLopAsync(string lop, CancellationToken ct = default);
    Task<bool> UpdatePasswordHashAsync(string maSV, string newHash, CancellationToken ct = default);
}

public interface IDotDanhGiaDB
{
    Task<List<DotDanhGiaRecord>> GetAllAsync(CancellationToken ct = default);
    Task<DotDanhGiaRecord?> GetByMaDotAsync(string maDot, CancellationToken ct = default);
    Task<bool> ExistsHocKyNamHocAsync(int hocKy, string namHoc, string? excludeMaDot = null, CancellationToken ct = default);
    Task<int> CountPhieuInDotAsync(string maDot, CancellationToken ct = default);
    Task InsertAsync(DotDanhGiaRecord dot, CancellationToken ct = default);
    Task UpdateAsync(DotDanhGiaRecord dot, CancellationToken ct = default);
    Task UpdateTrangThaiAsync(string maDot, string trangThai, CancellationToken ct = default);
    Task DeleteAsync(string maDot, CancellationToken ct = default);
}

public interface ITieuChiDB
{
    Task<List<TieuChiRecord>> GetAllAsync(bool onlyActive = false, CancellationToken ct = default);
    Task<TieuChiRecord?> GetByMaTCAsync(string maTC, CancellationToken ct = default);
    Task<bool> IsReferencedAsync(string maTC, CancellationToken ct = default);
    Task InsertAsync(TieuChiRecord tc, CancellationToken ct = default);
    Task UpdateAsync(TieuChiRecord tc, CancellationToken ct = default);
    Task DeleteAsync(string maTC, CancellationToken ct = default);
}

public interface IPhieuDanhGiaDB
{
    Task<PhieuDanhGiaRecord?> GetByIdAsync(int maPhieu, CancellationToken ct = default);
    Task<PhieuDanhGiaRecord?> GetBySinhVienAndDotAsync(string maSV, string maDot, CancellationToken ct = default);
    Task<List<PhieuDanhGiaRecord>> GetBySinhVienAsync(string maSV, CancellationToken ct = default);
    Task<List<PhieuDanhGiaRecord>> GetByDotAsync(string maDot, string? khoa = null, string? lop = null, CancellationToken ct = default);
    Task<int> InsertAsync(PhieuDanhGiaRecord phieu, CancellationToken ct = default);
    Task UpdateScoresAndStatusAsync(PhieuDanhGiaRecord phieu, CancellationToken ct = default);
    Task UpdateBienBanAsync(int maPhieu, string duongDan, string tenTep, int dungLuongKB, byte[] data, CancellationToken ct = default);
    Task<FilePayloadRecord?> GetBienBanFileAsync(int maPhieu, CancellationToken ct = default);
}

public interface IChiTietPhieuDanhGiaDB
{
    Task<List<ChiTietPhieuDanhGiaRecord>> GetByPhieuAsync(int maPhieu, CancellationToken ct = default);
    Task<ChiTietPhieuDanhGiaRecord?> GetByPhieuAndTCAsync(int maPhieu, string maTC, CancellationToken ct = default);
    Task UpsertAsync(int maPhieu, string maTC, double diemSVTuCham, double? diemLopDuyet, double? diemCVHTDuyet, string? ghiChu, CancellationToken ct = default);
}

public interface IMinhChungHoatDongDB
{
    Task<List<MinhChungHoatDongRecord>> GetByPhieuAsync(int maPhieu, string? maTC = null, CancellationToken ct = default);
    Task<MinhChungHoatDongRecord?> GetByIdAsync(int maMC, CancellationToken ct = default);
    Task<FilePayloadRecord?> GetFileAsync(int maMC, CancellationToken ct = default);
    Task<int> InsertAsync(MinhChungHoatDongRecord mc, byte[]? fileData, CancellationToken ct = default);
    Task ReplaceFileAsync(int maMC, string tenTep, string duongDan, string dinhDang, int dungLuongKB, byte[] fileData, string? moTaHoatDong, CancellationToken ct = default);
    Task UpdateReviewAsync(int maMC, string trangThaiKiemTra, string? ghiChuKiemTra, CancellationToken ct = default);
    Task DeleteAsync(int maMC, CancellationToken ct = default);
    Task<bool> HasValidEvidenceAsync(int maPhieu, string maTC, CancellationToken ct = default);
}

public interface INguoiQuanLyDB
{
    Task<NguoiQuanLyRecord?> GetByMaNQLAsync(string maNQL, CancellationToken ct = default);
    Task<List<NguoiQuanLyRecord>> GetAllAsync(CancellationToken ct = default);
    Task<bool> UpdatePasswordHashAsync(string maNQL, string newHash, CancellationToken ct = default);
}

public interface ILichSuDuyetPhieuDB
{
    Task<List<LichSuDuyetPhieuRecord>> GetByPhieuAsync(int maPhieu, CancellationToken ct = default);
    Task InsertAsync(LichSuDuyetPhieuRecord ls, CancellationToken ct = default);
}

public interface IDonKhieuNaiDB
{
    Task<List<DonKhieuNaiRecord>> GetBySinhVienAsync(string maSV, CancellationToken ct = default);
    Task<List<DonKhieuNaiRecord>> GetForManagerAsync(string? lopPhuTrach, string? trangThai = null, CancellationToken ct = default);
    Task<DonKhieuNaiRecord?> GetByIdAsync(int maDon, CancellationToken ct = default);
    Task<FilePayloadRecord?> GetFileAsync(int maDon, CancellationToken ct = default);
    Task<int> InsertAsync(DonKhieuNaiRecord don, byte[]? fileData, CancellationToken ct = default);
    Task UpdateResolutionAsync(int maDon, string maNQL, string trangThai, string ketQuaXuLy, DateTime ngayXuLy, CancellationToken ct = default);
}

public interface IThongBaoDB
{
    Task<List<ThongBaoRecord>> GetBySinhVienAsync(string maSV, CancellationToken ct = default);
    Task InsertAsync(ThongBaoRecord tb, CancellationToken ct = default);
    Task MarkReadAsync(int maTB, string maSV, CancellationToken ct = default);
    Task MarkAllReadAsync(string maSV, CancellationToken ct = default);
}
