-- ============================================================================
-- HỆ THỐNG QUẢN LÝ ĐÁNH GIÁ KẾT QUẢ RÈN LUYỆN SINH VIÊN - HCMUE
-- CSDL: Microsoft SQL Server (SSMS - Bản đối chiếu theo Mục 3.2 tiểu luận)
-- Bám sát: N7_PTTKHDT.docx (Bảng 3.2 – Bảng 3.10, RBTV1 – RBTV9)
-- Chỉ mục: Áp dụng chọn lọc theo Chương 6 slide 28 (KHÔNG tạo index đơn lẻ
--          trên các cột TrangThai có độ chọn lọc thấp > 25%)
-- ============================================================================

IF DB_ID(N'QL_DiemRenLuyen_HCMUE') IS NULL
BEGIN
    CREATE DATABASE QL_DiemRenLuyen_HCMUE;
END
GO

USE QL_DiemRenLuyen_HCMUE;
GO

-- ============================================================================
-- PHẦN 1: 9 BẢNG CHUẨN HÓA CỐT LÕI (Mục 3.2.1 - Bảng 3.2 đến Bảng 3.10)
-- ============================================================================

-- Bảng 3.2: SinhVien
IF OBJECT_ID(N'dbo.SinhVien', N'U') IS NULL
CREATE TABLE dbo.SinhVien (
    MaSV         VARCHAR(20)   NOT NULL PRIMARY KEY,
    HoTen        NVARCHAR(100) NOT NULL,
    Lop          NVARCHAR(50)  NOT NULL,
    Khoa         NVARCHAR(100) NOT NULL,
    Email        VARCHAR(100)  NOT NULL UNIQUE,
    SoDienThoai  VARCHAR(15)   NULL,
    MatKhauHash  VARCHAR(255)  NOT NULL,
    TrangThai    BIT           NOT NULL DEFAULT 1
);
GO

-- Bảng 3.3: DotDanhGia
IF OBJECT_ID(N'dbo.DotDanhGia', N'U') IS NULL
CREATE TABLE dbo.DotDanhGia (
    MaDot        VARCHAR(20)   NOT NULL PRIMARY KEY,
    TenDot       NVARCHAR(150) NOT NULL,
    HocKy        TINYINT       NOT NULL CHECK (HocKy IN (1, 2, 3)),
    NamHoc       VARCHAR(20)   NOT NULL,
    NgayBatDau   DATETIME      NOT NULL,
    NgayKetThuc  DATETIME      NOT NULL,
    HanKhieuNai  DATETIME      NOT NULL,
    TrangThai    NVARCHAR(30)  NOT NULL DEFAULT N'ChuaMo'
        CHECK (TrangThai IN (N'ChuaMo', N'DangMo', N'DangXetDuyet', N'DangPhucKhao', N'DaKhoaSo')),
    CONSTRAINT UQ_DotDanhGia_HocKy_NamHoc UNIQUE (HocKy, NamHoc),
    CONSTRAINT CHK_DotDanhGia_ThoiGian CHECK (NgayBatDau < NgayKetThuc AND NgayKetThuc < HanKhieuNai)
);
GO

-- Bảng 3.4: TieuChi
IF OBJECT_ID(N'dbo.TieuChi', N'U') IS NULL
CREATE TABLE dbo.TieuChi (
    MaTC            VARCHAR(20)   NOT NULL PRIMARY KEY,
    MaTCCha         VARCHAR(20)   NULL FOREIGN KEY REFERENCES dbo.TieuChi(MaTC),
    MaHienThi       VARCHAR(20)   NOT NULL,
    TenTC           NVARCHAR(255) NOT NULL,
    NoiDung         NVARCHAR(MAX) NULL,
    LoaiTieuChi     NVARCHAR(30)  NOT NULL
        CHECK (LoaiTieuChi IN (N'TieuChuanChinh', N'TieuChiCon', N'DiemThuong', N'DiemTru')),
    DiemToiThieu    FLOAT         NOT NULL DEFAULT 0,
    DiemToiDa       FLOAT         NOT NULL,
    YeuCauMinhChung BIT           NOT NULL DEFAULT 0,
    TrangThai       BIT           NOT NULL DEFAULT 1,
    CONSTRAINT CHK_TieuChi_KhongTuThamChieu CHECK (MaTCCha IS NULL OR MaTC <> MaTCCha),
    CONSTRAINT CHK_TieuChi_KhoangDiem CHECK (DiemToiThieu <= DiemToiDa)
);
GO

-- Bảng 3.5: PhieuDanhGia
IF OBJECT_ID(N'dbo.PhieuDanhGia', N'U') IS NULL
CREATE TABLE dbo.PhieuDanhGia (
    MaPhieu            INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaSV               VARCHAR(20)       NOT NULL FOREIGN KEY REFERENCES dbo.SinhVien(MaSV),
    MaDot              VARCHAR(20)       NOT NULL FOREIGN KEY REFERENCES dbo.DotDanhGia(MaDot),
    NgayNop            DATETIME          NULL,
    DiemSVTuCham       FLOAT             NOT NULL DEFAULT 0,
    DiemLopDuyet       FLOAT             NULL,
    DiemCVHTDuyet      FLOAT             NULL,
    DiemTruongDuyet    FLOAT             NULL,
    TongDiem           FLOAT             NOT NULL DEFAULT 0 CHECK (TongDiem >= 0 AND TongDiem <= 100),
    XepLoai            NVARCHAR(20)      NULL
        CHECK (XepLoai IS NULL OR XepLoai IN (N'Xuất sắc', N'Tốt', N'Khá', N'Trung bình', N'Yếu', N'Kém')),
    TrangThai          NVARCHAR(30)      NOT NULL DEFAULT N'Nhap'
        CHECK (TrangThai IN (N'Nhap', N'DaNop', N'LopDaDuyet', N'YeuCauChinhSua', N'CVHTDaDuyet', N'TruongDaDuyet')),
    DuongDanBienBan    NVARCHAR(500)     NULL,
    BienBanTenTep      NVARCHAR(255)     NULL,
    BienBanDungLuongKB INT               NULL CHECK (BienBanDungLuongKB IS NULL OR (BienBanDungLuongKB > 0 AND BienBanDungLuongKB <= 5120)),
    BienBanDuLieu      VARBINARY(MAX)    NULL,
    CONSTRAINT UQ_PhieuDanhGia_MaSV_MaDot UNIQUE (MaSV, MaDot),
    CONSTRAINT CHK_PhieuDanhGia_BienBan CHECK (
        TrangThai NOT IN (N'LopDaDuyet', N'CVHTDaDuyet', N'TruongDaDuyet')
        OR DuongDanBienBan IS NOT NULL
    )
);
GO

-- Bảng 3.6: ChiTietPhieuDanhGia
IF OBJECT_ID(N'dbo.ChiTietPhieuDanhGia', N'U') IS NULL
CREATE TABLE dbo.ChiTietPhieuDanhGia (
    MaChiTiet     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaPhieu       INT               NOT NULL FOREIGN KEY REFERENCES dbo.PhieuDanhGia(MaPhieu) ON DELETE CASCADE,
    MaTC          VARCHAR(20)       NOT NULL FOREIGN KEY REFERENCES dbo.TieuChi(MaTC),
    DiemSVTuCham  FLOAT             NOT NULL DEFAULT 0,
    DiemLopDuyet  FLOAT             NULL,
    DiemCVHTDuyet FLOAT             NULL,
    GhiChu        NVARCHAR(500)     NULL,
    CONSTRAINT UQ_ChiTiet_MaPhieu_MaTC UNIQUE (MaPhieu, MaTC)
);
GO

-- Bảng 3.7: MinhChungHoatDong
IF OBJECT_ID(N'dbo.MinhChungHoatDong', N'U') IS NULL
CREATE TABLE dbo.MinhChungHoatDong (
    MaMC             INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaPhieu          INT               NOT NULL FOREIGN KEY REFERENCES dbo.PhieuDanhGia(MaPhieu) ON DELETE CASCADE,
    MaTC             VARCHAR(20)       NOT NULL FOREIGN KEY REFERENCES dbo.TieuChi(MaTC),
    MoTaHoatDong     NVARCHAR(500)     NULL,
    TenTep           NVARCHAR(255)     NOT NULL,
    DuongDan         NVARCHAR(500)     NOT NULL,
    DinhDang         VARCHAR(10)       NOT NULL,
    DungLuongKB      INT               NOT NULL,
    DuLieuTep        VARBINARY(MAX)    NULL,
    NgayTaiLen       DATETIME          NOT NULL DEFAULT GETDATE(),
    TrangThaiKiemTra NVARCHAR(30)      NOT NULL DEFAULT N'ChoKiemTra'
        CHECK (TrangThaiKiemTra IN (N'ChoKiemTra', N'HopLe', N'KhongHopLe')),
    GhiChuKiemTra    NVARCHAR(500)     NULL,
    CONSTRAINT CHK_MinhChung_DinhDang CHECK (UPPER(DinhDang) IN ('JPG', 'JPEG', 'PNG', 'PDF')),
    CONSTRAINT CHK_MinhChung_DungLuong CHECK (DungLuongKB > 0 AND DungLuongKB <= 5120)
);
GO

