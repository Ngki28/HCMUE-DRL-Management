using HCMUE.DRL.DAL.Records;
using HCMUE.DRL.DAL.Repositories;

namespace HCMUE.DRL.Tests;

internal sealed class FakeStore
{
    public List<SinhVienRecord> SinhViens { get; } = new();
    public List<NguoiQuanLyRecord> NguoiQuanLys { get; } = new();
    public List<DotDanhGiaRecord> Dots { get; } = new();
    public List<TieuChiRecord> TieuChis { get; } = new();
    public List<PhieuDanhGiaRecord> Phieus { get; } = new();
    public List<ChiTietPhieuDanhGiaRecord> ChiTiets { get; } = new();
    public List<MinhChungHoatDongRecord> MinhChungs { get; } = new();
    public Dictionary<int, byte[]> MinhChungFiles { get; } = new();
    public Dictionary<int, byte[]> BienBanFiles { get; } = new();
    public List<LichSuDuyetPhieuRecord> LichSus { get; } = new();
    public List<DonKhieuNaiRecord> Dons { get; } = new();
    public Dictionary<int, byte[]> DonFiles { get; } = new();
    public List<ThongBaoRecord> ThongBaos { get; } = new();
    public int NextPhieuId = 1;
    public int NextMcId = 1;
    public int NextLsId = 1;
    public int NextDonId = 1;
    public int NextCtId = 1;
    public int NextTbId = 1;
}

internal sealed class FakeSinhVienDB(FakeStore s) : ISinhVienDB
{
    public Task<SinhVienRecord?> GetByMaSVAsync(string maSV, CancellationToken ct = default) =>
        Task.FromResult(s.SinhViens.FirstOrDefault(x => x.MaSV == maSV));
    public Task<List<SinhVienRecord>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult(s.SinhViens.ToList());
    public Task<List<SinhVienRecord>> GetByLopAsync(string lop, CancellationToken ct = default) =>
        Task.FromResult(s.SinhViens.Where(x => x.Lop == lop).ToList());
    public Task<bool> UpdatePasswordHashAsync(string maSV, string newHash, CancellationToken ct = default)
    {
        var sv = s.SinhViens.FirstOrDefault(x => x.MaSV == maSV);
        if (sv is null) return Task.FromResult(false);
        sv.MatKhauHash = newHash;
        return Task.FromResult(true);
    }
}

internal sealed class FakeNguoiQuanLyDB(FakeStore s) : INguoiQuanLyDB
{
    public Task<NguoiQuanLyRecord?> GetByMaNQLAsync(string maNQL, CancellationToken ct = default) =>
        Task.FromResult(s.NguoiQuanLys.FirstOrDefault(x => x.MaNQL == maNQL));
    public Task<List<NguoiQuanLyRecord>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult(s.NguoiQuanLys.ToList());
    public Task<bool> UpdatePasswordHashAsync(string maNQL, string newHash, CancellationToken ct = default)
    {
        var n = s.NguoiQuanLys.FirstOrDefault(x => x.MaNQL == maNQL);
        if (n is null) return Task.FromResult(false);
        n.MatKhauHash = newHash;
        return Task.FromResult(true);
    }
}

internal sealed class FakeDotDanhGiaDB(FakeStore s) : IDotDanhGiaDB
{
    public Task<List<DotDanhGiaRecord>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult(s.Dots.ToList());
    public Task<DotDanhGiaRecord?> GetByMaDotAsync(string maDot, CancellationToken ct = default) =>
        Task.FromResult(s.Dots.FirstOrDefault(x => x.MaDot == maDot));
    public Task<bool> ExistsHocKyNamHocAsync(int hocKy, string namHoc, string? excludeMaDot = null, CancellationToken ct = default) =>
        Task.FromResult(s.Dots.Any(x => x.HocKy == hocKy && x.NamHoc == namHoc && (excludeMaDot is null || x.MaDot != excludeMaDot)));
    public Task<int> CountPhieuInDotAsync(string maDot, CancellationToken ct = default) =>
        Task.FromResult(s.Phieus.Count(x => x.MaDot == maDot));
    public Task InsertAsync(DotDanhGiaRecord dot, CancellationToken ct = default) { s.Dots.Add(dot); return Task.CompletedTask; }
    public Task UpdateAsync(DotDanhGiaRecord dot, CancellationToken ct = default)
    {
        var idx = s.Dots.FindIndex(x => x.MaDot == dot.MaDot);
        if (idx >= 0) s.Dots[idx] = dot;
        return Task.CompletedTask;
    }
    public Task UpdateTrangThaiAsync(string maDot, string trangThai, CancellationToken ct = default)
    {
        var d = s.Dots.First(x => x.MaDot == maDot);
        d.TrangThai = trangThai;
        return Task.CompletedTask;
    }
    public Task DeleteAsync(string maDot, CancellationToken ct = default)
    {
        s.Dots.RemoveAll(x => x.MaDot == maDot);
        return Task.CompletedTask;
    }
}

