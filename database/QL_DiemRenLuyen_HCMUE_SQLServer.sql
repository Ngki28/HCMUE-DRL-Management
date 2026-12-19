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
    ('DOT261', N'ĐRL Học kỳ 1 – Năm học 2026-2027', 1, '2026-2027', '2026-12-01T00:00:00', '2026-12-20T23:59:59', '2027-01-05T23:59:59', N'DangMo'),
    ('DOT252', N'ĐRL Học kỳ 2 – Năm học 2025-2026', 2, '2025-2026', '2026-05-15T00:00:00', '2026-06-05T23:59:59', '2026-06-20T23:59:59', N'DaKhoaSo'),
    ('DOT251', N'ĐRL Học kỳ 1 – Năm học 2025-2026', 1, '2025-2026', '2025-12-01T00:00:00', '2025-12-20T23:59:59', '2026-01-05T23:59:59', N'DaKhoaSo'),
    ('DOT242', N'ĐRL Học kỳ 2 – Năm học 2024-2025', 2, '2024-2025', '2025-05-15T00:00:00', '2025-06-05T23:59:59', '2025-06-20T23:59:59', N'DaKhoaSo');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.TieuChi WHERE MaTC = 'TC_I')
BEGIN
    INSERT INTO dbo.TieuChi (MaTC, MaTCCha, MaHienThi, TenTC, NoiDung, LoaiTieuChi, DiemToiThieu, DiemToiDa, YeuCauMinhChung, TrangThai) VALUES
    ('TC_I',   NULL,   'I',   N'Đánh giá về ý thức tham gia học tập', N'Khung đánh giá Mặt I theo Biểu mẫu 1 HCMUE (tối đa 20 điểm).', N'TieuChuanChinh', 0, 20, 0, 1),
    ('TC_II',  NULL,   'II',  N'Đánh giá về ý thức chấp hành nội quy, quy chế nhà trường', N'Khung đánh giá Mặt II theo Biểu mẫu 1 HCMUE (tối đa 25 điểm).', N'TieuChuanChinh', 0, 25, 0, 1),
    ('TC_III', NULL,   'III', N'Đánh giá về ý thức tham gia hoạt động CT-XH, VH-TT', N'Khung đánh giá Mặt III theo Biểu mẫu 1 HCMUE (tối đa 20 điểm).', N'TieuChuanChinh', 0, 20, 0, 1),
    ('TC_IV',  NULL,   'IV',  N'Đánh giá về ý thức công dân trong quan hệ cộng đồng', N'Khung đánh giá Mặt IV theo Biểu mẫu 1 HCMUE (tối đa 25 điểm).', N'TieuChuanChinh', 0, 25, 0, 1),
    ('TC_V',   NULL,   'V',   N'Đánh giá về ý thức & kết quả công tác cán bộ lớp, đoàn thể', N'Khung đánh giá Mặt V theo Biểu mẫu 1 HCMUE (tối đa 10 điểm).', N'TieuChuanChinh', 0, 10, 0, 1),
    ('TC_1_1', 'TC_I',   '1.1', N'Đi học đầy đủ, đúng giờ, không vi phạm quy chế thi', N'Đánh giá chuyên cần, thái độ học tập và chấp hành quy chế kiểm tra, thi cử.', N'TieuChiCon', 0, 12, 0, 1),
    ('TC_1_2', 'TC_I',   '1.2', N'Tham gia NCKH, CLB học thuật hoặc đạt GPA Khá/Giỏi', N'Cộng điểm cho sinh viên tham gia nghiên cứu khoa học, hội thảo học thuật hoặc đạt học lực Khá/Giỏi/Xuất sắc.', N'TieuChiCon', 0, 8,  1, 1),
    ('TC_2_1', 'TC_II',  '2.1', N'Chấp hành tốt nội quy, đóng học phí đúng hạn, không kỷ luật', N'Chấp hành đầy đủ nội quy, quy chế của nhà trường và nghĩa vụ sinh viên.', N'TieuChiCon', 0, 25, 0, 1),
    ('TC_3_1', 'TC_III', '3.1', N'Tham gia hoạt động Đoàn - Hội, chiến dịch tình nguyện', N'Cộng 4 điểm cho mỗi hoạt động cấp Khoa/Trường có giấy xác nhận hoặc điểm danh điện tử; tối đa 12 điểm/học kỳ.', N'TieuChiCon', 0, 12, 1, 1),
    ('TC_3_2', 'TC_III', '3.2', N'Tham gia văn nghệ, thể thao, tuyên truyền phòng chống tệ nạn', N'Tham gia các giải thể thao, hội diễn văn nghệ và hoạt động tuyên truyền.', N'TieuChiCon', 0, 8,  1, 1),
    ('TC_4_1', 'TC_IV',  '4.1', N'Chấp hành pháp luật, tương trợ cộng đồng, hiến máu tình nguyện', N'Chấp hành tốt pháp luật, tham gia hoạt động công ích, hiến máu nhân đạo và hỗ trợ cộng đồng.', N'TieuChiCon', 0, 25, 1, 1),
    ('TC_5_1', 'TC_V',   '5.1', N'Tích cực hỗ trợ Ban cán sự lớp, thành viên CLB/tổ học tập', N'Hoàn thành tốt nhiệm vụ Ban cán sự lớp, BCH Đoàn - Hội, chủ nhiệm CLB hoặc tích cực hỗ trợ tập thể.', N'TieuChiCon', 0, 10, 1, 1);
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
    (1, 'TC_1_1', 12, NULL, NULL, N'Đi học đầy đủ, không vắng.'),
    (1, 'TC_1_2', 5,  NULL, NULL, N'Tham gia hội thảo AI Khoa CNTT.'),
    (1, 'TC_2_1', 25, NULL, NULL, N'Chấp hành tốt nội quy.'),
    (1, 'TC_3_1', 10, NULL, NULL, N'Mùa Hè Xanh & Hỗ trợ Tân SV.'),
    (1, 'TC_3_2', 6,  NULL, NULL, N'Tham gia hội thao văn nghệ HCMUE.'),
    (1, 'TC_4_1', 22, NULL, NULL, N'Hiến máu tình nguyện tháng 10.'),
    (1, 'TC_5_1', 6,  NULL, NULL, N'Hỗ trợ tổ học tập CNTT.K50A.'),
    (2, 'TC_1_1', 12, 12, NULL, NULL), (2, 'TC_1_2', 8, 8, NULL, NULL), (2, 'TC_2_1', 25, 25, NULL, NULL),
    (2, 'TC_3_1', 12, 12, NULL, NULL), (2, 'TC_3_2', 6, 6, NULL, NULL), (2, 'TC_4_1', 20, 20, NULL, NULL),
    (2, 'TC_5_1', 9,  9,  NULL, N'Lớp trưởng CNTT.K50A.'),
    (18, 'TC_1_1', 12, 12, 12, NULL), (18, 'TC_1_2', 5, 5, 8, N'Đã điều chỉnh +3đ theo phúc khảo.'),
    (18, 'TC_2_1', 25, 25, 25, NULL), (18, 'TC_3_1', 10, 10, 10, NULL), (18, 'TC_3_2', 6, 6, 6, NULL),
    (18, 'TC_4_1', 22, 22, 22, NULL), (18, 'TC_5_1', 8, 8, 8, NULL),
    (14, 'TC_1_1', 12, 12, NULL, NULL), (14, 'TC_1_2', 6, 4, NULL, NULL), (14, 'TC_2_1', 25, 25, NULL, NULL), (14, 'TC_3_1', 10, 10, NULL, NULL), (14, 'TC_3_2', 5, 5, NULL, NULL), (14, 'TC_4_1', 20, 20, NULL, NULL), (14, 'TC_5_1', 5, 5, NULL, NULL),
    (15, 'TC_1_1', 10, 10, NULL, NULL), (15, 'TC_1_2', 0, 0, NULL, NULL), (15, 'TC_2_1', 20, 20, NULL, NULL), (15, 'TC_3_1', 0, 0, NULL, NULL), (15, 'TC_3_2', 0, 0, NULL, NULL), (15, 'TC_4_1', 16, 16, NULL, NULL), (15, 'TC_5_1', 0, 0, NULL, NULL),
    (16, 'TC_1_1', 12, 12, NULL, NULL), (16, 'TC_1_2', 4, 4, NULL, NULL), (16, 'TC_2_1', 25, 25, NULL, NULL), (16, 'TC_3_1', 10, 10, NULL, NULL), (16, 'TC_3_2', 4, 4, NULL, NULL), (16, 'TC_4_1', 20, 20, NULL, NULL), (16, 'TC_5_1', 4, 4, NULL, NULL),
    (17, 'TC_1_1', 10, 10, NULL, NULL), (17, 'TC_1_2', 0, 0, NULL, NULL), (17, 'TC_2_1', 20, 20, NULL, NULL), (17, 'TC_3_1', 0, 0, NULL, NULL), (17, 'TC_3_2', 0, 0, NULL, NULL), (17, 'TC_4_1', 0, 0, NULL, NULL), (17, 'TC_5_1', 0, 0, NULL, NULL);

    INSERT INTO dbo.MinhChungHoatDong (MaPhieu, MaTC, MoTaHoatDong, TenTep, DuongDan, DinhDang, DungLuongKB, NgayTaiLen, TrangThaiKiemTra, GhiChuKiemTra) VALUES
    (1, 'TC_1_2', N'Giấy chứng nhận Hội thảo AI Khoa CNTT', N'GCN_HoiThao_AI_KhoaCNTT.pdf', N'db://minhchung/1/GCN_HoiThao_AI_KhoaCNTT.pdf', 'PDF', 1180, '2026-12-08T09:40:00', N'HopLe', N'Bản PDF rõ nét.'),
    (1, 'TC_3_1', N'Giấy chứng nhận Chiến dịch Mùa Hè Xanh 2026', N'GCN_MuaHeXanh_2026.png', N'db://minhchung/1/GCN_MuaHeXanh_2026.png', 'PNG', 2350, '2026-12-08T09:45:00', N'HopLe', N'Hợp lệ.'),
    (1, 'TC_3_1', N'Xác nhận hỗ trợ đón Tân sinh viên K52', N'XacNhan_HoTro_TanSV.png', N'db://minhchung/1/XacNhan_HoTro_TanSV.png', 'PNG', 890, '2026-12-08T09:50:00', N'ChoKiemTra', NULL),
    (1, 'TC_3_2', N'Ảnh tham gia hội thao văn nghệ HCMUE', N'HoiThao_VanNghe_HCMUE.png', N'db://minhchung/1/HoiThao_VanNghe_HCMUE.png', 'PNG', 1640, '2026-12-08T09:55:00', N'KhongHopLe', N'Ảnh mờ, đề nghị chụp lại bản rõ nét.'),
    (1, 'TC_4_1', N'Giấy chứng nhận hiến máu tình nguyện tháng 10', N'GiayChungNhan_HienMau_T10.pdf', N'db://minhchung/1/GiayChungNhan_HienMau_T10.pdf', 'PDF', 745, '2026-12-08T10:00:00', N'HopLe', N'Hợp lệ.');

    INSERT INTO dbo.LichSuDuyetPhieu (MaPhieu, MaNQL, CapDuyet, ThoiGianDuyet, TrangThaiDuyet, GhiChu) VALUES
    (2, 'BCS_CNTT_K50A', 'CapLop', '2026-12-18T16:30:00', N'DaDuyet', N'Đã họp lớp CNTT.K50A và đính kèm biên bản họp lớp.'),
    (18, 'CVHT_CNTT_K50A', 'CapCVHT', '2026-06-17T14:20:00', N'DaDuyet', N'Điều chỉnh sau phúc khảo: mục 1.2 từ 5 -> 8 (88 -> 91).');

    INSERT INTO dbo.DonKhieuNai (MaSV, MaPhieu, MaTC, MaNQL, NoiDungKhieuNai, NgayGui, TrangThai, KetQuaXuLy, NgayXuLy) VALUES
    ('50.01.104.081', 18, 'TC_1_2', 'CVHT_CNTT_K50A', N'Em có tham gia Hội thảo NCKH cấp Khoa HK2 2025-2026 nhưng chưa được cộng đủ 3 điểm mục 1.2.', '2026-06-15T09:00:00', N'DaGiaiQuyet', N'Chấp nhận bổ sung 3 điểm mục 1.2. Điểm điều chỉnh 88 -> 91 (Xuất sắc).', '2026-06-17T14:20:00'),
    ('50.01.104.139', 20, 'TC_1_2', NULL, N'Em xin phúc khảo mục 1.2 HK2 2025-2026 từ 4 lên 6 điểm.', '2026-06-18T10:20:00', N'ChoXuLy', NULL, NULL),
    ('50.01.104.095', 22, 'TC_2_1', 'CVHT_CNTT_K50A', N'Em xin xem xét giữ nguyên 25 điểm mục 2.1 HK2 2025-2026.', '2026-06-16T08:30:00', N'TuChoi', N'Không chấp nhận do đi trễ 3 buổi. Giữ nguyên 22 điểm.', '2026-06-18T11:00:00');

    INSERT INTO dbo.ThongBao (MaSV, MaDot, MaNQL, TieuDe, NoiDung, NgayTao, DaDoc) VALUES
    ('50.01.104.081', 'DOT261', 'BCS_CNTT_K50A', N'Nhắc cập nhật minh chứng mục 3.2', N'Ảnh minh chứng mục 3.2 bị mờ không rõ họ tên sinh viên, đề nghị chụp lại bản rõ nét.', '2026-12-10T08:30:00', 0),
    ('50.01.104.095', 'DOT261', 'BCS_CNTT_K50A', N'Nhắc nộp phiếu tự đánh giá ĐRL HK1 (2026-2027)', N'Em chưa nộp phiếu tự đánh giá đợt DOT261. Hạn nộp là 20/12/2026.', '2026-12-12T09:00:00', 0);
END
GO
