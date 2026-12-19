namespace HCMUE.DRL.BUS.Models;

// ============================================================================
// 9 lớp thực thể mức thiết kế bám sát N7_PTTKHDT.docx Mục 3.4 (Bảng 3.21–3.29)
// ============================================================================

public sealed class SinhVien
{
    public string MaSV { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string Lop { get; set; } = string.Empty;
    public string Khoa { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public bool TrangThai { get; set; } = true;
}

public sealed class DotDanhGia
{
    public string MaDot { get; set; } = string.Empty;
    public string TenDot { get; set; } = string.Empty;
    public int HocKy { get; set; }
    public string NamHoc { get; set; } = string.Empty;
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public DateTime HanKhieuNai { get; set; }
    public string TrangThai { get; set; } = "ChuaMo";
    public int SoPhieu { get; set; }

    public bool KiemTraConHanNop(DateTime thoiDiem) =>
        string.Equals(TrangThai, "DangMo", StringComparison.Ordinal) &&
        thoiDiem >= NgayBatDau && thoiDiem <= NgayKetThuc;

    public bool KiemTraConHanKhieuNai(DateTime thoiDiem) =>
        thoiDiem <= HanKhieuNai;
}

public sealed class TieuChi
{
    public string MaTC { get; set; } = string.Empty;
    public string? MaTCCha { get; set; }
    public string MaHienThi { get; set; } = string.Empty;
    public string TenTC { get; set; } = string.Empty;
    public string? NoiDung { get; set; }
    public string LoaiTieuChi { get; set; } = "TieuChiCon";
    public double DiemToiThieu { get; set; }
    public double DiemToiDa { get; set; }
    public bool YeuCauMinhChung { get; set; }
    public bool TrangThai { get; set; } = true;

    public bool KiemTraDiemNamTrongKhung(double diem) =>
        diem >= DiemToiThieu && diem <= DiemToiDa;
}

public sealed class ChiTietPhieuDanhGia
{
    public int MaChiTiet { get; set; }
    public int MaPhieu { get; set; }
    public string MaTC { get; set; } = string.Empty;
    public string? MaTCCha { get; set; }
    public string MaHienThi { get; set; } = string.Empty;
    public string TenTC { get; set; } = string.Empty;
    public string LoaiTieuChi { get; set; } = "TieuChiCon";
    public double DiemToiThieu { get; set; }
    public double DiemToiDa { get; set; }
    public bool YeuCauMinhChung { get; set; }
    public double DiemSVTuCham { get; set; }
    public double? DiemLopDuyet { get; set; }
    public double? DiemCVHTDuyet { get; set; }
    public string? GhiChu { get; set; }
    public int SoMinhChung { get; set; }
    public int SoMinhChungHopLe { get; set; }

    public double LayDiemHieuLuc() => DiemCVHTDuyet ?? DiemLopDuyet ?? DiemSVTuCham;
}

public sealed class MinhChungHoatDong
{
    public int MaMC { get; set; }
    public int MaPhieu { get; set; }
    public string MaTC { get; set; } = string.Empty;
    public string? MaHienThi { get; set; }
    public string? TenTC { get; set; }
    public string? MoTaHoatDong { get; set; }
    public string TenTep { get; set; } = string.Empty;
    public string DuongDan { get; set; } = string.Empty;
    public string DinhDang { get; set; } = string.Empty;
    public int DungLuongKB { get; set; }
    public DateTime NgayTaiLen { get; set; }
    public string TrangThaiKiemTra { get; set; } = "ChoKiemTra";
    public string? GhiChuKiemTra { get; set; }
    public bool CoDuLieuTep { get; set; }
}

public sealed class NguoiQuanLy
{
    public string MaNQL { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public string DonVi { get; set; } = string.Empty;
    public string? LopPhuTrach { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? MaSV { get; set; }
    public bool TrangThai { get; set; } = true;
}

public sealed class LichSuDuyetPhieu
{
    public int MaLichSuDuyet { get; set; }
    public int MaPhieu { get; set; }
    public string MaNQL { get; set; } = string.Empty;
    public string? TenNQL { get; set; }
    public string CapDuyet { get; set; } = string.Empty;
    public DateTime ThoiGianDuyet { get; set; }
    public string TrangThaiDuyet { get; set; } = string.Empty;
    public string? GhiChu { get; set; }
}

public sealed class PhieuDanhGia
{
    public int MaPhieu { get; set; }
    public string MaSV { get; set; } = string.Empty;
    public string? HoTenSV { get; set; }
    public string? Lop { get; set; }
    public string? Khoa { get; set; }
    public string MaDot { get; set; } = string.Empty;
    public string? TenDot { get; set; }
    public string? TrangThaiDot { get; set; }
    public DateTime? NgayBatDau { get; set; }
    public DateTime? NgayKetThuc { get; set; }
    public DateTime? HanKhieuNai { get; set; }
    public DateTime? NgayNop { get; set; }
    public double DiemSVTuCham { get; set; }
    public double? DiemLopDuyet { get; set; }
    public double? DiemCVHTDuyet { get; set; }
    public double? DiemTruongDuyet { get; set; }
    public double TongDiem { get; set; }
    public string? XepLoai { get; set; }
    public string TrangThai { get; set; } = "Nhap";
    public string? DuongDanBienBan { get; set; }
    public string? BienBanTenTep { get; set; }
    public int? BienBanDungLuongKB { get; set; }
    public bool CoDuLieuBienBan { get; set; }
    public bool CoTheChinhSuaSV { get; set; }
    public string? LyDoKhoaSV { get; set; }
    public List<ChiTietPhieuDanhGia> ChiTiet { get; set; } = new();
    public List<MinhChungHoatDong> MinhChung { get; set; } = new();
    public List<LichSuDuyetPhieu> LichSuDuyet { get; set; } = new();
}

public sealed class DonKhieuNai
{
    public int MaDon { get; set; }
    public string MaSV { get; set; } = string.Empty;
    public string? HoTenSV { get; set; }
    public string? Lop { get; set; }
    public int MaPhieu { get; set; }
    public string? MaDot { get; set; }
    public string? TenDot { get; set; }
    public string? MaTC { get; set; }
    public string? MaHienThiTC { get; set; }
    public string? TenTC { get; set; }
    public double? DiemToiDaTC { get; set; }
    public double? DiemToiThieuTC { get; set; }
    public double? DiemHienTaiTC { get; set; }
    public double? TongDiemHienTai { get; set; }
    public string? MaNQL { get; set; }
    public string? TenNQL { get; set; }
    public string? VaiTroNQL { get; set; }
    public string NoiDungKhieuNai { get; set; } = string.Empty;
    public string? MinhChungBoSung { get; set; }
    public string? MinhChungTenTep { get; set; }
    public string? MinhChungDinhDang { get; set; }
    public int? MinhChungDungLuongKB { get; set; }
    public bool CoDuLieuMinhChung { get; set; }
    public DateTime NgayGui { get; set; }
    public string TrangThai { get; set; } = "ChoXuLy";
    public string? KetQuaXuLy { get; set; }
    public DateTime? NgayXuLy { get; set; }
}

// ============================================================================
// ViewModels / Projections for Auth, Class management, School Approval, Reports
// ============================================================================

public sealed class AuthUserInfo
{
    public string UserId { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DonVi { get; set; } = string.Empty;
    public string? Lop { get; set; }
    public string? LopPhuTrach { get; set; }
    public string? MaSV { get; set; }
}

public sealed class ClassSheetRow
{
    public string MaSV { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string Lop { get; set; } = string.Empty;
    public string Khoa { get; set; } = string.Empty;
    public int? MaPhieu { get; set; }
    public DateTime? NgayNop { get; set; }
    public double? DiemSVTuCham { get; set; }
    public double? DiemLopDuyet { get; set; }
    public double? DiemCVHTDuyet { get; set; }
    public double? TongDiem { get; set; }
    public string? XepLoai { get; set; }
    public string? TrangThaiPhieu { get; set; }
    public int SoMinhChung { get; set; }
    public int SoMinhChungCho { get; set; }
    public int SoMinhChungKhongHopLe { get; set; }
    public string? DuongDanBienBan { get; set; }
    public string? BienBanTenTep { get; set; }
    public bool CoDuLieuBienBan { get; set; }
}

public sealed class SchoolSummaryRow
{
    public string Khoa { get; set; } = string.Empty;
    public int TongLop { get; set; }
    public int LopDaDuyetCVHT { get; set; }
    public int LopDaDuyetTruong { get; set; }
    public int TongSV { get; set; }
    public int SoPhieuDaDuyet { get; set; }
    public double DiemTB { get; set; }
    public double TyLeKhaXS { get; set; }
    public string TrangThaiCapTruong { get; set; } = string.Empty;
}

public sealed class PendingClassRow
{
    public string Khoa { get; set; } = string.Empty;
    public string Lop { get; set; } = string.Empty;
    public int TongSV { get; set; }
    public int DaNop { get; set; }
    public int DaDuyetLop { get; set; }
    public int DaDuyetCVHT { get; set; }
    public string TrangThai { get; set; } = string.Empty;
}

public sealed class RankDistributionRow
{
    public string XepLoai { get; set; } = string.Empty;
    public string ThangDiem { get; set; } = string.Empty;
    public int SoSV { get; set; }
    public double TyLe { get; set; }
}

public sealed class FacultyReportRow
{
    public string Khoa { get; set; } = string.Empty;
    public int TongSV { get; set; }
    public int XuatSac { get; set; }
    public int Tot { get; set; }
    public int Kha { get; set; }
    public int TbYeuKem { get; set; }
    public double DiemTB { get; set; }
}

public sealed class ThongKeBaoCaoResult
{
    public int TongSV { get; set; }
    public double DiemTB { get; set; }
    public List<RankDistributionRow> PhanBoXepLoai { get; set; } = new();
    public List<FacultyReportRow> TheoKhoa { get; set; } = new();
}

public sealed class ThongBaoItem
{
    public int MaTB { get; set; }
    public string MaSV { get; set; } = string.Empty;
    public string? MaDot { get; set; }
    public string? MaNQL { get; set; }
    public string? TenNguoiGui { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public DateTime NgayTao { get; set; }
    public bool DaDoc { get; set; }
}

public sealed class FileDownloadDto
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public byte[] Data { get; set; } = Array.Empty<byte>();
}

public sealed class ScoreItemInput
{
    public string MaTC { get; set; } = string.Empty;
    public double Diem { get; set; }
    public string? GhiChu { get; set; }
}