internal sealed class FakeTieuChiDB(FakeStore s) : ITieuChiDB
{
    public Task<List<TieuChiRecord>> GetAllAsync(bool onlyActive = false, CancellationToken ct = default) =>
        Task.FromResult((onlyActive ? s.TieuChis.Where(x => x.TrangThai) : s.TieuChis).ToList());
    public Task<TieuChiRecord?> GetByMaTCAsync(string maTC, CancellationToken ct = default) =>
        Task.FromResult(s.TieuChis.FirstOrDefault(x => x.MaTC == maTC));
    public Task<bool> IsReferencedAsync(string maTC, CancellationToken ct = default) =>
        Task.FromResult(
            s.TieuChis.Any(x => x.MaTCCha == maTC) ||
            s.ChiTiets.Any(x => x.MaTC == maTC) ||
            s.MinhChungs.Any(x => x.MaTC == maTC) ||
            s.Dons.Any(x => x.MaTC == maTC));
    public Task InsertAsync(TieuChiRecord tc, CancellationToken ct = default) { s.TieuChis.Add(tc); return Task.CompletedTask; }
    public Task UpdateAsync(TieuChiRecord tc, CancellationToken ct = default)
    {
        var idx = s.TieuChis.FindIndex(x => x.MaTC == tc.MaTC);
        if (idx >= 0) s.TieuChis[idx] = tc;
        return Task.CompletedTask;
    }
    public Task DeleteAsync(string maTC, CancellationToken ct = default) { s.TieuChis.RemoveAll(x => x.MaTC == maTC); return Task.CompletedTask; }
}

internal sealed class FakePhieuDanhGiaDB(FakeStore s) : IPhieuDanhGiaDB
{
    private PhieuDanhGiaRecord Hydrate(PhieuDanhGiaRecord p)
    {
        var sv = s.SinhViens.FirstOrDefault(x => x.MaSV == p.MaSV);
        var d = s.Dots.FirstOrDefault(x => x.MaDot == p.MaDot);
        return new PhieuDanhGiaRecord
        {
            MaPhieu = p.MaPhieu, MaSV = p.MaSV, HoTenSV = sv?.HoTen, Lop = sv?.Lop, Khoa = sv?.Khoa,
            MaDot = p.MaDot, TenDot = d?.TenDot, TrangThaiDot = d?.TrangThai,
            NgayBatDau = d?.NgayBatDau, NgayKetThuc = d?.NgayKetThuc, HanKhieuNai = d?.HanKhieuNai,
            NgayNop = p.NgayNop, DiemSVTuCham = p.DiemSVTuCham, DiemLopDuyet = p.DiemLopDuyet,
            DiemCVHTDuyet = p.DiemCVHTDuyet, DiemTruongDuyet = p.DiemTruongDuyet,
            TongDiem = p.TongDiem, XepLoai = p.XepLoai, TrangThai = p.TrangThai,
            DuongDanBienBan = p.DuongDanBienBan, BienBanTenTep = p.BienBanTenTep,
            BienBanDungLuongKB = p.BienBanDungLuongKB, CoDuLieuBienBan = s.BienBanFiles.ContainsKey(p.MaPhieu)
        };
    }