-- Bảng 3.8: NguoiQuanLy
IF OBJECT_ID(N'dbo.NguoiQuanLy', N'U') IS NULL
CREATE TABLE dbo.NguoiQuanLy (
    MaNQL       VARCHAR(20)   NOT NULL PRIMARY KEY,
    HoTen       NVARCHAR(100) NOT NULL,
    VaiTro      NVARCHAR(30)  NOT NULL
        CHECK (VaiTro IN (N'CanSuLop', N'CoVanHocTap', N'ChuyenVienCTHSSV')),
    DonVi       NVARCHAR(100) NOT NULL,
    LopPhuTrach NVARCHAR(50)  NULL,
    Email       VARCHAR(100)  NOT NULL UNIQUE,
    SoDienThoai VARCHAR(15)   NULL,
    MatKhauHash VARCHAR(255)  NOT NULL,
    MaSV        VARCHAR(20)   NULL FOREIGN KEY REFERENCES dbo.SinhVien(MaSV),
    TrangThai   BIT           NOT NULL DEFAULT 1
);
GO

-- Bảng 3.9: LichSuDuyetPhieu
IF OBJECT_ID(N'dbo.LichSuDuyetPhieu', N'U') IS NULL
CREATE TABLE dbo.LichSuDuyetPhieu (
    MaLichSuDuyet  INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaPhieu        INT               NOT NULL FOREIGN KEY REFERENCES dbo.PhieuDanhGia(MaPhieu) ON DELETE CASCADE,
    MaNQL          VARCHAR(20)       NOT NULL FOREIGN KEY REFERENCES dbo.NguoiQuanLy(MaNQL),
    CapDuyet       NVARCHAR(30)      NOT NULL
        CHECK (CapDuyet IN (N'CapLop', N'CapCVHT', N'CapTruong')),
    ThoiGianDuyet  DATETIME          NOT NULL DEFAULT GETDATE(),
    TrangThaiDuyet NVARCHAR(30)      NOT NULL
        CHECK (TrangThaiDuyet IN (N'DaDuyet', N'YeuCauChinhSua')),
    GhiChu         NVARCHAR(500)     NULL
);
GO

-- Bảng 3.10: DonKhieuNai
IF OBJECT_ID(N'dbo.DonKhieuNai', N'U') IS NULL
CREATE TABLE dbo.DonKhieuNai (
    MaDon                INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaSV                 VARCHAR(20)       NOT NULL FOREIGN KEY REFERENCES dbo.SinhVien(MaSV),
    MaPhieu              INT               NOT NULL FOREIGN KEY REFERENCES dbo.PhieuDanhGia(MaPhieu),
    MaTC                 VARCHAR(20)       NULL FOREIGN KEY REFERENCES dbo.TieuChi(MaTC),
    MaNQL                VARCHAR(20)       NULL FOREIGN KEY REFERENCES dbo.NguoiQuanLy(MaNQL),
    NoiDungKhieuNai      NVARCHAR(MAX)     NOT NULL CHECK (LEN(LTRIM(RTRIM(NoiDungKhieuNai))) > 0),
    MinhChungBoSung      NVARCHAR(500)     NULL,
    MinhChungTenTep      NVARCHAR(255)     NULL,
    MinhChungDinhDang    VARCHAR(10)       NULL
        CHECK (MinhChungDinhDang IS NULL OR UPPER(MinhChungDinhDang) IN ('JPG', 'JPEG', 'PNG', 'PDF')),
    MinhChungDungLuongKB INT               NULL
        CHECK (MinhChungDungLuongKB IS NULL OR (MinhChungDungLuongKB > 0 AND MinhChungDungLuongKB <= 5120)),
    MinhChungDuLieu      VARBINARY(MAX)    NULL,
    NgayGui              DATETIME          NOT NULL DEFAULT GETDATE(),
    TrangThai            NVARCHAR(30)      NOT NULL DEFAULT N'ChoXuLy'
        CHECK (TrangThai IN (N'ChoXuLy', N'DangXuLy', N'DaGiaiQuyet', N'TuChoi')),
    KetQuaXuLy           NVARCHAR(MAX)     NULL,
    NgayXuLy             DATETIME          NULL,
    CONSTRAINT CHK_DonKhieuNai_HoanTat CHECK (
        TrangThai NOT IN (N'DaGiaiQuyet', N'TuChoi')
        OR (MaNQL IS NOT NULL AND NgayXuLy IS NOT NULL AND NgayXuLy >= NgayGui AND KetQuaXuLy IS NOT NULL AND LEN(LTRIM(RTRIM(KetQuaXuLy))) > 0)
    )
);
GO

-- Bảng phụ trợ ứng dụng (không thuộc 9 bảng chuẩn hóa cốt lõi)
IF OBJECT_ID(N'dbo.ThongBao', N'U') IS NULL
CREATE TABLE dbo.ThongBao (
    MaTB    INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaSV    VARCHAR(20)       NOT NULL FOREIGN KEY REFERENCES dbo.SinhVien(MaSV),
    MaDot   VARCHAR(20)       NULL FOREIGN KEY REFERENCES dbo.DotDanhGia(MaDot),
    MaNQL   VARCHAR(20)       NULL FOREIGN KEY REFERENCES dbo.NguoiQuanLy(MaNQL),
    TieuDe  NVARCHAR(200)     NOT NULL,
    NoiDung NVARCHAR(MAX)     NOT NULL,
    NgayTao DATETIME          NOT NULL DEFAULT GETDATE(),
    DaDoc   BIT               NOT NULL DEFAULT 0
);
GO

-- ============================================================================
-- PHẦN 2: CHỈ MỤC CHỌN LỌC (Chuong 6 slide 28 - KHÔNG index đơn lẻ TrangThai)
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SinhVien_Khoa_Lop' AND object_id = OBJECT_ID(N'dbo.SinhVien'))
    CREATE NONCLUSTERED INDEX IX_SinhVien_Khoa_Lop      ON dbo.SinhVien (Khoa, Lop);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TieuChi_MaTCCha' AND object_id = OBJECT_ID(N'dbo.TieuChi'))
    CREATE NONCLUSTERED INDEX IX_TieuChi_MaTCCha        ON dbo.TieuChi (MaTCCha);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PhieuDanhGia_MaDot' AND object_id = OBJECT_ID(N'dbo.PhieuDanhGia'))
    CREATE NONCLUSTERED INDEX IX_PhieuDanhGia_MaDot     ON dbo.PhieuDanhGia (MaDot);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PhieuDanhGia_MaSV' AND object_id = OBJECT_ID(N'dbo.PhieuDanhGia'))
    CREATE NONCLUSTERED INDEX IX_PhieuDanhGia_MaSV      ON dbo.PhieuDanhGia (MaSV);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ChiTiet_MaTC' AND object_id = OBJECT_ID(N'dbo.ChiTietPhieuDanhGia'))
    CREATE NONCLUSTERED INDEX IX_ChiTiet_MaTC           ON dbo.ChiTietPhieuDanhGia (MaTC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MinhChung_MaPhieu_MaTC' AND object_id = OBJECT_ID(N'dbo.MinhChungHoatDong'))
    CREATE NONCLUSTERED INDEX IX_MinhChung_MaPhieu_MaTC ON dbo.MinhChungHoatDong (MaPhieu, MaTC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NguoiQuanLy_Lop' AND object_id = OBJECT_ID(N'dbo.NguoiQuanLy'))
    CREATE NONCLUSTERED INDEX IX_NguoiQuanLy_Lop        ON dbo.NguoiQuanLy (LopPhuTrach) WHERE LopPhuTrach IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LichSu_MaPhieu' AND object_id = OBJECT_ID(N'dbo.LichSuDuyetPhieu'))
    CREATE NONCLUSTERED INDEX IX_LichSu_MaPhieu         ON dbo.LichSuDuyetPhieu (MaPhieu);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LichSu_MaNQL' AND object_id = OBJECT_ID(N'dbo.LichSuDuyetPhieu'))
    CREATE NONCLUSTERED INDEX IX_LichSu_MaNQL           ON dbo.LichSuDuyetPhieu (MaNQL);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonKhieuNai_MaPhieu' AND object_id = OBJECT_ID(N'dbo.DonKhieuNai'))
    CREATE NONCLUSTERED INDEX IX_DonKhieuNai_MaPhieu    ON dbo.DonKhieuNai (MaPhieu);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonKhieuNai_MaSV' AND object_id = OBJECT_ID(N'dbo.DonKhieuNai'))
    CREATE NONCLUSTERED INDEX IX_DonKhieuNai_MaSV       ON dbo.DonKhieuNai (MaSV);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonKhieuNai_MaNQL' AND object_id = OBJECT_ID(N'dbo.DonKhieuNai'))
    CREATE NONCLUSTERED INDEX IX_DonKhieuNai_MaNQL      ON dbo.DonKhieuNai (MaNQL) WHERE MaNQL IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ThongBao_MaSV_NgayTao' AND object_id = OBJECT_ID(N'dbo.ThongBao'))
    CREATE NONCLUSTERED INDEX IX_ThongBao_MaSV_NgayTao  ON dbo.ThongBao (MaSV, NgayTao DESC);
GO

-- ============================================================================
-- PHẦN 3: DỮ LIỆU MẪU (Mật khẩu demo: Hcmue@2026)
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.DotDanhGia WHERE MaDot = 'DOT261')
BEGIN
    INSERT INTO dbo.DotDanhGia (MaDot, TenDot, HocKy, NamHoc, NgayBatDau, NgayKetThuc, HanKhieuNai, TrangThai) VALUES
    ('DOT261', N'ĐRL Học kỳ 1 – Năm học 2026-2027', 1, '2026-2027', '2026-12-01T00:00:00', '2027-01-15T23:59:59', '2027-01-31T23:59:59', N'DangMo'),
    ('DOT252', N'ĐRL Học kỳ 2 – Năm học 2025-2026', 2, '2025-2026', '2026-05-15T00:00:00', '2026-06-05T23:59:59', '2026-06-20T23:59:59', N'DaKhoaSo'),
    ('DOT251', N'ĐRL Học kỳ 1 – Năm học 2025-2026', 1, '2025-2026', '2025-12-01T00:00:00', '2025-12-20T23:59:59', '2026-01-05T23:59:59', N'DaKhoaSo'),
    ('DOT242', N'ĐRL Học kỳ 2 – Năm học 2024-2025', 2, '2024-2025', '2025-05-15T00:00:00', '2025-06-05T23:59:59', '2025-06-20T23:59:59', N'DaKhoaSo');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE MaTC = 'TC_I')
