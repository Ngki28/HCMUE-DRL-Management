# HCMUE-DRL-Management

Hệ thống **Quản lý Đánh giá Kết quả Rèn luyện Sinh viên – Trường Đại học Sư phạm TP.HCM (HCMUE)**, xây dựng bám sát đồ án **`N7_PTTKHDT.docx`**, 11 màn hình mẫu mục **3.3**, mô hình 3 lớp (**GUI – BUS – DAL**) theo **Chương 7.1 & 7.2**, kỹ thuật chỉ mục **Chương 6 (trang 28)** và chuẩn tương tác hộp thoại **Chương 8**.

---

## 1. Kiến trúc & cấu trúc thư mục

```text
HCMUE-DRL-Management/
├── database/
│   ├── QL_DiemRenLuyen_HCMUE_PostgreSQL.sql   # Schema + RBTV1–RBTV9 + index chọn lọc + dữ liệu mẫu (Neon PostgreSQL)
│   └── QL_DiemRenLuyen_HCMUE_SQLServer.sql    # Bản đối chiếu SQL Server (SSMS) khớp kiểu dữ liệu Mục 3.2
├── backend/                                   # ASP.NET Core (.NET 10, C#) - Kiến trúc 3 lớp chặt chẽ
│   ├── HCMUE.DRL.slnx
│   ├── src/
│   │   ├── HCMUE.DRL.DAL/                     # Tầng truy cập dữ liệu: DbConfig, DbInitializer, 9 lớp *DB (+ ThongBaoDB)
│   │   ├── HCMUE.DRL.BUS/                     # Tầng nghiệp vụ: 9 model Mục 3.4, *BUS, RBTV1–RBTV9, UC 2.17, ClosedXML & QuestPDF
│   │   └── HCMUE.DRL.GUI/                     # Tầng trình diễn/API: Controllers, DTOs, JWT/RBAC middleware (KHÔNG chứa SQL)
│   └── tests/
│       └── HCMUE.DRL.Tests/                   # Unit test xUnit bao phủ RBTV1–RBTV9, UC 2.17, Auth, Export Excel/PDF
├── frontend/                                  # React + Vite + TypeScript (đủ 11 màn hình Mục 3.3 + hộp thoại Chương 8)
├── .env.example
└── .gitignore
```

> **Phụ thuộc 3 lớp:** `GUI → BUS → DAL` (`GUI` không tham chiếu trực tiếp `DAL`).

---

## 2. Cơ sở dữ liệu & tài khoản demo

### 9 bảng chuẩn hóa cốt lõi (Mục 3.2.1)
1. `SinhVien`
2. `DotDanhGia`
3. `TieuChi` (5 mặt gốc I–V: 20–25–20–25–10 = 100đ; 7 tiêu chí con mặc định; hỗ trợ thêm/sửa/xóa `TieuChiCon`, `DiemThuong`, `DiemTru`)
4. `PhieuDanhGia` (lưu kèm tệp biên bản họp lớp PDF dạng `BYTEA`, giữ nguyên cột `DuongDanBienBan`)
5. `ChiTietPhieuDanhGia`
6. `MinhChungHoatDong` (có `MoTaHoatDong` nullable & lưu tệp `BYTEA`, giữ nguyên cột `DuongDan`)
7. `NguoiQuanLy` (có `MaSV` nullable liên kết Ban cán sự lớp với `Phiếu cá nhân`)
8. `LichSuDuyetPhieu`
9. `DonKhieuNai` (lưu kèm minh chứng bổ sung dạng `BYTEA`)

> Bảng phụ trợ ứng dụng `ThongBao` được thêm riêng để lưu thông báo thật cho chức năng **Nhắc SV chưa nộp** & **Gửi phản hồi SV** (UC 2.10).
> Không tạo chỉ mục đơn lẻ trên các cột `TrangThai` theo lưu ý Chương 6 (trang 28).

