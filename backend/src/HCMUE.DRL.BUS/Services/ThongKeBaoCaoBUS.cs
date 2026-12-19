using ClosedXML.Excel;
using HCMUE.DRL.BUS.Models;
using HCMUE.DRL.BUS.Validation;
using HCMUE.DRL.DAL.Repositories;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace HCMUE.DRL.BUS.Services;

/// <summary>
/// UC 2.16 - Thống kê & xuất báo cáo Excel (.xlsx) / PDF thật.
/// </summary>
public sealed class ThongKeBaoCaoBUS
{
    private readonly IPhieuDanhGiaDB _phieuDB;
    private readonly IDotDanhGiaDB _dotDB;
    private readonly ISinhVienDB _sinhVienDB;

    static ThongKeBaoCaoBUS()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public ThongKeBaoCaoBUS(IPhieuDanhGiaDB phieuDB, IDotDanhGiaDB dotDB, ISinhVienDB sinhVienDB)
    {
        _phieuDB = phieuDB;
        _dotDB = dotDB;
        _sinhVienDB = sinhVienDB;
    }

    public async Task<ThongKeBaoCaoResult> LayThongKeAsync(
        string maDot,
        string? khoa = null,
        string? lop = null,
        string? xepLoai = null,
        CancellationToken ct = default)
    {
        var khoaFilter = string.IsNullOrWhiteSpace(khoa) || khoa == "ALL" ? null : khoa.Trim();
        var lopFilter = string.IsNullOrWhiteSpace(lop) || lop == "ALL" ? null : lop.Trim();
        var xlFilter = string.IsNullOrWhiteSpace(xepLoai) || xepLoai == "ALL" ? null : xepLoai.Trim();

        var sheets = await _phieuDB.GetByDotAsync(maDot, khoaFilter, lopFilter, ct);
        if (xlFilter is not null)
        {
            sheets = sheets.Where(s => string.Equals(s.XepLoai, xlFilter, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var total = sheets.Count;
        var avg = total > 0 ? Math.Round(sheets.Average(s => s.TongDiem), 1) : 0;

        double Pct(int cnt) => total > 0 ? Math.Round(cnt * 100.0 / total, 1) : 0;

        var xs = sheets.Count(s => s.XepLoai == "Xuất sắc");
        var tot = sheets.Count(s => s.XepLoai == "Tốt");
        var kha = sheets.Count(s => s.XepLoai == "Khá");
        var tb = sheets.Count(s => s.XepLoai == "Trung bình");
        var yeu = sheets.Count(s => s.XepLoai == "Yếu");
        var kem = sheets.Count(s => s.XepLoai == "Kém");

        var dist = new List<RankDistributionRow>
        {
            new() { XepLoai = "Xuất sắc",   ThangDiem = "90 - 100", SoSV = xs,  TyLe = Pct(xs) },
            new() { XepLoai = "Tốt",        ThangDiem = "80 - 89",  SoSV = tot, TyLe = Pct(tot) },
            new() { XepLoai = "Khá",        ThangDiem = "65 - 79",  SoSV = kha, TyLe = Pct(kha) },
            new() { XepLoai = "Trung bình", ThangDiem = "50 - 64",  SoSV = tb,  TyLe = Pct(tb) },
            new() { XepLoai = "Yếu",        ThangDiem = "35 - 49",  SoSV = yeu, TyLe = Pct(yeu) },
            new() { XepLoai = "Kém",        ThangDiem = "0 - 34",   SoSV = kem, TyLe = Pct(kem) }
        };

        var byFaculty = sheets
            .GroupBy(s => s.Khoa ?? "Khác")
            .Select(g => new FacultyReportRow
            {
                Khoa = g.Key,
                TongSV = g.Count(),
                XuatSac = g.Count(s => s.XepLoai == "Xuất sắc"),
                Tot = g.Count(s => s.XepLoai == "Tốt"),
                Kha = g.Count(s => s.XepLoai == "Khá"),
                TbYeuKem = g.Count(s => s.XepLoai is "Trung bình" or "Yếu" or "Kém"),
                DiemTB = Math.Round(g.Average(s => s.TongDiem), 1)
            })
            .OrderBy(r => r.Khoa)
            .ToList();

        return new ThongKeBaoCaoResult
        {
            TongSV = total,
            DiemTB = avg,
            PhanBoXepLoai = dist,
            TheoKhoa = byFaculty
        };
    }

    public async Task<FileDownloadDto> XuatBaoCaoExcelAsync(string maDot, string? khoa, string? lop, string? xepLoai, CancellationToken ct = default)
    {
        var dot = await _dotDB.GetByMaDotAsync(maDot, ct)
            ?? throw new BusinessException($"Không tìm thấy đợt đánh giá {maDot}.", 404);
        var stats = await LayThongKeAsync(maDot, khoa, lop, xepLoai, ct);
        if (stats.TongSV == 0)
            throw new BusinessException("Không tìm thấy dữ liệu phù hợp để xuất báo cáo (UC 2.16).", 404);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("ThongKeXepLoai");

        ws.Cell(1, 1).Value = "TRƯỜNG ĐẠI HỌC SƯ PHẠM TP. HỒ CHÍ MINH (HCMUE)";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 13;
        ws.Cell(2, 1).Value = $"BÁO CÁO THỐNG KÊ KẾT QUẢ RÈN LUYỆN – {dot.TenDot}";
        ws.Cell(2, 1).Style.Font.Bold = true;
        ws.Cell(3, 1).Value = $"Tổng số phiếu: {stats.TongSV} | Điểm trung bình: {stats.DiemTB:0.0}";

        ws.Cell(5, 1).Value = "Xếp loại";
        ws.Cell(5, 2).Value = "Thang điểm";
        ws.Cell(5, 3).Value = "Số SV";
        ws.Cell(5, 4).Value = "Tỷ lệ (%)";
        var header = ws.Range(5, 1, 5, 4);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#124874");
        header.Style.Font.FontColor = XLColor.White;

        var row = 6;
        foreach (var item in stats.PhanBoXepLoai)
        {
            ws.Cell(row, 1).Value = item.XepLoai;
            ws.Cell(row, 2).Value = item.ThangDiem;
            ws.Cell(row, 3).Value = item.SoSV;
            ws.Cell(row, 4).Value = item.TyLe;
            row++;
        }

        row += 2;
        ws.Cell(row, 1).Value = "Khoa / Đơn vị";
        ws.Cell(row, 2).Value = "Tổng SV";
        ws.Cell(row, 3).Value = "Xuất sắc";
        ws.Cell(row, 4).Value = "Tốt";
        ws.Cell(row, 5).Value = "Khá";
        ws.Cell(row, 6).Value = "TB/Yếu/Kém";
        ws.Cell(row, 7).Value = "Điểm TB";
        var h2 = ws.Range(row, 1, row, 7);
        h2.Style.Font.Bold = true;
        h2.Style.Fill.BackgroundColor = XLColor.FromHtml("#0C3354");
        h2.Style.Font.FontColor = XLColor.White;
        row++;

        foreach (var f in stats.TheoKhoa)
        {
            ws.Cell(row, 1).Value = f.Khoa;
            ws.Cell(row, 2).Value = f.TongSV;
            ws.Cell(row, 3).Value = f.XuatSac;
            ws.Cell(row, 4).Value = f.Tot;
            ws.Cell(row, 5).Value = f.Kha;
            ws.Cell(row, 6).Value = f.TbYeuKem;
            ws.Cell(row, 7).Value = f.DiemTB;
            row++;
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return new FileDownloadDto
        {
            FileName = $"BaoCao_DRL_{maDot}.xlsx",
            ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            Data = ms.ToArray()
        };
    }

    public async Task<FileDownloadDto> XuatBaoCaoPdfAsync(string maDot, string? khoa, string? lop, string? xepLoai, CancellationToken ct = default)
    {
        var dot = await _dotDB.GetByMaDotAsync(maDot, ct)
            ?? throw new BusinessException($"Không tìm thấy đợt đánh giá {maDot}.", 404);
        var stats = await LayThongKeAsync(maDot, khoa, lop, xepLoai, ct);
        if (stats.TongSV == 0)
            throw new BusinessException("Không tìm thấy dữ liệu phù hợp để xuất báo cáo PDF (UC 2.16).", 404);

        var bytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Text("TRƯỜNG ĐẠI HỌC SƯ PHẠM TP. HỒ CHÍ MINH (HCMUE)").Bold().FontSize(13).FontColor("#124874");
                    col.Item().Text($"BÁO CÁO THỐNG KÊ KẾT QUẢ RÈN LUYỆN – {dot.TenDot}").Bold().FontSize(11);
                    col.Item().Text($"Tổng số phiếu: {stats.TongSV} | Điểm trung bình: {stats.DiemTB:0.0} | Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(9).FontColor("#52606D");
                    col.Item().PaddingTop(6).LineHorizontal(1).LineColor("#124874");
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Item().PaddingBottom(6).Text("1. Bảng phân bố theo Xếp loại rèn luyện").Bold().FontColor("#0C3354");
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(2);
                            c.RelativeColumn(1.5f);
                            c.RelativeColumn(1);
                            c.RelativeColumn(1);
                        });
                        table.Header(h =>
                        {
                            foreach (var txt in new[] { "Xếp loại", "Thang điểm", "Số SV", "Tỷ lệ (%)" })
                                h.Cell().Background("#124874").Padding(5).Text(txt).Bold().FontColor(Colors.White);
                        });
                        foreach (var r in stats.PhanBoXepLoai)
                        {
                            table.Cell().BorderBottom(0.5f).BorderColor("#CBD5E1").Padding(4).Text(r.XepLoai);
                            table.Cell().BorderBottom(0.5f).BorderColor("#CBD5E1").Padding(4).Text(r.ThangDiem);
                            table.Cell().BorderBottom(0.5f).BorderColor("#CBD5E1").Padding(4).AlignRight().Text(r.SoSV.ToString());
                            table.Cell().BorderBottom(0.5f).BorderColor("#CBD5E1").Padding(4).AlignRight().Text($"{r.TyLe:0.0}%");
                        }
                    });

                    col.Item().PaddingTop(14).PaddingBottom(6).Text("2. Chi tiết xếp loại theo Khoa / Đơn vị").Bold().FontColor("#0C3354");
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(2.6f);
                            c.RelativeColumn(0.9f);
                            c.RelativeColumn(0.9f);
                            c.RelativeColumn(0.9f);
                            c.RelativeColumn(0.9f);
                            c.RelativeColumn(1.1f);
                            c.RelativeColumn(0.9f);
                        });
                        table.Header(h =>
                        {
                            foreach (var txt in new[] { "Khoa", "Tổng", "XS", "Tốt", "Khá", "TB/Y/K", "ĐTB" })
                                h.Cell().Background("#0C3354").Padding(4).Text(txt).Bold().FontColor(Colors.White).FontSize(9);
                        });
                        foreach (var f in stats.TheoKhoa)
                        {
                            table.Cell().BorderBottom(0.5f).BorderColor("#CBD5E1").Padding(4).Text(f.Khoa).FontSize(9);
                            table.Cell().BorderBottom(0.5f).BorderColor("#CBD5E1").Padding(4).AlignRight().Text(f.TongSV.ToString()).FontSize(9);
                            table.Cell().BorderBottom(0.5f).BorderColor("#CBD5E1").Padding(4).AlignRight().Text(f.XuatSac.ToString()).FontSize(9);
                            table.Cell().BorderBottom(0.5f).BorderColor("#CBD5E1").Padding(4).AlignRight().Text(f.Tot.ToString()).FontSize(9);
                            table.Cell().BorderBottom(0.5f).BorderColor("#CBD5E1").Padding(4).AlignRight().Text(f.Kha.ToString()).FontSize(9);
                            table.Cell().BorderBottom(0.5f).BorderColor("#CBD5E1").Padding(4).AlignRight().Text(f.TbYeuKem.ToString()).FontSize(9);
                            table.Cell().BorderBottom(0.5f).BorderColor("#CBD5E1").Padding(4).AlignRight().Text($"{f.DiemTB:0.0}").FontSize(9);
                        }
                    });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Hệ thống Quản lý Điểm rèn luyện HCMUE – Trang ").FontSize(8).FontColor("#64748B");
                    x.CurrentPageNumber().FontSize(8);
                    x.Span(" / ").FontSize(8);
                    x.TotalPages().FontSize(8);
                });
            });
        }).GeneratePdf();

        return new FileDownloadDto
        {
            FileName = $"BaoCao_DRL_{maDot}.pdf",
            ContentType = "application/pdf",
            Data = bytes
        };
    }

    public async Task<FileDownloadDto> XuatBangDiemLopExcelAsync(string lop, string maDot, CancellationToken ct = default)
    {
        var dot = await _dotDB.GetByMaDotAsync(maDot, ct)
            ?? throw new BusinessException($"Không tìm thấy đợt đánh giá {maDot}.", 404);
        var students = await _sinhVienDB.GetByLopAsync(lop, ct);
        var sheets = (await _phieuDB.GetByDotAsync(maDot, null, lop, ct))
            .ToDictionary(s => s.MaSV, StringComparer.OrdinalIgnoreCase);

        using var wb = new XLWorkbook();
        var safeLop = SanitizeWorksheetName($"BangDiem_{lop}");
        var ws = wb.Worksheets.Add(safeLop);

        ws.Cell(1, 1).Value = $"BẢNG ĐIỂM RÈN LUYỆN LỚP {lop} – {dot.TenDot}";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 13;

        string[] headers = { "MSSV", "Họ và tên", "SV tự chấm", "Lớp duyệt", "CVHT duyệt", "Tổng điểm", "Xếp loại", "Trạng thái" };
        for (var i = 0; i < headers.Length; i++)
        {
            var c = ws.Cell(3, i + 1);
            c.Value = headers[i];
            c.Style.Font.Bold = true;
            c.Style.Fill.BackgroundColor = XLColor.FromHtml("#124874");
            c.Style.Font.FontColor = XLColor.White;
        }

        var row = 4;
        foreach (var sv in students)
        {
            sheets.TryGetValue(sv.MaSV, out var p);
            ws.Cell(row, 1).Value = sv.MaSV;
            ws.Cell(row, 2).Value = sv.HoTen;
            ws.Cell(row, 3).Value = p?.DiemSVTuCham ?? 0;
            ws.Cell(row, 4).Value = p?.DiemLopDuyet?.ToString("0.##") ?? "-";
            ws.Cell(row, 5).Value = p?.DiemCVHTDuyet?.ToString("0.##") ?? "-";
            ws.Cell(row, 6).Value = p?.TongDiem ?? 0;
            ws.Cell(row, 7).Value = p?.XepLoai ?? "Chưa nộp";
            ws.Cell(row, 8).Value = p?.TrangThai ?? "ChuaNop";
            row++;
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return new FileDownloadDto
        {
            FileName = $"BangDiem_{lop}_{maDot}.xlsx",
            ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            Data = ms.ToArray()
        };
    }

    private static string SanitizeWorksheetName(string name)
    {
        var invalid = new[] { '\\', '/', '?', '*', '[', ']', ':' };
        var cleaned = name;
        foreach (var ch in invalid)
            cleaned = cleaned.Replace(ch, '_');
        cleaned = cleaned.Trim().Trim('\'');
        if (string.IsNullOrWhiteSpace(cleaned))
            cleaned = "BangDiem";
        return cleaned.Length > 31 ? cleaned[..31] : cleaned;
    }
}