BEGIN
    INSERT INTO dbo.TieuChi (MaTC, MaTCCha, MaHienThi, TenTC, NoiDung, LoaiTieuChi, DiemToiThieu, DiemToiDa, YeuCauMinhChung, TrangThai) VALUES
    ('TC_I', NULL, 'I', N'Đánh giá về ý thức tham gia học tập', N'Khung đánh giá Mặt I theo Phiếu đánh giá kết quả rèn luyện sinh viên HCMUE (tối đa 20 điểm).', N'TieuChuanChinh', 0, 20, 0, 1),
    ('TC_II', NULL, 'II', N'Đánh giá về ý thức chấp hành nội quy, quy chế, quy định trong Trường', N'Khung đánh giá Mặt II theo Phiếu đánh giá kết quả rèn luyện sinh viên HCMUE (tối đa 25 điểm).', N'TieuChuanChinh', 0, 25, 0, 1),
    ('TC_III', NULL, 'III', N'Đánh giá về ý thức tham gia các hoạt động chính trị, xã hội, văn hóa, văn nghệ, thể thao, phòng chống tội phạm và các tệ nạn xã hội', N'Khung đánh giá Mặt III theo Phiếu đánh giá kết quả rèn luyện sinh viên HCMUE (tối đa 20 điểm).', N'TieuChuanChinh', 0, 20, 0, 1),
    ('TC_IV', NULL, 'IV', N'Đánh giá về ý thức công dân trong quan hệ cộng đồng', N'Khung đánh giá Mặt IV theo Phiếu đánh giá kết quả rèn luyện sinh viên HCMUE (tối đa 25 điểm).', N'TieuChuanChinh', 0, 25, 0, 1),
    ('TC_V', NULL, 'V', N'Đánh giá về ý thức và kết quả tham gia công tác phụ trách lớp, các đoàn thể, tổ chức trong Trường; đạt thành tích xuất sắc trong học tập, rèn luyện', N'Khung đánh giá Mặt V theo Phiếu đánh giá kết quả rèn luyện sinh viên HCMUE (tối đa 10 điểm).', N'TieuChuanChinh', 0, 10, 0, 1),
    ('TC_I_A1', 'TC_I', 'I.a.1', N'Vào lớp học đúng giờ, tham gia các giờ học đầy đủ', N'Khung điểm: 1,5 điểm (thuộc mục I.a Tinh thần và thái độ trong học tập: 0–3 điểm).', N'TieuChiCon', 0, 1.5, 0, 1),
    ('TC_I_A2', 'TC_I', 'I.a.2', N'Chuẩn bị bài tốt, ý thức trong giờ học nghiêm túc', N'Khung điểm: 1,5 điểm (thuộc mục I.a Tinh thần và thái độ trong học tập: 0–3 điểm).', N'TieuChiCon', 0, 1.5, 0, 1),
    ('TC_I_B1', 'TC_I', 'I.b.1', N'Tham gia các hoạt động học thuật (Hội thảo, tọa đàm, hướng dẫn NCKH, khảo sát của Trường…)', N'3 điểm / hoạt động.', N'DiemThuong', 0, 15, 1, 1),
    ('TC_I_B2', 'TC_I', 'I.b.2', N'Tham gia hoạt động NCKH (bài báo khoa học, tham luận, đề tài NCKH…)', N'5 điểm / nghiên cứu (có bài báo, tham luận đăng tạp chí/tạp san uy tín hoặc thực hiện đề tài NCKH, tham luận hội thảo).', N'DiemThuong', 0, 20, 1, 1),
    ('TC_I_C1', 'TC_I', 'I.c.1', N'Tham gia cổ vũ các kỳ thi, cuộc thi học thuật', N'1 điểm / hoạt động.', N'DiemThuong', 0, 10, 1, 1),
    ('TC_I_C2', 'TC_I', 'I.c.2', N'Tham gia các cuộc thi học thuật cấp Khoa (tương đương)', N'3 điểm / hoạt động.', N'DiemThuong', 0, 15, 1, 1),
    ('TC_I_C3', 'TC_I', 'I.c.3', N'Tham gia các cuộc thi học thuật cấp Trường (tương đương)', N'4 điểm / hoạt động.', N'DiemThuong', 0, 16, 1, 1),
    ('TC_I_C4', 'TC_I', 'I.c.4', N'Tham gia các cuộc thi học thuật cấp Tỉnh/Thành (tương đương) trở lên', N'5 điểm / hoạt động.', N'DiemThuong', 0, 20, 1, 1),
    ('TC_I_D', 'TC_I', 'I.d', N'Kết quả học tập của học kỳ', N'Xuất sắc: 10 điểm | Giỏi: 8 điểm | Khá: 6 điểm | Trung bình: 5 điểm | Yếu: 3 điểm | Kém: 0 điểm.', N'TieuChiCon', 0, 10, 0, 1),
    ('TC_I_E', 'TC_I', 'I.e', N'Tinh thần vượt khó, phấn đấu vươn lên trong học tập', N'Khung điểm: 0 đến 3 điểm.', N'TieuChiCon', 0, 3, 0, 1),
    ('TC_I_F1', 'TC_I', 'I.f.1', N'Khen thưởng thành tích học thuật cấp Khoa (tương đương)', N'3 điểm / thành tích.', N'DiemThuong', 0, 12, 1, 1),
    ('TC_I_F2', 'TC_I', 'I.f.2', N'Khen thưởng thành tích học thuật cấp Trường (tương đương)', N'4 điểm / thành tích.', N'DiemThuong', 0, 16, 1, 1),
    ('TC_I_F3', 'TC_I', 'I.f.3', N'Khen thưởng thành tích học thuật cấp Tỉnh/Thành phố (tương đương)', N'5 điểm / thành tích.', N'DiemThuong', 0, 20, 1, 1),
    ('TC_I_F4', 'TC_I', 'I.f.4', N'Khen thưởng thành tích học thuật cấp Trung ương', N'6 điểm / thành tích.', N'DiemThuong', 0, 20, 1, 1),
    ('TC_I_F5', 'TC_I', 'I.f.5', N'Không thực hiện các hoạt động hoặc không hoàn thành trọn vẹn bài khảo sát', N'-3 điểm / lần vi phạm.', N'DiemTru', -20, 0, 0, 1),
    ('TC_I_F6', 'TC_I', 'I.f.6', N'Vi phạm quy định các kỳ thi và bị lập biên bản kỷ luật', N'Khiển trách: -2đ (lần đầu), -4đ/lần (từ lần 2) | Cảnh cáo: -3đ (lần đầu), -6đ/lần (từ lần 2) | Đình chỉ thi: -4đ (lần đầu), -8đ/lần (từ lần 2). Tính tất cả lần vi phạm.', N'DiemTru', -20, 0, 0, 1),
    ('TC_II_A1', 'TC_II', 'II.a.1', N'Không vi phạm quy chế, quy định trong Trường', N'2 điểm.', N'TieuChiCon', 0, 2, 0, 1),
    ('TC_II_A2', 'TC_II', 'II.a.2', N'Chấp hành tốt nội quy, quy định của Ký túc xá / Khu ngoại trú', N'Chấp hành tốt nội quy KTX: 3 điểm | Chấp hành tốt nội quy khu ngoại trú: 3 điểm.', N'TieuChiCon', 0, 3, 0, 1),
    ('TC_II_A3', 'TC_II', 'II.a.3', N'Tham gia bảo hiểm y tế (BHYT) đúng hạn theo quy định', N'2 điểm.', N'TieuChiCon', 0, 2, 0, 1),
    ('TC_II_A4', 'TC_II', 'II.a.4', N'Đóng lệ phí, học phí đúng thời gian quy định', N'3 điểm.', N'TieuChiCon', 0, 3, 0, 1),
    ('TC_II_A5', 'TC_II', 'II.a.5', N'Vi phạm nội quy học đường (thời gian học tập, không mang thẻ sinh viên,…)', N'-3 điểm.', N'DiemTru', -15, 0, 0, 1),
    ('TC_II_A6', 'TC_II', 'II.a.6', N'Đăng ký tham gia hoạt động nhưng không tham gia', N'Cấp Khoa: -3 điểm / lần | Cấp Trường: -4 điểm / lần.', N'DiemTru', -20, 0, 0, 1),
    ('TC_II_A7', 'TC_II', 'II.a.7', N'Không thực hiện đúng quy định thời hạn các loại hồ sơ, giấy tờ của Trường', N'-3 điểm / lần.', N'DiemTru', -15, 0, 0, 1),
    ('TC_II_A8', 'TC_II', 'II.a.8', N'Không tham gia BHYT theo quy định', N'-5 điểm.', N'DiemTru', -5, 0, 0, 1),
    ('TC_II_A9', 'TC_II', 'II.a.9', N'Vi phạm Quy chế công tác sinh viên bị kỷ luật (có Quyết định Hội đồng)', N'Khiển trách: -5 điểm | Cảnh cáo: -10 điểm | Đình chỉ học tập 1 năm học: xếp loại Rèn luyện Kém.', N'DiemTru', -25, 0, 0, 1),
    ('TC_II_B', 'TC_II', 'II.b', N'Tham gia Tuần Sinh hoạt công dân – Sinh viên', N'Đạt: 10 điểm | Không đạt: 0 điểm.', N'TieuChiCon', 0, 10, 0, 1),
    ('TC_II_C1', 'TC_II', 'II.c.1', N'Đánh giá kết quả rèn luyện sinh viên đúng tiến độ, thời gian quy định', N'2 điểm.', N'DiemThuong', 0, 2, 0, 1),
    ('TC_II_C2', 'TC_II', 'II.c.2', N'Đánh giá kết quả rèn luyện chậm, sai quy định, không trung thực hoặc không đánh giá', N'Chậm/sai/không trung thực: -3 điểm | Không đánh giá KQRL: xếp loại Rèn luyện Kém.', N'DiemTru', -25, 0, 0, 1),
    ('TC_II_D', 'TC_II', 'II.d', N'Tham gia sinh hoạt lớp định kỳ', N'Khung điểm: 0 đến 5 điểm.', N'TieuChiCon', 0, 5, 0, 1),
    ('TC_III_A1', 'TC_III', 'III.a.1', N'Thành viên các câu lạc bộ (CLB)', N'3 điểm / CLB.', N'TieuChiCon', 0, 6, 1, 1),
    ('TC_III_A2', 'TC_III', 'III.a.2', N'Tham gia cổ vũ các hoạt động chính trị, xã hội, VH-VN, TDTT', N'2 điểm / hoạt động.', N'TieuChiCon', 0, 4, 1, 1),
    ('TC_III_A3', 'TC_III', 'III.a.3', N'Tham gia hoạt động, hội nghị, đại hội do Trường, Đoàn – Hội triệu tập', N'4 điểm / hoạt động (Đại hội, Hội nghị Lớp trưởng, tọa đàm thời sự, chính trị…).', N'TieuChiCon', 0, 8, 1, 1),
    ('TC_III_A4', 'TC_III', 'III.a.4', N'Không tham gia hoạt động chính trị – xã hội được triệu tập (không lý do chính đáng)', N'-4 điểm / hoạt động.', N'DiemTru', -20, 0, 0, 1),
    ('TC_III_A5', 'TC_III', 'III.a.5', N'Tham gia hoạt động văn hóa, văn nghệ, TDTT cấp lớp (tương đương)', N'1 điểm / hoạt động.', N'DiemThuong', 0, 10, 1, 1),
    ('TC_III_A6', 'TC_III', 'III.a.6', N'Tham gia hoạt động văn hóa, văn nghệ, TDTT cấp Khoa (tương đương)', N'2 điểm / hoạt động.', N'DiemThuong', 0, 12, 1, 1),
    ('TC_III_A7', 'TC_III', 'III.a.7', N'Tham gia hoạt động văn hóa, văn nghệ, TDTT cấp Trường (tương đương)', N'3 điểm / hoạt động.', N'DiemThuong', 0, 15, 1, 1),
    ('TC_III_A8', 'TC_III', 'III.a.8', N'Tham gia hoạt động văn hóa, văn nghệ, TDTT cấp Tỉnh/Thành (tương đương) trở lên', N'4 điểm / hoạt động.', N'DiemThuong', 0, 20, 1, 1),
    ('TC_III_B', 'TC_III', 'III.b', N'Tham gia các hoạt động hiến máu, công ích hoặc an sinh xã hội', N'3 điểm / hoạt động.', N'DiemThuong', 0, 15, 1, 1),
    ('TC_III_C', 'TC_III', 'III.c', N'Tham gia tuyên truyền phòng chống tội phạm và tệ nạn xã hội', N'3 điểm / hoạt động.', N'DiemThuong', 0, 15, 1, 1),
    ('TC_III_D', 'TC_III', 'III.d', N'Sinh viên được kết nạp Đoàn Thanh niên Cộng sản Hồ Chí Minh', N'2 điểm.', N'TieuChiCon', 0, 2, 1, 1),
    ('TC_III_E', 'TC_III', 'III.e', N'Sinh viên được kết nạp vào Đảng Cộng sản Việt Nam', N'3 điểm.', N'DiemThuong', 0, 3, 1, 1),
    ('TC_III_F1', 'TC_III', 'III.f.1', N'Khen thưởng hoạt động CT-XH, VH-VN, TDTT, phòng chống tệ nạn cấp Khoa', N'3 điểm / thành tích.', N'DiemThuong', 0, 12, 1, 1),
    ('TC_III_F2', 'TC_III', 'III.f.2', N'Khen thưởng hoạt động CT-XH, VH-VN, TDTT, phòng chống tệ nạn cấp Trường trở lên', N'4 điểm / thành tích.', N'DiemThuong', 0, 16, 1, 1),
    ('TC_III_F3', 'TC_III', 'III.f.3', N'Khen thưởng hoạt động CT-XH, VH-VN, TDTT, phòng chống tệ nạn cấp Tỉnh/Thành phố', N'5 điểm / thành tích.', N'DiemThuong', 0, 20, 1, 1),
    ('TC_III_F4', 'TC_III', 'III.f.4', N'Khen thưởng hoạt động CT-XH, VH-VN, TDTT, phòng chống tệ nạn cấp Trung ương', N'6 điểm / thành tích.', N'DiemThuong', 0, 20, 1, 1),
    ('TC_IV_A1', 'TC_IV', 'IV.a.1', N'Tích cực tìm hiểu và chấp hành tốt chủ trương của Đảng, chính sách pháp luật Nhà nước', N'2,5 điểm (thuộc mục IV.a: 0–5 điểm).', N'TieuChiCon', 0, 2.5, 0, 1),
    ('TC_IV_A2', 'TC_IV', 'IV.a.2', N'Tích cực hưởng ứng các buổi học tập, triển khai, tuyên truyền chủ trương, pháp luật', N'2,5 điểm (thuộc mục IV.a: 0–5 điểm).', N'TieuChiCon', 0, 2.5, 0, 1),
    ('TC_IV_B1', 'TC_IV', 'IV.b.1', N'Có ý thức và tham gia các hoạt động tình nguyện vì cộng đồng', N'3 điểm (thuộc mục IV.b).', N'TieuChiCon', 0, 3, 0, 1),
    ('TC_IV_B2', 'TC_IV', 'IV.b.2', N'Tham gia hoạt động tình nguyện vì cộng đồng cấp lớp (tương đương)', N'2 điểm / hoạt động.', N'DiemThuong', 0, 10, 1, 1),
    ('TC_IV_B3', 'TC_IV', 'IV.b.3', N'Tham gia hoạt động tình nguyện vì cộng đồng cấp Khoa (tương đương)', N'3 điểm / hoạt động.', N'DiemThuong', 0, 15, 1, 1),
    ('TC_IV_B4', 'TC_IV', 'IV.b.4', N'Tham gia hoạt động tình nguyện vì cộng đồng cấp Trường (tương đương) trở lên', N'4 điểm / hoạt động.', N'DiemThuong', 0, 20, 1, 1),
    ('TC_IV_C1', 'TC_IV', 'IV.c.1', N'Khen thưởng hoạt động vì cộng đồng cấp Khoa (tương đương)', N'3 điểm / thành tích.', N'DiemThuong', 0, 12, 1, 1),
    ('TC_IV_C2', 'TC_IV', 'IV.c.2', N'Khen thưởng hoạt động vì cộng đồng cấp Trường (tương đương) trở lên', N'4 điểm / thành tích.', N'DiemThuong', 0, 16, 1, 1),
    ('TC_IV_C3', 'TC_IV', 'IV.c.3', N'Khen thưởng hoạt động vì cộng đồng cấp Tỉnh/Thành phố (tương đương)', N'5 điểm / thành tích.', N'DiemThuong', 0, 20, 1, 1),
    ('TC_IV_C4', 'TC_IV', 'IV.c.4', N'Khen thưởng hoạt động vì cộng đồng cấp Trung ương', N'6 điểm / thành tích.', N'DiemThuong', 0, 25, 1, 1),
    ('TC_V_A', 'TC_V', 'V.a', N'Hỗ trợ và tham gia tích cực vào các hoạt động chung của lớp, tập thể, của Trường', N'3 điểm.', N'TieuChiCon', 0, 3, 0, 1),
    ('TC_V_B1', 'TC_V', 'V.b.1', N'Hoàn thành nhiệm vụ: BCS lớp, BCH chi đoàn/chi hội, UV BCH Đoàn khoa, BCN CLB, Ban tự quản KTX', N'Xuất sắc: 3đ | Tốt: 2đ | Hoàn thành: 1đ (nếu giữ nhiều chức vụ chỉ chọn chức vụ cao nhất).', N'TieuChiCon', 0, 3, 1, 1),
    ('TC_V_B2', 'TC_V', 'V.b.2', N'Hoàn thành nhiệm vụ: Bí thư/PBT Đoàn khoa, LCH trưởng-phó, UV BCH Đoàn-HSV Trường, CN/PCN CLB, Trưởng/phó KTX, UV TV Đoàn-BTK HSV, Chi ủy viên', N'Xuất sắc: 4đ | Tốt: 3đ | Hoàn thành: 2đ (nếu giữ nhiều chức vụ chỉ chọn chức vụ cao nhất).', N'TieuChiCon', 0, 4, 1, 1),
    ('TC_V_B3', 'TC_V', 'V.b.3', N'Không hoàn thành nhiệm vụ được giao ở các chức vụ đoàn thể / lớp / CLB / KTX', N'Nhóm BCS lớp / BCH chi đoàn / BCN CLB: -3 điểm | Nhóm Bí thư / LCH trưởng / UV BCH Trường / Chi ủy viên: -5 điểm.', N'DiemTru', -5, 0, 0, 1),
    ('TC_V_C1', 'TC_V', 'V.c.1', N'Thành tích đặc biệt khen thưởng cấp Trường (SV 5 Tốt, Thanh niên tiêu biểu, CB Đoàn-Hội XS…)', N'4 điểm (chỉ tính mức khen thưởng cao nhất cho 01 nội dung).', N'DiemThuong', 0, 4, 1, 1),
    ('TC_V_C2', 'TC_V', 'V.c.2', N'Thành tích đặc biệt khen thưởng cấp Tỉnh/TP (SV 5 Tốt, giải I-III NCKH cấp Thành, GK Thành Đoàn-HSV…)', N'5 điểm (chỉ tính mức khen thưởng cao nhất cho 01 nội dung).', N'DiemThuong', 0, 5, 1, 1),
    ('TC_V_C3', 'TC_V', 'V.c.3', N'Thành tích đặc biệt khen thưởng cấp Trung ương – mức 6 điểm', N'6 điểm: Giải KK NCKH cấp Bộ; Bằng khen TW Đoàn-TW Hội; Bằng khen TW công tác XH/tình nguyện/ANTT; tương đương khác.', N'DiemThuong', 0, 6, 1, 1),
    ('TC_V_C4', 'TC_V', 'V.c.4', N'Thành tích đặc biệt khen thưởng cấp Trung ương – mức 7 điểm', N'7 điểm: Danh hiệu "Sinh viên 5 Tốt" cấp TW; Danh hiệu "Sao Tháng Giêng"; Giải I, II, III NCKH cấp Bộ.', N'DiemThuong', 0, 7, 1, 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SinhVien WHERE MaSV = '50.01.104.081')