    public Task<PhieuDanhGiaRecord?> GetByIdAsync(int maPhieu, CancellationToken ct = default)
    {
        var p = s.Phieus.FirstOrDefault(x => x.MaPhieu == maPhieu);
        return Task.FromResult(p is null ? null : Hydrate(p));
    }
    public Task<PhieuDanhGiaRecord?> GetBySinhVienAndDotAsync(string maSV, string maDot, CancellationToken ct = default)
    {
        var p = s.Phieus.FirstOrDefault(x => x.MaSV == maSV && x.MaDot == maDot);
        return Task.FromResult(p is null ? null : Hydrate(p));
    }
    public Task<List<PhieuDanhGiaRecord>> GetBySinhVienAsync(string maSV, CancellationToken ct = default) =>
        Task.FromResult(s.Phieus.Where(x => x.MaSV == maSV).Select(Hydrate).ToList());
    public Task<List<PhieuDanhGiaRecord>> GetByDotAsync(string maDot, string? khoa = null, string? lop = null, CancellationToken ct = default)
    {
        var q = s.Phieus.Where(x => x.MaDot == maDot).Select(Hydrate);
        if (khoa is not null) q = q.Where(x => x.Khoa == khoa);
        if (lop is not null) q = q.Where(x => x.Lop == lop);
        return Task.FromResult(q.ToList());
    }
    public Task<int> InsertAsync(PhieuDanhGiaRecord phieu, CancellationToken ct = default)
    {
        if (s.Phieus.Any(x => x.MaSV == phieu.MaSV && x.MaDot == phieu.MaDot))
            throw new InvalidOperationException("Duplicate (MaSV, MaDot) violates RBTV2");
        phieu.MaPhieu = s.NextPhieuId++;
        s.Phieus.Add(phieu);
        return Task.FromResult(phieu.MaPhieu);
    }
    public Task UpdateScoresAndStatusAsync(PhieuDanhGiaRecord phieu, CancellationToken ct = default)
    {
        var target = s.Phieus.First(x => x.MaPhieu == phieu.MaPhieu);
        target.NgayNop = phieu.NgayNop;
        target.DiemSVTuCham = phieu.DiemSVTuCham;
        target.DiemLopDuyet = phieu.DiemLopDuyet;
        target.DiemCVHTDuyet = phieu.DiemCVHTDuyet;
        target.DiemTruongDuyet = phieu.DiemTruongDuyet;
        target.TongDiem = phieu.TongDiem;
        target.XepLoai = phieu.XepLoai;
        target.TrangThai = phieu.TrangThai;
        target.DuongDanBienBan = phieu.DuongDanBienBan;
        return Task.CompletedTask;
    }
    public Task UpdateBienBanAsync(int maPhieu, string duongDan, string tenTep, int dungLuongKB, byte[] data, CancellationToken ct = default)
    {
        var target = s.Phieus.First(x => x.MaPhieu == maPhieu);
        target.DuongDanBienBan = duongDan;
        target.BienBanTenTep = tenTep;
        target.BienBanDungLuongKB = dungLuongKB;
        s.BienBanFiles[maPhieu] = data;
        return Task.CompletedTask;
    }
    public Task<FilePayloadRecord?> GetBienBanFileAsync(int maPhieu, CancellationToken ct = default)
    {
        if (!s.BienBanFiles.TryGetValue(maPhieu, out var data)) return Task.FromResult<FilePayloadRecord?>(null);
        var p = s.Phieus.First(x => x.MaPhieu == maPhieu);
        return Task.FromResult<FilePayloadRecord?>(new FilePayloadRecord { TenTep = p.BienBanTenTep ?? "bb.pdf", DinhDang = "PDF", DuLieu = data });
    }
}

internal sealed class FakeChiTietDB(FakeStore s) : IChiTietPhieuDanhGiaDB
{
    private ChiTietPhieuDanhGiaRecord Hydrate(ChiTietPhieuDanhGiaRecord ct)
    {
        var tc = s.TieuChis.First(x => x.MaTC == ct.MaTC);
        return new ChiTietPhieuDanhGiaRecord
        {
            MaChiTiet = ct.MaChiTiet, MaPhieu = ct.MaPhieu, MaTC = tc.MaTC, MaTCCha = tc.MaTCCha,
            MaHienThi = tc.MaHienThi, TenTC = tc.TenTC, LoaiTieuChi = tc.LoaiTieuChi,
            DiemToiThieu = tc.DiemToiThieu, DiemToiDa = tc.DiemToiDa, YeuCauMinhChung = tc.YeuCauMinhChung,
            DiemSVTuCham = ct.DiemSVTuCham, DiemLopDuyet = ct.DiemLopDuyet, DiemCVHTDuyet = ct.DiemCVHTDuyet,
            GhiChu = ct.GhiChu,
            SoMinhChung = s.MinhChungs.Count(m => m.MaPhieu == ct.MaPhieu && m.MaTC == ct.MaTC),
            SoMinhChungHopLe = s.MinhChungs.Count(m => m.MaPhieu == ct.MaPhieu && m.MaTC == ct.MaTC && m.TrangThaiKiemTra == "HopLe")
        };
    }

