export type UserRole = 'SinhVien' | 'CanSuLop' | 'CoVanHocTap' | 'ChuyenVienCTHSSV';

export interface UserSession {
  token: string;
  userId: string;
  hoTen: string;
  vaiTro: UserRole;
  email: string;
  donVi: string;
  lop?: string | null;
  lopPhuTrach?: string | null;
  maSV?: string | null;
}

export interface DotDanhGia {
  maDot: string;
  tenDot: string;
  hocKy: number;
  namHoc: string;
  ngayBatDau: string;
  ngayKetThuc: string;
  hanKhieuNai: string;
  trangThai: 'ChuaMo' | 'DangMo' | 'DangXetDuyet' | 'DangPhucKhao' | 'DaKhoaSo';
  soPhieu?: number;
}

export interface TieuChi {
  maTC: string;
  maTCCha?: string | null;
  maHienThi: string;
  tenTC: string;
  noiDung?: string | null;
  loaiTieuChi: 'TieuChuanChinh' | 'TieuChiCon' | 'DiemThuong' | 'DiemTru';
  diemToiThieu: number;
  diemToiDa: number;
  yeuCauMinhChung: boolean;
  trangThai: boolean;
}

export interface ChiTietPhieu {
  maChiTiet: number;
  maPhieu: number;
  maTC: string;
  maTCCha?: string | null;
  maHienThi: string;
  tenTC: string;
  loaiTieuChi: string;
  diemToiThieu: number;
  diemToiDa: number;
  yeuCauMinhChung: boolean;
  diemSVTuCham: number;
  diemLopDuyet?: number | null;
  diemCVHTDuyet?: number | null;
  ghiChu?: string | null;
  soMinhChung?: number;
  soMinhChungHopLe?: number;
}

export interface MinhChung {
  maMC: number;
  maPhieu: number;
  maTC: string;
  maHienThi?: string | null;
  tenTC?: string | null;
  moTaHoatDong?: string | null;
  tenTep: string;
  duongDan: string;
  dinhDang: string;
  dungLuongKB: number;
  ngayTaiLen: string;
  trangThaiKiemTra: 'ChoKiemTra' | 'HopLe' | 'KhongHopLe';
  ghiChuKiemTra?: string | null;
  coDuLieuTep?: boolean;
}

export interface LichSuDuyet {
  maLichSuDuyet: number;
  maPhieu: number;
  maNQL: string;
  tenNQL?: string | null;
  capDuyet: 'CapLop' | 'CapCVHT' | 'CapTruong';
  thoiGianDuyet: string;
  trangThaiDuyet: 'DaDuyet' | 'YeuCauChinhSua';
  ghiChu?: string | null;
}

export interface PhieuDanhGia {
  maPhieu: number;
  maSV: string;
  hoTenSV?: string | null;
  lop?: string | null;
  khoa?: string | null;
  maDot: string;
  tenDot?: string | null;
  trangThaiDot?: string | null;
  ngayBatDau?: string | null;
  ngayKetThuc?: string | null;
  hanKhieuNai?: string | null;
  ngayNop?: string | null;
  diemSVTuCham: number;
  diemLopDuyet?: number | null;
  diemCVHTDuyet?: number | null;
  diemTruongDuyet?: number | null;
  tongDiem: number;
  xepLoai?: string | null;
  trangThai: 'Nhap' | 'DaNop' | 'LopDaDuyet' | 'YeuCauChinhSua' | 'CVHTDaDuyet' | 'TruongDaDuyet';
  duongDanBienBan?: string | null;
  bienBanTenTep?: string | null;
  bienBanDungLuongKB?: number | null;
  coDuLieuBienBan?: boolean;
  coTheChinhSuaSV?: boolean;
  lyDoKhoaSV?: string | null;
  chiTiet?: ChiTietPhieu[];
  minhChung?: MinhChung[];
  lichSuDuyet?: LichSuDuyet[];
}

export interface DonKhieuNai {
  maDon: number;
  maSV: string;
  hoTenSV?: string | null;
  lop?: string | null;
  maPhieu: number;
  maDot?: string | null;
  tenDot?: string | null;
  maTC?: string | null;
  maHienThiTC?: string | null;
  tenTC?: string | null;
  diemToiDaTC?: number | null;
  diemToiThieuTC?: number | null;
  diemHienTaiTC?: number | null;
  tongDiemHienTai?: number | null;
  maNQL?: string | null;
  tenNQL?: string | null;
  vaiTroNQL?: string | null;
  noiDungKhieuNai: string;
  minhChungBoSung?: string | null;
  minhChungTenTep?: string | null;
  minhChungDinhDang?: string | null;
  minhChungDungLuongKB?: number | null;
  coDuLieuMinhChung?: boolean;
  ngayGui: string;
  trangThai: 'ChoXuLy' | 'DangXuLy' | 'DaGiaiQuyet' | 'TuChoi';
  ketQuaXuLy?: string | null;
  ngayXuLy?: string | null;
}

export interface ClassSheetRow {
  maSV: string;
  hoTen: string;
  lop: string;
  khoa: string;
  maPhieu?: number | null;
  ngayNop?: string | null;
  diemSVTuCham?: number | null;
  diemLopDuyet?: number | null;
  diemCVHTDuyet?: number | null;
  tongDiem?: number | null;
  xepLoai?: string | null;
  trangThaiPhieu?: string | null;
  soMinhChung: number;
  soMinhChungCho: number;
  soMinhChungKhongHopLe: number;
  duongDanBienBan?: string | null;
  bienBanTenTep?: string | null;
  coDuLieuBienBan: boolean;
}

export interface SchoolSummaryRow {
  khoa: string;
  tongLop: number;
  lopDaDuyetCVHT: number;
  lopDaDuyetTruong: number;
  tongSV: number;
  soPhieuDaDuyet: number;
  diemTB: number;
  tyLeKhaXS: number;
  trangThaiCapTruong: string;
}

export interface PendingClassRow {
  khoa: string;
  lop: string;
  tongSV: number;
  daNop: number;
  daDuyetLop: number;
  daDuyetCVHT: number;
  trangThai: string;
}

export interface ThongKeData {
  tongSV: number;
  diemTB: number;
  phanBoXepLoai: {
    xepLoai: string;
    thangDiem: string;
    soSV: number;
    tyLe: number;
  }[];
  theoKhoa: {
    khoa: string;
    tongSV: number;
    xuatSac: number;
    tot: number;
    kha: number;
    tbYeuKem: number;
    diemTB: number;
  }[];
}

export interface ThongBaoItem {
  maTB: number;
  maSV: string;
  maDot?: string | null;
  maNQL?: string | null;
  tenNguoiGui?: string | null;
  tieuDe: string;
  noiDung: string;
  ngayTao: string;
  daDoc: boolean;
}

export type ScreenId =
  | '02_SV_TuDanhGia'
  | '03_SV_QuanLyMinhChung'
  | '04_SV_KetQua_KhieuNai'
  | '05_BCS_QuanLyPhieuLop'
  | '06_CVHT_DuyetDiemLop'
  | '07_CVHT_XuLyPhucKhao'
  | '08_CTHSSV_QuanLyDotDanhGia'
  | '09_CTHSSV_QuanLyTieuChi'
  | '10_CTHSSV_DuyetTongHopTruong'
  | '11_CTHSSV_ThongKeBaoCao';