BEGIN
    INSERT INTO dbo.SinhVien (MaSV, HoTen, Lop, Khoa, Email, SoDienThoai, MatKhauHash, TrangThai) VALUES
    ('50.01.104.081', N'Ngô Gia Kiệt',       N'CNTT.K50A', N'Khoa Công nghệ Thông tin', '5001104081@student.hcmue.edu.vn', '0901104081', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.104.109', N'Nguyễn Minh Nhật',   N'CNTT.K50A', N'Khoa Công nghệ Thông tin', '5001104109@student.hcmue.edu.vn', '0901104109', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.104.139', N'Lê Tấn Tài',         N'CNTT.K50A', N'Khoa Công nghệ Thông tin', '5001104139@student.hcmue.edu.vn', '0901104139', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.104.042', N'Trần Thị Mai Anh',   N'CNTT.K50A', N'Khoa Công nghệ Thông tin', '5001104042@student.hcmue.edu.vn', '0901104042', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.104.095', N'Phạm Quốc Bảo',      N'CNTT.K50A', N'Khoa Công nghệ Thông tin', '5001104095@student.hcmue.edu.vn', '0901104095', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.104.156', N'Võ Hoàng Phúc',      N'CNTT.K50A', N'Khoa Công nghệ Thông tin', '5001104156@student.hcmue.edu.vn', '0901104156', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.104.201', N'Đỗ Minh Quân',       N'CNTT.K50B', N'Khoa Công nghệ Thông tin', '5001104201@student.hcmue.edu.vn', '0901104201', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.104.202', N'Huỳnh Thảo Vy',      N'CNTT.K50B', N'Khoa Công nghệ Thông tin', '5001104202@student.hcmue.edu.vn', '0901104202', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.101.011', N'Bùi Gia Hân',        N'TOAN.K50A', N'Khoa Toán - Tin học',      '5001101011@student.hcmue.edu.vn', '0901101011', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.101.012', N'Lý Trọng Nhân',      N'TOAN.K50A', N'Khoa Toán - Tin học',      '5001101012@student.hcmue.edu.vn', '0901101012', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.102.021', N'Nguyễn Khánh Linh',  N'ANH.K50A',  N'Khoa Tiếng Anh',           '5001102021@student.hcmue.edu.vn', '0901102021', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.102.022', N'Trương Đức Thịnh',   N'ANH.K50A',  N'Khoa Tiếng Anh',           '5001102022@student.hcmue.edu.vn', '0901102022', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.103.031', N'Hoàng Thị Mỹ Duyên', N'VAN.K50A',  N'Khoa Ngữ văn',             '5001103031@student.hcmue.edu.vn', '0901103031', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.103.032', N'Phan Thành Đạt',     N'VAN.K50A',  N'Khoa Ngữ văn',             '5001103032@student.hcmue.edu.vn', '0901103032', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.105.041', N'Đinh Ngọc Phương',   N'GDTH.K50A', N'Khoa Giáo dục Tiểu học',   '5001105041@student.hcmue.edu.vn', '0901105041', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.105.042', N'Lương Minh Châu',    N'GDTH.K50A', N'Khoa Giáo dục Tiểu học',   '5001105042@student.hcmue.edu.vn', '0901105042', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.106.051', N'Tạ Quốc Khánh',      N'TLH.K50A',  N'Khoa Tâm lý học',          '5001106051@student.hcmue.edu.vn', '0901106051', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1),
    ('50.01.106.052', N'Mai Thị Thanh Trúc', N'TLH.K50A',  N'Khoa Tâm lý học',          '5001106052@student.hcmue.edu.vn', '0901106052', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.NguoiQuanLy WHERE MaNQL = 'CTHSSV_01')