    public Task<List<ChiTietPhieuDanhGiaRecord>> GetByPhieuAsync(int maPhieu, CancellationToken ct = default) =>
        Task.FromResult(s.ChiTiets.Where(x => x.MaPhieu == maPhieu).Select(Hydrate).ToList());
    public Task<ChiTietPhieuDanhGiaRecord?> GetByPhieuAndTCAsync(int maPhieu, string maTC, CancellationToken ct = default)
    {
        var c = s.ChiTiets.FirstOrDefault(x => x.MaPhieu == maPhieu && x.MaTC == maTC);
        return Task.FromResult(c is null ? null : Hydrate(c));
    }
    public Task UpsertAsync(int maPhieu, string maTC, double diemSVTuCham, double? diemLopDuyet, double? diemCVHTDuyet, string? ghiChu, CancellationToken ct = default)
    {
        var ex = s.ChiTiets.FirstOrDefault(x => x.MaPhieu == maPhieu && x.MaTC == maTC);
        if (ex is null)
            s.ChiTiets.Add(new ChiTietPhieuDanhGiaRecord { MaChiTiet = s.NextCtId++, MaPhieu = maPhieu, MaTC = maTC, DiemSVTuCham = diemSVTuCham, DiemLopDuyet = diemLopDuyet, DiemCVHTDuyet = diemCVHTDuyet, GhiChu = ghiChu });
        else
        {
            ex.DiemSVTuCham = diemSVTuCham;
            ex.DiemLopDuyet = diemLopDuyet;
            ex.DiemCVHTDuyet = diemCVHTDuyet;
            ex.GhiChu = ghiChu;
        }
        return Task.CompletedTask;
    }
}

internal sealed class FakeMinhChungDB(FakeStore s) : IMinhChungHoatDongDB
{
    public Task<List<MinhChungHoatDongRecord>> GetByPhieuAsync(int maPhieu, string? maTC = null, CancellationToken ct = default)
    {
        var q = s.MinhChungs.Where(x => x.MaPhieu == maPhieu);
        if (maTC is not null) q = q.Where(x => x.MaTC == maTC);
        return Task.FromResult(q.ToList());
    }
    public Task<MinhChungHoatDongRecord?> GetByIdAsync(int maMC, CancellationToken ct = default) =>
        Task.FromResult(s.MinhChungs.FirstOrDefault(x => x.MaMC == maMC));
    public Task<FilePayloadRecord?> GetFileAsync(int maMC, CancellationToken ct = default)
    {
        if (!s.MinhChungFiles.TryGetValue(maMC, out var data)) return Task.FromResult<FilePayloadRecord?>(null);
        var m = s.MinhChungs.First(x => x.MaMC == maMC);
        return Task.FromResult<FilePayloadRecord?>(new FilePayloadRecord { TenTep = m.TenTep, DinhDang = m.DinhDang, DuLieu = data });
    }
    public Task<int> InsertAsync(MinhChungHoatDongRecord mc, byte[]? fileData, CancellationToken ct = default)
    {
        mc.MaMC = s.NextMcId++;
        mc.CoDuLieuTep = fileData is not null;
        s.MinhChungs.Add(mc);
        if (fileData is not null) s.MinhChungFiles[mc.MaMC] = fileData;
        return Task.FromResult(mc.MaMC);
    }
    public Task ReplaceFileAsync(int maMC, string tenTep, string duongDan, string dinhDang, int dungLuongKB, byte[] fileData, string? moTaHoatDong, CancellationToken ct = default)
    {
        var m = s.MinhChungs.First(x => x.MaMC == maMC);
        m.TenTep = tenTep; m.DuongDan = duongDan; m.DinhDang = dinhDang; m.DungLuongKB = dungLuongKB;
        m.MoTaHoatDong = moTaHoatDong ?? m.MoTaHoatDong;
        m.TrangThaiKiemTra = "ChoKiemTra"; m.GhiChuKiemTra = null; m.CoDuLieuTep = true;
        s.MinhChungFiles[maMC] = fileData;
        return Task.CompletedTask;
    }
    public Task UpdateReviewAsync(int maMC, string trangThaiKiemTra, string? ghiChuKiemTra, CancellationToken ct = default)
    {
        var m = s.MinhChungs.First(x => x.MaMC == maMC);
        m.TrangThaiKiemTra = trangThaiKiemTra; m.GhiChuKiemTra = ghiChuKiemTra;
        return Task.CompletedTask;
    }
    public Task DeleteAsync(int maMC, CancellationToken ct = default)
    {
        s.MinhChungs.RemoveAll(x => x.MaMC == maMC);
        s.MinhChungFiles.Remove(maMC);
        return Task.CompletedTask;
    }
    public Task<bool> HasValidEvidenceAsync(int maPhieu, string maTC, CancellationToken ct = default) =>
        Task.FromResult(s.MinhChungs.Any(m => m.MaPhieu == maPhieu && m.MaTC == maTC && m.TrangThaiKiemTra == "HopLe"));
}

