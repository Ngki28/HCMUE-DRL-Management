using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Security;
using HCMUE.DRL.BUS.Services;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Records;
using Xunit;

namespace HCMUE.DRL.Tests;

public sealed class DrlBusinessTests
{
    private const string DemoHash = "pbkdf2$100000$SENNVUVfRFJMXzIwMjZfIQ==$xC2pBQuh//mspVZHdDWIhsr4nB6pRdk6Bwh04mcm3PA=";
    private static readonly byte[] ValidPdf = "%PDF-1.4\n1 0 obj<<>>endobj\n%%EOF"u8.ToArray();
    private static readonly byte[] ValidPng = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 };

    private static (FakeStore Store, DotDanhGiaBUS DotBus, TieuChiBUS TcBus, PhieuDanhGiaBUS PhieuBus,
        MinhChungHoatDongBUS McBus, NguoiQuanLyBUS NqlBus, DonKhieuNaiBUS DonBus, ThongKeBaoCaoBUS TkBus, AuthBUS AuthBus) CreateFixture()
    {
        var s = new FakeStore();
        s.SinhViens.AddRange(new[]
        {
            new SinhVienRecord { MaSV = "SV01", HoTen = "Ngô Gia Kiệt", Lop = "CNTT.K50A", Khoa = "CNTT", Email = "sv01@hcmue.edu.vn", MatKhauHash = DemoHash, TrangThai = true },
            new SinhVienRecord { MaSV = "SV02", HoTen = "Trần A", Lop = "CNTT.K50B", Khoa = "CNTT", Email = "sv02@hcmue.edu.vn", MatKhauHash = DemoHash, TrangThai = true },
            new SinhVienRecord { MaSV = "SV03", HoTen = "Lê B", Lop = "CNTT.K50A", Khoa = "CNTT", Email = "sv03@hcmue.edu.vn", MatKhauHash = DemoHash, TrangThai = true },
        });
        s.NguoiQuanLys.AddRange(new[]
        {
            new NguoiQuanLyRecord { MaNQL = "BCS_A", HoTen = "BCS A", VaiTro = "CanSuLop", DonVi = "CNTT", LopPhuTrach = "CNTT.K50A", Email = "bcs@hcmue.edu.vn", MatKhauHash = DemoHash, MaSV = "SV03", TrangThai = true },
            new NguoiQuanLyRecord { MaNQL = "CVHT_A", HoTen = "CVHT A", VaiTro = "CoVanHocTap", DonVi = "CNTT", LopPhuTrach = "CNTT.K50A", Email = "cvhta@hcmue.edu.vn", MatKhauHash = DemoHash, TrangThai = true },
            new NguoiQuanLyRecord { MaNQL = "CTHSSV_1", HoTen = "Chuyên viên", VaiTro = "ChuyenVienCTHSSV", DonVi = "CTHSSV", Email = "cthssv@hcmue.edu.vn", MatKhauHash = DemoHash, TrangThai = true },
        });
        s.Dots.Add(new DotDanhGiaRecord
        {
            MaDot = "DOT261", TenDot = "HK1 2026-2027", HocKy = 1, NamHoc = "2026-2027",
            NgayBatDau = new DateTime(2026, 12, 1), NgayKetThuc = new DateTime(2026, 12, 20),
            HanKhieuNai = new DateTime(2027, 1, 5), TrangThai = "DangMo"
        });
        s.TieuChis.AddRange(new[]
        {
            new TieuChiRecord { MaTC = "TC_I", MaHienThi = "I", TenTC = "Mặt I", LoaiTieuChi = "TieuChuanChinh", DiemToiThieu = 0, DiemToiDa = 20, TrangThai = true },
            new TieuChiRecord { MaTC = "TC_II", MaHienThi = "II", TenTC = "Mặt II", LoaiTieuChi = "TieuChuanChinh", DiemToiThieu = 0, DiemToiDa = 25, TrangThai = true },
            new TieuChiRecord { MaTC = "TC_III", MaHienThi = "III", TenTC = "Mặt III", LoaiTieuChi = "TieuChuanChinh", DiemToiThieu = 0, DiemToiDa = 20, TrangThai = true },
            new TieuChiRecord { MaTC = "TC_IV", MaHienThi = "IV", TenTC = "Mặt IV", LoaiTieuChi = "TieuChuanChinh", DiemToiThieu = 0, DiemToiDa = 25, TrangThai = true },
            new TieuChiRecord { MaTC = "TC_V", MaHienThi = "V", TenTC = "Mặt V", LoaiTieuChi = "TieuChuanChinh", DiemToiThieu = 0, DiemToiDa = 10, TrangThai = true },
            new TieuChiRecord { MaTC = "TC_1_1", MaTCCha = "TC_I", MaHienThi = "1.1", TenTC = "1.1", LoaiTieuChi = "TieuChiCon", DiemToiThieu = 0, DiemToiDa = 12, YeuCauMinhChung = false, TrangThai = true },
            new TieuChiRecord { MaTC = "TC_1_2", MaTCCha = "TC_I", MaHienThi = "1.2", TenTC = "1.2", LoaiTieuChi = "TieuChiCon", DiemToiThieu = 0, DiemToiDa = 8, YeuCauMinhChung = true, TrangThai = true },
            new TieuChiRecord { MaTC = "TC_2_1", MaTCCha = "TC_II", MaHienThi = "2.1", TenTC = "2.1", LoaiTieuChi = "TieuChiCon", DiemToiThieu = 0, DiemToiDa = 25, YeuCauMinhChung = false, TrangThai = true },
            new TieuChiRecord { MaTC = "TC_3_1", MaTCCha = "TC_III", MaHienThi = "3.1", TenTC = "3.1", LoaiTieuChi = "TieuChiCon", DiemToiThieu = 0, DiemToiDa = 12, YeuCauMinhChung = true, TrangThai = true },
            new TieuChiRecord { MaTC = "TC_3_2", MaTCCha = "TC_III", MaHienThi = "3.2", TenTC = "3.2", LoaiTieuChi = "TieuChiCon", DiemToiThieu = 0, DiemToiDa = 8, YeuCauMinhChung = true, TrangThai = true },
            new TieuChiRecord { MaTC = "TC_4_1", MaTCCha = "TC_IV", MaHienThi = "4.1", TenTC = "4.1", LoaiTieuChi = "TieuChiCon", DiemToiThieu = 0, DiemToiDa = 25, YeuCauMinhChung = true, TrangThai = true },
            new TieuChiRecord { MaTC = "TC_5_1", MaTCCha = "TC_V", MaHienThi = "5.1", TenTC = "5.1", LoaiTieuChi = "TieuChiCon", DiemToiThieu = 0, DiemToiDa = 10, YeuCauMinhChung = true, TrangThai = true },
        });

        var svDb = new FakeSinhVienDB(s);
        var nqlDb = new FakeNguoiQuanLyDB(s);
        var dotDb = new FakeDotDanhGiaDB(s);
        var tcDb = new FakeTieuChiDB(s);
        var pDb = new FakePhieuDanhGiaDB(s);
        var ctDb = new FakeChiTietDB(s);
        var mcDb = new FakeMinhChungDB(s);
        var lsDb = new FakeLichSuDB(s);
        var donDb = new FakeDonKhieuNaiDB(s);
        var tbDb = new FakeThongBaoDB(s);

        var dotBus = new DotDanhGiaBUS(dotDb);
        var tcBus = new TieuChiBUS(tcDb);
        var phieuBus = new PhieuDanhGiaBUS(pDb, ctDb, tcDb, dotDb, mcDb, lsDb, svDb);
        var mcBus = new MinhChungHoatDongBUS(mcDb, pDb, dotDb, tcDb, phieuBus);
        var nqlBus = new NguoiQuanLyBUS(svDb, pDb, ctDb, tcDb, mcDb, lsDb, dotDb, tbDb);
        var donBus = new DonKhieuNaiBUS(donDb, pDb, ctDb, tcDb, dotDb, lsDb);
        var tkBus = new ThongKeBaoCaoBUS(pDb, dotDb, svDb);
        var authBus = new AuthBUS(svDb, nqlDb);

        return (s, dotBus, tcBus, phieuBus, mcBus, nqlBus, donBus, tkBus, authBus);
    }

    [Fact]
    public async Task PasswordHasher_And_Auth_VerifySeededHash_And_CanSuLopMaSV()
    {
        Assert.True(PasswordHasher.Verify("Hcmue@2026", DemoHash));
        Assert.False(PasswordHasher.Verify("WrongPass", DemoHash));

        var (_, _, _, _, _, _, _, _, authBus) = CreateFixture();
        var bcs = await authBus.DangNhapAsync("CanSuLop", "BCS_A", "Hcmue@2026");
        Assert.Equal("SV03", bcs.MaSV);
        Assert.Equal("CNTT.K50A", bcs.LopPhuTrach);

        await Assert.ThrowsAsync<BusinessException>(() =>
            authBus.DangNhapAsync("CoVanHocTap", "BCS_A", "Hcmue@2026"));
    }

    [Theory]
    [InlineData(0, "Kém")]
    [InlineData(34.99, "Kém")]
    [InlineData(35, "Yếu")]
    [InlineData(49.99, "Yếu")]
    [InlineData(50, "Trung bình")]
    [InlineData(64.99, "Trung bình")]
    [InlineData(65, "Khá")]
    [InlineData(79.99, "Khá")]
    [InlineData(80, "Tốt")]
    [InlineData(89.99, "Tốt")]
    [InlineData(90, "Xuất sắc")]
    [InlineData(100, "Xuất sắc")]
    public void RBTV5_XepLoai_Matches_Boundaries(double score, string expected)
    {
        Assert.Equal(expected, ScoringEngine.XacDinhXepLoai(score));
    }

    [Fact]
    public async Task RBTV1_ValidatesDates_Uniqueness_And_GuardedDelete()
    {
        var f = CreateFixture();
        // Invalid date order
        await Assert.ThrowsAsync<BusinessException>(() => f.DotBus.ThemDotAsync(new DotDanhGia
        {
            MaDot = "DOT_BAD", TenDot = "Bad", HocKy = 2, NamHoc = "2026-2027",
            NgayBatDau = new DateTime(2027, 5, 10), NgayKetThuc = new DateTime(2027, 5, 1),
            HanKhieuNai = new DateTime(2027, 5, 20), TrangThai = "ChuaMo"
        }));
        // Duplicate (HocKy, NamHoc)
        await Assert.ThrowsAsync<BusinessException>(() => f.DotBus.ThemDotAsync(new DotDanhGia
        {
            MaDot = "DOT_DUP", TenDot = "Dup", HocKy = 1, NamHoc = "2026-2027",
            NgayBatDau = new DateTime(2026, 12, 1), NgayKetThuc = new DateTime(2026, 12, 10),
            HanKhieuNai = new DateTime(2026, 12, 20), TrangThai = "ChuaMo"
        }));

        // Guarded delete when sheets exist
        await f.PhieuBus.LayHoacKhoiTaoPhieuSVAsync("SV01", "DOT261", new DateTime(2026, 12, 5));
        await Assert.ThrowsAsync<BusinessException>(() => f.DotBus.XoaDotAsync("DOT261"));

        // Can delete empty period
        var created = await f.DotBus.ThemDotAsync(new DotDanhGia
        {
            MaDot = "DOT263", TenDot = "Hè 2026-2027", HocKy = 3, NamHoc = "2026-2027",
            NgayBatDau = new DateTime(2027, 7, 1), NgayKetThuc = new DateTime(2027, 7, 15),
            HanKhieuNai = new DateTime(2027, 7, 30), TrangThai = "ChuaMo"
        });
        await f.DotBus.XoaDotAsync(created.MaDot);
        Assert.DoesNotContain(f.Store.Dots, d => d.MaDot == "DOT263");
    }

    [Fact]
    public async Task RBTV3_EnforcesHierarchy_Sum100_And_AllowsBonusAndPenalty()
    {
        var f = CreateFixture();
        // Child exceeds parent cap (12 + 8 already = 20 on TC_I)
        await Assert.ThrowsAsync<BusinessException>(() => f.TcBus.ThemTieuChiAsync(new TieuChi
        {
            MaTC = "TC_1_3", MaTCCha = "TC_I", MaHienThi = "1.3", TenTC = "Vượt trần",
            LoaiTieuChi = "TieuChiCon", DiemToiThieu = 0, DiemToiDa = 5, TrangThai = true
        }));

        // Root sum != 100
        await Assert.ThrowsAsync<BusinessException>(() => f.TcBus.CapNhatTieuChiAsync("TC_V", new TieuChi
        {
            MaTC = "TC_V", MaHienThi = "V", TenTC = "Mặt V", LoaiTieuChi = "TieuChuanChinh",
            DiemToiThieu = 0, DiemToiDa = 15, TrangThai = true
        }));

        // Bonus & Penalty allowed without violating TieuChiCon cap
        var bonus = await f.TcBus.ThemTieuChiAsync(new TieuChi
        {
            MaTC = "TC_1_THUONG", MaTCCha = "TC_I", MaHienThi = "1.T", TenTC = "Giải NCKH",
            LoaiTieuChi = "DiemThuong", DiemToiThieu = 0, DiemToiDa = 5, TrangThai = true
        });
        Assert.Equal("DiemThuong", bonus.LoaiTieuChi);

        var penalty = await f.TcBus.ThemTieuChiAsync(new TieuChi
        {
            MaTC = "TC_2_TRU", MaTCCha = "TC_II", MaHienThi = "2.P", TenTC = "Đi trễ/Vi phạm",
            LoaiTieuChi = "DiemTru", DiemToiThieu = -10, DiemToiDa = 0, TrangThai = true
        });
        Assert.Equal("DiemTru", penalty.LoaiTieuChi);

        // Penalty with non-negative min rejected
        await Assert.ThrowsAsync<BusinessException>(() => f.TcBus.ThemTieuChiAsync(new TieuChi
        {
            MaTC = "TC_2_BADP", MaTCCha = "TC_II", MaHienThi = "2.BP", TenTC = "Bad penalty",
            LoaiTieuChi = "DiemTru", DiemToiThieu = 0, DiemToiDa = 0, TrangThai = true
        }));

        // UC 2.17 scoring with bonus capped at category max (20) & penalty subtracting
        var details = new List<ChiTietPhieuDanhGiaRecord>
        {
            new() { MaTC = "TC_1_1", DiemSVTuCham = 12 },
            new() { MaTC = "TC_1_2", DiemSVTuCham = 6 },
            new() { MaTC = "TC_1_THUONG", DiemSVTuCham = 5 }, // 12+6+5=23 -> clamped to 20!
            new() { MaTC = "TC_2_1", DiemSVTuCham = 25 },
            new() { MaTC = "TC_2_TRU", DiemSVTuCham = -5 }, // 25-5=20!
        };
        var res = ScoringEngine.TinhDiemTuDong(f.Store.TieuChis, details, ScoringLevel.SinhVien);
        Assert.Equal(20, res.DiemTheoMat["TC_I"]);
        Assert.Equal(20, res.DiemTheoMat["TC_II"]);
        Assert.Equal(40, res.TongDiem);
        Assert.Equal("Yếu", res.XepLoai);
    }

    [Fact]
    public async Task RBTV4_RBTV5_RBTV7_ClampScores_And_BlockEditsWhenLockedOrOutOfWindow()
    {
        var f = CreateFixture();
        var inside = new DateTime(2026, 12, 10);
        var saved = await f.PhieuBus.LuuTuDanhGiaSVAsync("SV01", "DOT261", new List<ScoreItemInput>
        {
            new() { MaTC = "TC_1_1", Diem = 999 }, // clamped to 12
            new() { MaTC = "TC_2_1", Diem = -50 }, // clamped to 0
            new() { MaTC = "TC_4_1", Diem = 20 }
        }, submit: true, nowOverride: inside);

        Assert.Equal(32, saved.DiemSVTuCham);
        Assert.Equal("DaNop", saved.TrangThai);

        // Outside submission deadline -> blocked (RBTV7)
        await Assert.ThrowsAsync<BusinessException>(() => f.PhieuBus.LuuTuDanhGiaSVAsync(
            "SV01", "DOT261", new List<ScoreItemInput> { new() { MaTC = "TC_1_1", Diem = 10 } },
            submit: false, nowOverride: new DateTime(2026, 12, 25)));
    }

    [Fact]
    public void RBTV8_FileValidator_ChecksExtension_Size_And_MagicBytes()
    {
        var (ext, kb) = FileValidator.ValidateEvidenceOrSupplement("cert.pdf", ValidPdf);
        Assert.Equal("PDF", ext);
        Assert.Equal(1, kb);

        Assert.Throws<BusinessException>(() => FileValidator.ValidateEvidenceOrSupplement("virus.exe", ValidPdf));
        Assert.Throws<BusinessException>(() => FileValidator.ValidateEvidenceOrSupplement("fake.pdf", new byte[] { 1, 2, 3, 4 }));
        Assert.Throws<BusinessException>(() => FileValidator.ValidateEvidenceOrSupplement("big.png", new byte[FileValidator.MaxSizeBytes + 1]));
        Assert.Throws<BusinessException>(() => FileValidator.ValidateEvidenceOrSupplement("img.png", ValidPng, pdfOnly: true));
    }

    [Fact]
    public async Task RBTV6_RBTV8_RBTV9_FullApprovalAndAppealWorkflow()
    {
        var f = CreateFixture();
        var t = new DateTime(2026, 12, 10);

        // SV01 submits score with required evidence criterion TC_1_2 = 8
        var p = await f.PhieuBus.LuuTuDanhGiaSVAsync("SV01", "DOT261", new List<ScoreItemInput>
        {
            new() { MaTC = "TC_1_1", Diem = 12 },
            new() { MaTC = "TC_1_2", Diem = 8 },
            new() { MaTC = "TC_2_1", Diem = 25 },
            new() { MaTC = "TC_3_1", Diem = 10 },
            new() { MaTC = "TC_3_2", Diem = 6 },
            new() { MaTC = "TC_4_1", Diem = 20 },
            new() { MaTC = "TC_5_1", Diem = 5 },
        }, submit: true, nowOverride: t);

        var bcs = new AuthUserInfo { UserId = "BCS_A", VaiTro = "CanSuLop", LopPhuTrach = "CNTT.K50A" };
        var cvht = new AuthUserInfo { UserId = "CVHT_A", VaiTro = "CoVanHocTap", LopPhuTrach = "CNTT.K50A" };
        var otherCvht = new AuthUserInfo { UserId = "CVHT_B", VaiTro = "CoVanHocTap", LopPhuTrach = "CNTT.K50B" };
        var cthssv = new AuthUserInfo { UserId = "CTHSSV_1", VaiTro = "ChuyenVienCTHSSV" };

        // RBTV6: Class approval without meeting minutes -> rejected
        await Assert.ThrowsAsync<BusinessException>(() => f.NqlBus.DuyetCapLopAsync(bcs, "DOT261", new() { p.MaPhieu }, "OK"));

        // Attach minutes PDF
        await f.NqlBus.UploadBienBanLopAsync(bcs, "DOT261", "BienBan.pdf", ValidPdf);

        // Add 1 valid evidence for TC_1_2 only; leave others unverified -> RBTV8 zeroes unverified required items!
        var mc = await f.McBus.ThemMinhChungAsync("SV01", p.MaPhieu, "TC_1_2", "NCKH", "nckh.pdf", ValidPdf, t);
        await f.McBus.KiemTraMinhChungAsync("CanSuLop", "CNTT.K50A", mc.MaMC, "HopLe", "Đạt");

        // Approve class
        await f.NqlBus.DuyetCapLopAsync(bcs, "DOT261", new() { p.MaPhieu }, "Đã họp lớp");
        var afterLop = await f.PhieuBus.LayChiTietPhieuAsync(p.MaPhieu);
        Assert.Equal("LopDaDuyet", afterLop.TrangThai);
        // 1.1(12) + 1.2(8, HopLe) + 2.1(25) = 45 (others required evidence without HopLe => 0 per RBTV8!)
        Assert.Equal(45, afterLop.TongDiem);

        // Wrong class CVHT rejected (RBTV6)
        await Assert.ThrowsAsync<BusinessException>(() => f.NqlBus.DuyetCapCVHTAsync(otherCvht, "DOT261", new() { p.MaPhieu }, "OK"));

        // CVHT approves
        await f.NqlBus.DuyetCapCVHTAsync(cvht, "DOT261", new() { p.MaPhieu }, "Xác nhận CVHT");
        var afterCvht = await f.PhieuBus.LayChiTietPhieuAsync(p.MaPhieu);
        Assert.Equal("CVHTDaDuyet", afterCvht.TrangThai);

        // Screen 10 reconciliation: School approves -> sheet TruongDaDuyet, period DangPhucKhao
        var count = await f.NqlBus.PheDuyetTongHopTruongAsync(cthssv, "DOT261");
        Assert.Equal(1, count);
        var afterSchool = await f.PhieuBus.LayChiTietPhieuAsync(p.MaPhieu);
        Assert.Equal("TruongDaDuyet", afterSchool.TrangThai);
        var dotAfter = await f.DotBus.LayChiTietAsync("DOT261");
        Assert.Equal("DangPhucKhao", dotAfter.TrangThai);

        // SV cannot edit after TruongDaDuyet (RBTV7)
        await Assert.ThrowsAsync<BusinessException>(() => f.PhieuBus.LuuTuDanhGiaSVAsync("SV01", "DOT261",
            new() { new() { MaTC = "TC_1_1", Diem = 10 } }, false, t));

        // SV appeals within HanKhieuNai (RBTV9)
        var appealTime = new DateTime(2026, 12, 28);
        var don = await f.DonBus.TaoDonKhieuNaiAsync("SV01", p.MaPhieu, "TC_3_1", "Bổ sung xác nhận Đoàn.", "scan.pdf", ValidPdf, appealTime);
        Assert.Equal("ChoXuLy", don.TrangThai);

        // Late appeal rejected (RBTV9)
        await Assert.ThrowsAsync<BusinessException>(() =>
            f.DonBus.TaoDonKhieuNaiAsync("SV01", p.MaPhieu, "TC_3_1", "Trễ hạn", null, null, new DateTime(2027, 1, 10)));

        // BCS cannot resolve appeal (RBTV9)
        await Assert.ThrowsAsync<BusinessException>(() =>
            f.DonBus.XuLyPhucKhaoAsync(bcs, don.MaDon, true, "OK", 10, new DateTime(2026, 12, 29)));

        // ChuyenVienCTHSSV CAN resolve appeal (reconciled rule) & updates total score + history!
        var resolved = await f.DonBus.XuLyPhucKhaoAsync(cthssv, don.MaDon, true, "Chấp nhận bổ sung 10đ mục 3.1.", 10, new DateTime(2026, 12, 29));
        Assert.Equal("DaGiaiQuyet", resolved.TrangThai);
        var finalSheet = await f.PhieuBus.LayChiTietPhieuAsync(p.MaPhieu);
        Assert.Equal(55, finalSheet.TongDiem);
        Assert.Equal("Trung bình", finalSheet.XepLoai);
        Assert.True(finalSheet.LichSuDuyet.Count >= 4);

        // Real Excel (.xlsx) & PDF (.pdf) exports work!
        var xlsx = await f.TkBus.XuatBaoCaoExcelAsync("DOT261", null, null, null);
        Assert.True(xlsx.Data.Length > 1000 && xlsx.Data[0] == (byte)'P' && xlsx.Data[1] == (byte)'K');
        var pdf = await f.TkBus.XuatBaoCaoPdfAsync("DOT261", null, null, null);
        Assert.True(pdf.Data.Length > 1000 && pdf.Data[0] == (byte)'%' && pdf.Data[1] == (byte)'P' && pdf.Data[2] == (byte)'D' && pdf.Data[3] == (byte)'F');
        var classXlsx = await f.TkBus.XuatBangDiemLopExcelAsync("CNTT.K50A", "DOT261");
        Assert.True(classXlsx.Data.Length > 1000 && classXlsx.Data[0] == (byte)'P' && classXlsx.Data[1] == (byte)'K');
    }
}