BEGIN
    INSERT INTO dbo.NguoiQuanLy (MaNQL, HoTen, VaiTro, DonVi, LopPhuTrach, Email, SoDienThoai, MatKhauHash, MaSV, TrangThai) VALUES
    ('BCS_CNTT_K50A',  N'Nguyễn Minh Nhật',         N'CanSuLop',         N'Khoa Công nghệ Thông tin', N'CNTT.K50A', 'bcs.cnttk50a@hcmue.edu.vn', '0912104109', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', '50.01.104.109', 1),
    ('CVHT_CNTT_K50A', N'ThS. Trần Minh Hoàng',     N'CoVanHocTap',      N'Khoa Công nghệ Thông tin', N'CNTT.K50A', 'hoangtm@hcmue.edu.vn',      '0912200001', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', NULL,            1),
    ('CVHT_CNTT_K50B', N'ThS. Phạm Ngọc Lan',       N'CoVanHocTap',      N'Khoa Công nghệ Thông tin', N'CNTT.K50B', 'lanpn@hcmue.edu.vn',        '0912200002', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', NULL,            1),
    ('CVHT_TOAN_K50A', N'TS. Đặng Quốc Hùng',       N'CoVanHocTap',      N'Khoa Toán - Tin học',      N'TOAN.K50A', 'hungdq@hcmue.edu.vn',       '0912200003', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', NULL,            1),
    ('CVHT_ANH_K50A',  N'ThS. Võ Thanh Mai',        N'CoVanHocTap',      N'Khoa Tiếng Anh',           N'ANH.K50A',  'maivt@hcmue.edu.vn',        '0912200004', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', NULL,            1),
    ('CVHT_VAN_K50A',  N'TS. Lê Hoàng Nam',         N'CoVanHocTap',      N'Khoa Ngữ văn',             N'VAN.K50A',  'namlh@hcmue.edu.vn',        '0912200005', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', NULL,            1),
    ('CVHT_GDTH_K50A', N'ThS. Nguyễn Thị Bích Ngọc',N'CoVanHocTap',      N'Khoa Giáo dục Tiểu học',   N'GDTH.K50A', 'ngocntb@hcmue.edu.vn',      '0912200006', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', NULL,            1),
    ('CVHT_TLH_K50A',  N'ThS. Phan Văn Khoa',       N'CoVanHocTap',      N'Khoa Tâm lý học',          N'TLH.K50A',  'khoapv@hcmue.edu.vn',       '0912200007', 'pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', NULL,            1),
    ('CTHSSV_01',      N'CN. Lê Thị Thu Hà',        N'ChuyenVienCTHSSV', N'Phòng CTHSSV',             NULL,         'cthssv@hcmue.edu.vn',       '02838352020','pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=', NULL,            1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.PhieuDanhGia WHERE MaSV = '50.01.104.081' AND MaDot = 'DOT261')
BEGIN
    SET IDENTITY_INSERT dbo.PhieuDanhGia ON;
    INSERT INTO dbo.PhieuDanhGia (MaPhieu, MaSV, MaDot, NgayNop, DiemSVTuCham, DiemLopDuyet, DiemCVHTDuyet, DiemTruongDuyet, TongDiem, XepLoai, TrangThai, DuongDanBienBan, BienBanTenTep, BienBanDungLuongKB) VALUES
    (1,  '50.01.104.081', 'DOT261', '2026-12-08T10:15:00', 86, NULL, NULL, NULL, 86, N'Tốt',        N'DaNop',      NULL, NULL, NULL),
    (2,  '50.01.104.109', 'DOT261', '2026-12-07T14:20:00', 92, 92,   NULL, NULL, 92, N'Xuất sắc',   N'LopDaDuyet', N'db://bienban/2/BienBanHopLop_CNTTK50A_HK1_2627.pdf', N'BienBanHopLop_CNTTK50A_HK1_2627.pdf', 1),
    (3,  '50.01.104.139', 'DOT261', '2026-12-08T09:05:00', 84, 84,   NULL, NULL, 84, N'Tốt',        N'LopDaDuyet', N'db://bienban/3/BienBanHopLop_CNTTK50A_HK1_2627.pdf', N'BienBanHopLop_CNTTK50A_HK1_2627.pdf', 1),
    (4,  '50.01.104.042', 'DOT261', '2026-12-09T16:40:00', 78, 78,   NULL, NULL, 78, N'Khá',        N'LopDaDuyet', N'db://bienban/4/BienBanHopLop_CNTTK50A_HK1_2627.pdf', N'BienBanHopLop_CNTTK50A_HK1_2627.pdf', 1),
    (5,  '50.01.104.156', 'DOT261', '2026-12-09T18:10:00', 64, 62,   NULL, NULL, 62, N'Trung bình', N'LopDaDuyet', N'db://bienban/5/BienBanHopLop_CNTTK50A_HK1_2627.pdf', N'BienBanHopLop_CNTTK50A_HK1_2627.pdf', 1),
    (6,  '50.01.104.201', 'DOT261', '2026-12-06T10:00:00', 88, 86,   86,   NULL, 86, N'Tốt',        N'CVHTDaDuyet', N'db://bienban/CNTTK50B/BienBan.pdf', N'BienBan_CNTTK50B_HK1_2627.pdf', 1),
    (7,  '50.01.104.202', 'DOT261', '2026-12-06T11:00:00', 94, 92,   92,   NULL, 92, N'Xuất sắc',   N'CVHTDaDuyet', N'db://bienban/CNTTK50B/BienBan.pdf', N'BienBan_CNTTK50B_HK1_2627.pdf', 1),
    (8,  '50.01.101.011', 'DOT261', '2026-12-06T09:00:00', 90, 90,   90,   NULL, 90, N'Xuất sắc',   N'CVHTDaDuyet', N'db://bienban/TOANK50A/BienBan.pdf', N'BienBan_TOANK50A_HK1_2627.pdf', 1),
    (9,  '50.01.101.012', 'DOT261', '2026-12-06T09:30:00', 76, 74,   74,   NULL, 74, N'Khá',        N'CVHTDaDuyet', N'db://bienban/TOANK50A/BienBan.pdf', N'BienBan_TOANK50A_HK1_2627.pdf', 1),
    (10, '50.01.102.021', 'DOT261', '2026-12-05T14:00:00', 85, 85,   85,   NULL, 85, N'Tốt',        N'CVHTDaDuyet', N'db://bienban/ANHK50A/BienBan.pdf',  N'BienBan_ANHK50A_HK1_2627.pdf',  1),
    (11, '50.01.102.022', 'DOT261', '2026-12-05T15:00:00', 82, 82,   82,   NULL, 82, N'Tốt',        N'CVHTDaDuyet', N'db://bienban/ANHK50A/BienBan.pdf',  N'BienBan_ANHK50A_HK1_2627.pdf',  1),
    (12, '50.01.105.041', 'DOT261', '2026-12-05T08:30:00', 95, 95,   95,   NULL, 95, N'Xuất sắc',   N'CVHTDaDuyet', N'db://bienban/GDTHK50A/BienBan.pdf', N'BienBan_GDTHK50A_HK1_2627.pdf', 1),
    (13, '50.01.105.042', 'DOT261', '2026-12-05T09:00:00', 80, 80,   80,   NULL, 80, N'Tốt',        N'CVHTDaDuyet', N'db://bienban/GDTHK50A/BienBan.pdf', N'BienBan_GDTHK50A_HK1_2627.pdf', 1),
    (14, '50.01.103.031', 'DOT261', '2026-12-08T11:00:00', 83, 81,   NULL, NULL, 81, N'Tốt',        N'LopDaDuyet',  N'db://bienban/VANK50A/BienBan.pdf',  N'BienBan_VANK50A_HK1_2627.pdf',  1),
    (15, '50.01.103.032', 'DOT261', '2026-12-08T11:30:00', 46, 46,   NULL, NULL, 46, N'Yếu',        N'LopDaDuyet',  N'db://bienban/VANK50A/BienBan.pdf',  N'BienBan_VANK50A_HK1_2627.pdf',  1),
    (16, '50.01.106.051', 'DOT261', '2026-12-09T10:00:00', 79, 79,   NULL, NULL, 79, N'Khá',        N'LopDaDuyet',  N'db://bienban/TLHK50A/BienBan.pdf',  N'BienBan_TLHK50A_HK1_2627.pdf',  1),
    (17, '50.01.106.052', 'DOT261', '2026-12-09T10:30:00', 30, 30,   NULL, NULL, 30, N'Kém',        N'LopDaDuyet',  N'db://bienban/TLHK50A/BienBan.pdf',  N'BienBan_TLHK50A_HK1_2627.pdf',  1),
    (18, '50.01.104.081', 'DOT252', '2026-05-25T10:00:00', 88, 88,   91,   91,   91, N'Xuất sắc',   N'TruongDaDuyet', N'db://bienban/CNTTK50A/BB_HK2_2526.pdf', N'BienBan_CNTTK50A_HK2_2526.pdf', 1),
    (19, '50.01.104.109', 'DOT252', '2026-05-25T10:30:00', 93, 93,   93,   93,   93, N'Xuất sắc',   N'TruongDaDuyet', N'db://bienban/CNTTK50A/BB_HK2_2526.pdf', N'BienBan_CNTTK50A_HK2_2526.pdf', 1),
    (20, '50.01.104.139', 'DOT252', '2026-05-26T09:00:00', 84, 82,   82,   82,   82, N'Tốt',          N'TruongDaDuyet', N'db://bienban/CNTTK50A/BB_HK2_2526.pdf', N'BienBan_CNTTK50A_HK2_2526.pdf', 1),
    (21, '50.01.104.042', 'DOT252', '2026-05-26T14:00:00', 80, 76,   76,   76,   76, N'Khá',          N'TruongDaDuyet', N'db://bienban/CNTTK50A/BB_HK2_2526.pdf', N'BienBan_CNTTK50A_HK2_2526.pdf', 1),
    (22, '50.01.104.095', 'DOT252', '2026-05-27T16:00:00', 68, 65,   65,   65,   65, N'Khá',          N'TruongDaDuyet', N'db://bienban/CNTTK50A/BB_HK2_2526.pdf', N'BienBan_CNTTK50A_HK2_2526.pdf', 1),
    (23, '50.01.104.081', 'DOT251', '2025-12-10T10:00:00', 84, 84,   84,   84,   84, N'Tốt',          N'TruongDaDuyet', N'db://bienban/CNTTK50A/BB_HK1_2526.pdf', N'BienBan_CNTTK50A_HK1_2526.pdf', 1),
    (24, '50.01.104.109', 'DOT251', '2025-12-10T10:30:00', 90, 90,   90,   90,   90, N'Xuất sắc',     N'TruongDaDuyet', N'db://bienban/CNTTK50A/BB_HK1_2526.pdf', N'BienBan_CNTTK50A_HK1_2526.pdf', 1);
    SET IDENTITY_INSERT dbo.PhieuDanhGia OFF;

    INSERT INTO dbo.ChiTietPhieuDanhGia (MaPhieu, MaTC, DiemSVTuCham, DiemLopDuyet, DiemCVHTDuyet, GhiChu) VALUES
    (1, 'TC_I_A1', 1.5, NULL, NULL, N'Đi học đầy đủ, không vắng.'),
    (1, 'TC_I_A2', 1.5, NULL, NULL, NULL),
    (1, 'TC_I_D', 8, NULL, NULL, NULL),
    (1, 'TC_I_E', 1, NULL, NULL, NULL),
    (1, 'TC_I_B1', 5, NULL, NULL, N'Tham gia hội thảo AI Khoa CNTT.'),
    (1, 'TC_II_A1', 2, NULL, NULL, N'Chấp hành tốt nội quy.'),
    (1, 'TC_II_A2', 3, NULL, NULL, NULL),
    (1, 'TC_II_A3', 2, NULL, NULL, NULL),
    (1, 'TC_II_A4', 3, NULL, NULL, NULL),
    (1, 'TC_II_B', 10, NULL, NULL, NULL),
    (1, 'TC_II_D', 5, NULL, NULL, NULL),
    (1, 'TC_III_A3', 8, NULL, NULL, N'Mùa Hè Xanh & Hỗ trợ Tân SV.'),
    (1, 'TC_III_B', 2, NULL, NULL, NULL),
    (1, 'TC_III_A6', 6, NULL, NULL, N'Tham gia hội thao văn nghệ HCMUE.'),
    (1, 'TC_IV_A1', 2.5, NULL, NULL, N'Hiến máu tình nguyện tháng 10.'),
    (1, 'TC_IV_A2', 2.5, NULL, NULL, NULL),
    (1, 'TC_IV_B1', 3, NULL, NULL, NULL),
    (1, 'TC_IV_B4', 14, NULL, NULL, NULL),
    (1, 'TC_V_A', 3, NULL, NULL, N'Hỗ trợ tổ học tập CNTT.K50A.'),
    (1, 'TC_V_B1', 3, NULL, NULL, NULL),
    (1, 'TC_V_C1', 0, NULL, NULL, NULL),
    (2, 'TC_I_A1', 1.5, 1.5, NULL, NULL),
    (2, 'TC_I_A2', 1.5, 1.5, NULL, NULL),
    (2, 'TC_I_D', 8, 8, NULL, NULL),
    (2, 'TC_I_E', 1, 1, NULL, NULL),
    (2, 'TC_I_B1', 8, 8, NULL, NULL),
    (2, 'TC_II_A1', 2, 2, NULL, NULL),
    (2, 'TC_II_A2', 3, 3, NULL, NULL),
    (2, 'TC_II_A3', 2, 2, NULL, NULL),
    (2, 'TC_II_A4', 3, 3, NULL, NULL),
    (2, 'TC_II_B', 10, 10, NULL, NULL),
    (2, 'TC_II_D', 5, 5, NULL, NULL),
    (2, 'TC_III_A3', 8, 8, NULL, NULL),
    (2, 'TC_III_B', 4, 4, NULL, NULL),
    (2, 'TC_III_A6', 6, 6, NULL, NULL),
    (2, 'TC_IV_A1', 2.5, 2.5, NULL, NULL),
    (2, 'TC_IV_A2', 2.5, 2.5, NULL, NULL),
    (2, 'TC_IV_B1', 3, 3, NULL, NULL),
    (2, 'TC_IV_B4', 12, 12, NULL, NULL),
    (2, 'TC_V_A', 3, 3, NULL, N'Lớp trưởng CNTT.K50A.'),
    (2, 'TC_V_B1', 3, 3, NULL, NULL),
    (2, 'TC_V_C1', 3, 3, NULL, NULL),
    (18, 'TC_I_A1', 1.5, 1.5, 1.5, NULL),
    (18, 'TC_I_A2', 1.5, 1.5, 1.5, NULL),
    (18, 'TC_I_D', 8, 8, 8, NULL),
    (18, 'TC_I_E', 1, 1, 1, NULL),
    (18, 'TC_I_B1', 5, 5, 8, N'Đã điều chỉnh +3đ theo phúc khảo.'),
    (18, 'TC_II_A1', 2, 2, 2, NULL),
    (18, 'TC_II_A2', 3, 3, 3, NULL),
    (18, 'TC_II_A3', 2, 2, 2, NULL),
    (18, 'TC_II_A4', 3, 3, 3, NULL),
    (18, 'TC_II_B', 10, 10, 10, NULL),
    (18, 'TC_II_D', 5, 5, 5, NULL),
    (18, 'TC_III_A3', 8, 8, 8, NULL),
    (18, 'TC_III_B', 2, 2, 2, NULL),
    (18, 'TC_III_A6', 6, 6, 6, NULL),
    (18, 'TC_IV_A1', 2.5, 2.5, 2.5, NULL),
    (18, 'TC_IV_A2', 2.5, 2.5, 2.5, NULL),
    (18, 'TC_IV_B1', 3, 3, 3, NULL),
    (18, 'TC_IV_B4', 14, 14, 14, NULL),
    (18, 'TC_V_A', 3, 3, 3, NULL),
    (18, 'TC_V_B1', 3, 3, 3, NULL),
    (18, 'TC_V_C1', 2, 2, 2, NULL),
    (14, 'TC_I_A1', 1.5, 1.5, NULL, NULL),
    (14, 'TC_I_A2', 1.5, 1.5, NULL, NULL),
    (14, 'TC_I_D', 8, 8, NULL, NULL),
    (14, 'TC_I_E', 1, 1, NULL, NULL),
    (14, 'TC_I_B1', 6, 4, NULL, NULL),
    (14, 'TC_II_A1', 2, 2, NULL, NULL),
    (14, 'TC_II_A2', 3, 3, NULL, NULL),
    (14, 'TC_II_A3', 2, 2, NULL, NULL),
    (14, 'TC_II_A4', 3, 3, NULL, NULL),
    (14, 'TC_II_B', 10, 10, NULL, NULL),
    (14, 'TC_II_D', 5, 5, NULL, NULL),
    (14, 'TC_III_A3', 8, 8, NULL, NULL),
    (14, 'TC_III_B', 2, 2, NULL, NULL),
    (14, 'TC_III_A6', 5, 5, NULL, NULL),
    (14, 'TC_IV_A1', 2.5, 2.5, NULL, NULL),
    (14, 'TC_IV_A2', 2.5, 2.5, NULL, NULL),
    (14, 'TC_IV_B1', 3, 3, NULL, NULL),
    (14, 'TC_IV_B4', 12, 12, NULL, NULL),
    (14, 'TC_V_A', 3, 3, NULL, NULL),
    (14, 'TC_V_B1', 2, 2, NULL, NULL),
    (14, 'TC_V_C1', 0, 0, NULL, NULL),
    (15, 'TC_I_A1', 1.5, 1.5, NULL, NULL),
    (15, 'TC_I_A2', 1.5, 1.5, NULL, NULL),
    (15, 'TC_I_D', 6, 6, NULL, NULL),
    (15, 'TC_I_E', 1, 1, NULL, NULL),
    (15, 'TC_I_B1', 0, 0, NULL, NULL),
    (15, 'TC_II_A1', 2, 2, NULL, NULL),
    (15, 'TC_II_A2', 3, 3, NULL, NULL),
    (15, 'TC_II_A3', 2, 2, NULL, NULL),
    (15, 'TC_II_A4', 3, 3, NULL, NULL),
    (15, 'TC_II_B', 10, 10, NULL, NULL),
    (15, 'TC_II_D', 0, 0, NULL, NULL),
    (15, 'TC_III_A3', 0, 0, NULL, NULL),
    (15, 'TC_III_B', 0, 0, NULL, NULL),
    (15, 'TC_III_A6', 0, 0, NULL, NULL),
    (15, 'TC_IV_A1', 2.5, 2.5, NULL, NULL),
    (15, 'TC_IV_A2', 2.5, 2.5, NULL, NULL),
    (15, 'TC_IV_B1', 3, 3, NULL, NULL),
    (15, 'TC_IV_B4', 8, 8, NULL, NULL),
    (15, 'TC_V_A', 0, 0, NULL, NULL),
    (15, 'TC_V_B1', 0, 0, NULL, NULL),
    (15, 'TC_V_C1', 0, 0, NULL, NULL),
    (16, 'TC_I_A1', 1.5, 1.5, NULL, NULL),
    (16, 'TC_I_A2', 1.5, 1.5, NULL, NULL),
    (16, 'TC_I_D', 8, 8, NULL, NULL),
    (16, 'TC_I_E', 1, 1, NULL, NULL),
    (16, 'TC_I_B1', 4, 4, NULL, NULL),
    (16, 'TC_II_A1', 2, 2, NULL, NULL),
    (16, 'TC_II_A2', 3, 3, NULL, NULL),
    (16, 'TC_II_A3', 2, 2, NULL, NULL),
    (16, 'TC_II_A4', 3, 3, NULL, NULL),
    (16, 'TC_II_B', 10, 10, NULL, NULL),
    (16, 'TC_II_D', 5, 5, NULL, NULL),
    (16, 'TC_III_A3', 8, 8, NULL, NULL),
    (16, 'TC_III_B', 2, 2, NULL, NULL),
    (16, 'TC_III_A6', 4, 4, NULL, NULL),
    (16, 'TC_IV_A1', 2.5, 2.5, NULL, NULL),
    (16, 'TC_IV_A2', 2.5, 2.5, NULL, NULL),
    (16, 'TC_IV_B1', 3, 3, NULL, NULL),
    (16, 'TC_IV_B4', 12, 12, NULL, NULL),
    (16, 'TC_V_A', 3, 3, NULL, NULL),
    (16, 'TC_V_B1', 1, 1, NULL, NULL),
    (16, 'TC_V_C1', 0, 0, NULL, NULL),
    (17, 'TC_I_A1', 1.5, 1.5, NULL, NULL),
    (17, 'TC_I_A2', 1.5, 1.5, NULL, NULL),
    (17, 'TC_I_D', 6, 6, NULL, NULL),
    (17, 'TC_I_E', 1, 1, NULL, NULL),
    (17, 'TC_I_B1', 0, 0, NULL, NULL),
    (17, 'TC_II_A1', 2, 2, NULL, NULL),
    (17, 'TC_II_A2', 3, 3, NULL, NULL),
    (17, 'TC_II_A3', 2, 2, NULL, NULL),
    (17, 'TC_II_A4', 3, 3, NULL, NULL),
    (17, 'TC_II_B', 10, 10, NULL, NULL),
    (17, 'TC_II_D', 0, 0, NULL, NULL),
    (17, 'TC_III_A3', 0, 0, NULL, NULL),
    (17, 'TC_III_B', 0, 0, NULL, NULL),
    (17, 'TC_III_A6', 0, 0, NULL, NULL),
    (17, 'TC_IV_A1', 0, 0, NULL, NULL),
    (17, 'TC_IV_A2', 0, 0, NULL, NULL),
    (17, 'TC_IV_B1', 0, 0, NULL, NULL),
    (17, 'TC_IV_B4', 0, 0, NULL, NULL),
    (17, 'TC_V_A', 0, 0, NULL, NULL),
    (17, 'TC_V_B1', 0, 0, NULL, NULL),
    (17, 'TC_V_C1', 0, 0, NULL, NULL);

    INSERT INTO dbo.MinhChungHoatDong (MaPhieu, MaTC, MoTaHoatDong, TenTep, DuongDan, DinhDang, DungLuongKB, NgayTaiLen, TrangThaiKiemTra, GhiChuKiemTra) VALUES
    (1, 'TC_I_B1', N'Giấy chứng nhận Hội thảo AI Khoa CNTT', N'GCN_HoiThao_AI_KhoaCNTT.pdf', N'db://minhchung/1/GCN_HoiThao_AI_KhoaCNTT.pdf', 'PDF', 1180, '2026-12-08T09:40:00', N'HopLe', N'Bản PDF rõ nét.'),
    (1, 'TC_III_A3', N'Giấy chứng nhận Chiến dịch Mùa Hè Xanh 2026', N'GCN_MuaHeXanh_2026.png', N'db://minhchung/1/GCN_MuaHeXanh_2026.png', 'PNG', 2350, '2026-12-08T09:45:00', N'HopLe', N'Hợp lệ.'),
    (1, 'TC_III_A3', N'Xác nhận hỗ trợ đón Tân sinh viên K52', N'XacNhan_HoTro_TanSV.png', N'db://minhchung/1/XacNhan_HoTro_TanSV.png', 'PNG', 890, '2026-12-08T09:50:00', N'ChoKiemTra', NULL),
    (1, 'TC_III_A6', N'Ảnh tham gia hội thao văn nghệ HCMUE', N'HoiThao_VanNghe_HCMUE.png', N'db://minhchung/1/HoiThao_VanNghe_HCMUE.png', 'PNG', 1640, '2026-12-08T09:55:00', N'KhongHopLe', N'Ảnh mờ, đề nghị chụp lại bản rõ nét.'),
    (1, 'TC_IV_B4', N'Giấy chứng nhận hiến máu tình nguyện tháng 10', N'GiayChungNhan_HienMau_T10.pdf', N'db://minhchung/1/GiayChungNhan_HienMau_T10.pdf', 'PDF', 745, '2026-12-08T10:00:00', N'HopLe', N'Hợp lệ.');

    INSERT INTO dbo.LichSuDuyetPhieu (MaPhieu, MaNQL, CapDuyet, ThoiGianDuyet, TrangThaiDuyet, GhiChu) VALUES
    (2, 'BCS_CNTT_K50A', 'CapLop', '2026-12-18T16:30:00', N'DaDuyet', N'Đã họp lớp CNTT.K50A và đính kèm biên bản họp lớp.'),
    (18, 'CVHT_CNTT_K50A', 'CapCVHT', '2026-06-17T14:20:00', N'DaDuyet', N'Điều chỉnh sau phúc khảo: mục 1.2 từ 5 -> 8 (88 -> 91).');

    INSERT INTO dbo.DonKhieuNai (MaSV, MaPhieu, MaTC, MaNQL, NoiDungKhieuNai, NgayGui, TrangThai, KetQuaXuLy, NgayXuLy) VALUES
    ('50.01.104.081', 18, 'TC_I_B1', 'CVHT_CNTT_K50A', N'Em có tham gia Hội thảo NCKH cấp Khoa HK2 2025-2026 nhưng chưa được cộng đủ 3 điểm mục 1.2.', '2026-06-15T09:00:00', N'DaGiaiQuyet', N'Chấp nhận bổ sung 3 điểm mục 1.2. Điểm điều chỉnh 88 -> 91 (Xuất sắc).', '2026-06-17T14:20:00'),
    ('50.01.104.139', 20, 'TC_I_B1', NULL, N'Em xin phúc khảo mục 1.2 HK2 2025-2026 từ 4 lên 6 điểm.', '2026-06-18T10:20:00', N'ChoXuLy', NULL, NULL),
    ('50.01.104.095', 22, 'TC_II_A1', 'CVHT_CNTT_K50A', N'Em xin xem xét giữ nguyên 25 điểm mục 2.1 HK2 2025-2026.', '2026-06-16T08:30:00', N'TuChoi', N'Không chấp nhận do đi trễ 3 buổi. Giữ nguyên 22 điểm.', '2026-06-18T11:00:00');

    INSERT INTO dbo.ThongBao (MaSV, MaDot, MaNQL, TieuDe, NoiDung, NgayTao, DaDoc) VALUES
    ('50.01.104.081', 'DOT261', 'BCS_CNTT_K50A', N'Nhắc cập nhật minh chứng mục 3.2', N'Ảnh minh chứng mục 3.2 bị mờ không rõ họ tên sinh viên, đề nghị chụp lại bản rõ nét.', '2026-12-10T08:30:00', 0),
    ('50.01.104.095', 'DOT261', 'BCS_CNTT_K50A', N'Nhắc nộp phiếu tự đánh giá ĐRL HK1 (2026-2027)', N'Em chưa nộp phiếu tự đánh giá đợt DOT261. Hạn nộp là 20/12/2026.', '2026-12-12T09:00:00', 0);
END
GO