internal sealed class FakeLichSuDB(FakeStore s) : ILichSuDuyetPhieuDB
{
    public Task<List<LichSuDuyetPhieuRecord>> GetByPhieuAsync(int maPhieu, CancellationToken ct = default) =>
        Task.FromResult(s.LichSus.Where(x => x.MaPhieu == maPhieu).ToList());
    public Task InsertAsync(LichSuDuyetPhieuRecord ls, CancellationToken ct = default)
    {
        ls.MaLichSuDuyet = s.NextLsId++;
        s.LichSus.Add(ls);
        return Task.CompletedTask;
    }
}

internal sealed class FakeDonKhieuNaiDB(FakeStore s) : IDonKhieuNaiDB
{
    private DonKhieuNaiRecord Hydrate(DonKhieuNaiRecord d)
    {
        var sv = s.SinhViens.FirstOrDefault(x => x.MaSV == d.MaSV);
        d.HoTenSV = sv?.HoTen;
        d.Lop = sv?.Lop;
        d.CoDuLieuMinhChung = s.DonFiles.ContainsKey(d.MaDon);
        return d;
    }

    public Task<List<DonKhieuNaiRecord>> GetBySinhVienAsync(string maSV, CancellationToken ct = default) =>
        Task.FromResult(s.Dons.Where(x => x.MaSV == maSV).Select(Hydrate).ToList());
    public Task<List<DonKhieuNaiRecord>> GetForManagerAsync(string? lopPhuTrach, string? trangThai = null, CancellationToken ct = default)
    {
        var q = s.Dons.Select(Hydrate);
        if (lopPhuTrach is not null) q = q.Where(x => x.Lop == lopPhuTrach);
        if (trangThai is not null) q = q.Where(x => x.TrangThai == trangThai);
        return Task.FromResult(q.ToList());
    }
    public Task<DonKhieuNaiRecord?> GetByIdAsync(int maDon, CancellationToken ct = default)
    {
        var d = s.Dons.FirstOrDefault(x => x.MaDon == maDon);
        return Task.FromResult(d is null ? null : Hydrate(d));
    }
    public Task<FilePayloadRecord?> GetFileAsync(int maDon, CancellationToken ct = default)
    {
        if (!s.DonFiles.TryGetValue(maDon, out var data)) return Task.FromResult<FilePayloadRecord?>(null);
        var d = s.Dons.First(x => x.MaDon == maDon);
        return Task.FromResult<FilePayloadRecord?>(new FilePayloadRecord { TenTep = d.MinhChungTenTep ?? "mc.pdf", DinhDang = d.MinhChungDinhDang ?? "PDF", DuLieu = data });
    }
    public Task<int> InsertAsync(DonKhieuNaiRecord don, byte[]? fileData, CancellationToken ct = default)
    {
        don.MaDon = s.NextDonId++;
        s.Dons.Add(don);
        if (fileData is not null) s.DonFiles[don.MaDon] = fileData;
        return Task.FromResult(don.MaDon);
    }
    public Task UpdateResolutionAsync(int maDon, string maNQL, string trangThai, string ketQuaXuLy, DateTime ngayXuLy, CancellationToken ct = default)
    {
        var d = s.Dons.First(x => x.MaDon == maDon);
        d.MaNQL = maNQL; d.TrangThai = trangThai; d.KetQuaXuLy = ketQuaXuLy; d.NgayXuLy = ngayXuLy;
        return Task.CompletedTask;
    }
}

internal sealed class FakeThongBaoDB(FakeStore s) : IThongBaoDB
{
    public Task<List<ThongBaoRecord>> GetBySinhVienAsync(string maSV, CancellationToken ct = default) =>
        Task.FromResult(s.ThongBaos.Where(x => x.MaSV == maSV).ToList());
    public Task InsertAsync(ThongBaoRecord tb, CancellationToken ct = default)
    {
        tb.MaTB = s.NextTbId++;
        s.ThongBaos.Add(tb);
        return Task.CompletedTask;
    }
    public Task MarkReadAsync(int maTB, string maSV, CancellationToken ct = default)
    {
        var t = s.ThongBaos.FirstOrDefault(x => x.MaTB == maTB && x.MaSV == maSV);
        if (t is not null) t.DaDoc = true;
        return Task.CompletedTask;
    }
    public Task MarkAllReadAsync(string maSV, CancellationToken ct = default)
    {
        foreach (var t in s.ThongBaos.Where(x => x.MaSV == maSV)) t.DaDoc = true;
        return Task.CompletedTask;
    }
}