### Tài khoản demo (mật khẩu chung: `Hcmue@2026`)
| Vai trò | Tên đăng nhập | Họ tên / Phạm vi |
|---|---|---|
| Sinh viên | `50.01.104.081` | Ngô Gia Kiệt (Lớp `CNTT.K50A`, Khoa CNTT) |
| Ban cán sự lớp | `BCS_CNTT_K50A` | Nguyễn Minh Nhật (Phụ trách `CNTT.K50A`, liên kết SV `50.01.104.109`) |
| Cố vấn học tập | `CVHT_CNTT_K50A` | ThS. Trần Minh Hoàng (Phụ trách `CNTT.K50A`, Khoa CNTT) |
| Chuyên viên Phòng CTHSSV | `CTHSSV_01` | CN. Lê Thị Thu Hà (Toàn trường) |

---

## 3. Hướng dẫn cài đặt & chạy cục bộ

### Yêu cầu môi trường
- `.NET SDK 10`
- `Node.js 20+` (trên Windows PowerShell với `ExecutionPolicy = Restricted`, dùng `npm.cmd` / `npx.cmd`)
- Một database **Neon PostgreSQL** (hoặc PostgreSQL cục bộ)

### Bước 1: Cấu hình biến môi trường
Sao chép `.env.example` thành `.env` (tệp `.env` đã được đưa vào `.gitignore`) và điền:
```env
DATABASE_URL=postgresql://USER:PASSWORD@ep-xxx.region.aws.neon.tech/neondb?sslmode=require
JWT_SECRET=<chuoi-bi-mat-ngau-nhien-it-nhat-32-ky-tu>
```

### Bước 2: Khởi tạo CSDL & dữ liệu mẫu (không cần cài `psql`)
```powershell
Set-Location backend
dotnet run --project src/HCMUE.DRL.GUI -- --init-db
```

### Bước 3: Chạy Backend API
```powershell
Set-Location backend
dotnet run --project src/HCMUE.DRL.GUI --urls http://localhost:5080
```
Kiểm tra kết nối tại `http://localhost:5080/api/health`.

### Bước 4: Chạy Frontend (React + Vite)
```powershell
Set-Location frontend
npm.cmd install
npm.cmd run dev
```
Truy cập `http://localhost:5173`.

---

## 4. Kiểm thử & build

```powershell
# Backend build & unit tests (chạy được không cần kết nối Neon live)
Set-Location backend
dotnet build HCMUE.DRL.slnx
dotnet test HCMUE.DRL.slnx

# Frontend type-check, build & lint
Set-Location frontend
npm.cmd run build
npm.cmd run lint
```

---

## 5. Điểm nổi bật đối chiếu tiểu luận & màn hình mẫu
- **Đầy đủ 11 màn hình Mục 3.3:** `01_DangNhap` đến `11_CTHSSV_ThongKeBaoCao` theo đúng bảng màu HCMUE (`#124874`, `#0C3354`, `#F0F0F0`, `#E8F1F8`, `#D6E6F5`...).
- **Hộp thoại chuẩn Chương 8:** kiểm tra hợp lệ trước khi Thêm/Cập nhật; hộp thoại Xóa mặc định focus **`Hủy`**; hộp thoại dữ liệu chưa lưu 3 nút **`Lưu` / `Không lưu` / `Hủy`** khi chuyển mục hoặc rời màn hình.
- **Lưu trữ & xem trước tệp thật (`BYTEA`):** minh chứng (`JPG/JPEG/PNG/PDF ≤ 5 MB`), biên bản họp lớp (`PDF`), minh chứng bổ sung phúc khảo đều kiểm tra phần mở rộng, dung lượng và magic bytes.
- **Xuất báo cáo thật:** Excel (`.xlsx` qua `ClosedXML`) và PDF (`.pdf` qua `QuestPDF`) ở Màn hình 11 và xuất bảng điểm lớp Excel ở Màn hình 06.
- **Đồng bộ luồng duyệt & phúc khảo:** Màn hình 10 chuyển phiếu đã duyệt CVHT → `TruongDaDuyet` (khóa sửa SV theo RBTV7) và đợt → `DangPhucKhao` (mở nhận khiếu nại đến `HanKhieuNai` theo RBTV9). Màn hình 08 có đầy đủ `Mở đợt`, `Khóa sổ đợt`, và `Xóa đợt` có kiểm tra ràng buộc.
- **Chuyên viên CTHSSV** xử lý được phúc khảo (Màn hình 07, khớp RBTV9 & Bảng 3.29); **Ban cán sự lớp** mở được `Phiếu cá nhân` (Màn hình 02–04) qua `MaSV` liên kết.
