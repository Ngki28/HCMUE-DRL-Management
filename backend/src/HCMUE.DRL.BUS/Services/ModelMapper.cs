using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.DAL.Records;

namespace HCMUE.DRL.BUS.Services;

internal static class ModelMapper
{
    public static SinhVien ToModel(SinhVienRecord r) => new()
    {
        MaSV = r.MaSV, HoTen = r.HoTen, Lop = r.Lop, Khoa = r.Khoa,
        Email = r.Email, SoDienThoai = r.SoDienThoai, TrangThai = r.TrangThai
    };

    public static DotDanhGia ToModel(DotDanhGiaRecord r) => new()
    {
        MaDot = r.MaDot, TenDot = r.TenDot, HocKy = r.HocKy, NamHoc = r.NamHoc,
        NgayBatDau = r.NgayBatDau, NgayKetThuc = r.NgayKetThuc,
        HanKhieuNai = r.HanKhieuNai, TrangThai = r.TrangThai, SoPhieu = r.SoPhieu
    };

    public static TieuChi ToModel(TieuChiRecord r) => new()
    {
        MaTC = r.MaTC, MaTCCha = r.MaTCCha, MaHienThi = r.MaHienThi,
        TenTC = r.TenTC, NoiDung = r.NoiDung, LoaiTieuChi = r.LoaiTieuChi,
        DiemToiThieu = r.DiemToiThieu, DiemToiDa = r.DiemToiDa,
        YeuCauMinhChung = r.YeuCauMinhChung, TrangThai = r.TrangThai
    };

    public static ChiTietPhieuDanhGia ToModel(ChiTietPhieuDanhGiaRecord r) => new()
    {
        MaChiTiet = r.MaChiTiet, MaPhieu = r.MaPhieu, MaTC = r.MaTC, MaTCCha = r.MaTCCha,
        MaHienThi = r.MaHienThi, TenTC = r.TenTC, LoaiTieuChi = r.LoaiTieuChi,
        DiemToiThieu = r.DiemToiThieu, DiemToiDa = r.DiemToiDa,
        YeuCauMinhChung = r.YeuCauMinhChung,
        DiemSVTuCham = r.DiemSVTuCham, DiemLopDuyet = r.DiemLopDuyet, DiemCVHTDuyet = r.DiemCVHTDuyet,
        GhiChu = r.GhiChu, SoMinhChung = r.SoMinhChung, SoMinhChungHopLe = r.SoMinhChungHopLe
    };

    public static MinhChungHoatDong ToModel(MinhChungHoatDongRecord r) => new()
    {
        MaMC = r.MaMC, MaPhieu = r.MaPhieu, MaTC = r.MaTC,
        MaHienThi = r.MaHienThi, TenTC = r.TenTC,
        MoTaHoatDong = r.MoTaHoatDong, TenTep = r.TenTep, DuongDan = r.DuongDan,
        DinhDang = r.DinhDang, DungLuongKB = r.DungLuongKB,
        NgayTaiLen = r.NgayTaiLen, TrangThaiKiemTra = r.TrangThaiKiemTra,
        GhiChuKiemTra = r.GhiChuKiemTra, CoDuLieuTep = r.CoDuLieuTep
    };

    public static NguoiQuanLy ToModel(NguoiQuanLyRecord r) => new()
    {
        MaNQL = r.MaNQL, HoTen = r.HoTen, VaiTro = r.VaiTro, DonVi = r.DonVi,
        LopPhuTrach = r.LopPhuTrach, Email = r.Email, SoDienThoai = r.SoDienThoai,
        MaSV = r.MaSV, TrangThai = r.TrangThai
    };

    public static LichSuDuyetPhieu ToModel(LichSuDuyetPhieuRecord r) => new()
    {
        MaLichSuDuyet = r.MaLichSuDuyet, MaPhieu = r.MaPhieu, MaNQL = r.MaNQL,
        TenNQL = r.TenNQL, CapDuyet = r.CapDuyet, ThoiGianDuyet = r.ThoiGianDuyet,
        TrangThaiDuyet = r.TrangThaiDuyet, GhiChu = r.GhiChu
    };

    public static PhieuDanhGia ToModel(PhieuDanhGiaRecord r) => new()
    {
        MaPhieu = r.MaPhieu, MaSV = r.MaSV, HoTenSV = r.HoTenSV, Lop = r.Lop, Khoa = r.Khoa,
        MaDot = r.MaDot, TenDot = r.TenDot, TrangThaiDot = r.TrangThaiDot,
        NgayBatDau = r.NgayBatDau, NgayKetThuc = r.NgayKetThuc, HanKhieuNai = r.HanKhieuNai,
        NgayNop = r.NgayNop, DiemSVTuCham = r.DiemSVTuCham,
        DiemLopDuyet = r.DiemLopDuyet, DiemCVHTDuyet = r.DiemCVHTDuyet, DiemTruongDuyet = r.DiemTruongDuyet,
        TongDiem = r.TongDiem, XepLoai = r.XepLoai, TrangThai = r.TrangThai,
        DuongDanBienBan = r.DuongDanBienBan, BienBanTenTep = r.BienBanTenTep,
        BienBanDungLuongKB = r.BienBanDungLuongKB, CoDuLieuBienBan = r.CoDuLieuBienBan
    };

    public static DonKhieuNai ToModel(DonKhieuNaiRecord r) => new()
    {
        MaDon = r.MaDon, MaSV = r.MaSV, HoTenSV = r.HoTenSV, Lop = r.Lop,
        MaPhieu = r.MaPhieu, MaDot = r.MaDot, TenDot = r.TenDot,
        MaTC = r.MaTC, MaHienThiTC = r.MaHienThiTC, TenTC = r.TenTC,
        DiemToiDaTC = r.DiemToiDaTC, DiemToiThieuTC = r.DiemToiThieuTC,
        DiemHienTaiTC = r.DiemHienTaiTC, TongDiemHienTai = r.TongDiemHienTai,
        MaNQL = r.MaNQL, TenNQL = r.TenNQL, VaiTroNQL = r.VaiTroNQL,
        NoiDungKhieuNai = r.NoiDungKhieuNai, MinhChungBoSung = r.MinhChungBoSung,
        MinhChungTenTep = r.MinhChungTenTep, MinhChungDinhDang = r.MinhChungDinhDang,
        MinhChungDungLuongKB = r.MinhChungDungLuongKB, CoDuLieuMinhChung = r.CoDuLieuMinhChung,
        NgayGui = r.NgayGui, TrangThai = r.TrangThai, KetQuaXuLy = r.KetQuaXuLy, NgayXuLy = r.NgayXuLy
    };

    public static ThongBaoItem ToModel(ThongBaoRecord r) => new()
    {
        MaTB = r.MaTB, MaSV = r.MaSV, MaDot = r.MaDot, MaNQL = r.MaNQL,
        TenNguoiGui = r.TenNguoiGui, TieuDe = r.TieuDe, NoiDung = r.NoiDung,
        NgayTao = r.NgayTao, DaDoc = r.DaDoc
    };
}
