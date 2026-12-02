# Điện Chi Nhánh – Ứng dụng Quản lý & Tính tiền điện sinh hoạt (Mô phỏng đồ án)

Ứng dụng Windows desktop xây dựng bằng **C# / WPF (.NET 10 LTS) + Microsoft Edge WebView2 (React / TypeScript / Tailwind CSS)**, **EF Core 10 (Microsoft SQL Server)** và **xUnit**, mô phỏng quy trình nghiệp vụ khép kín tại một chi nhánh điện:
`Quản lý hộ & công tơ` → `Ghi điện theo kỳ` → `Quản lý biểu giá bậc thang` → `Xem trước & Phát hành hóa đơn` → `Thu tiền` → `Báo cáo đối chiếu & In phiếu A4`.

> **Lưu ý đồ án:** Toàn bộ dữ liệu hộ mẫu (`KH001`, `KH002`, `KH003`) và bảng giá bậc thang (`2.000 / 2.500 / 3.000 đ/kWh`, VAT `10%`) được gắn nhãn **"Giá minh họa dùng cho đồ án"** và bản in ghi rõ **"PHIẾU TIỀN ĐIỆN MÔ PHỎNG"**.

---

## 1. Cấu trúc solution

- `src/DienChiNhanh.Core`: Thực thể nghiệp vụ (`12` thực thể: bổ sung `AppUser`, `AuditLog`, `MeterReplacement`), `PasswordHasher` (PBKDF2-SHA256), `TariffCalculator` (hàm thuần tính điện bậc thang & làm tròn `MidpointRounding.AwayFromZero`), `PeriodHelper`, `CurrencyFormatter`. Không phụ thuộc EF Core hay WPF.
- `src/DienChiNhanh.Data`: `AppDbContext`, `DynamicAppDbContextFactory`, `DatabaseConfig`, EF Core Migrations (`InitialCreate`, `AddStage2EnterpriseFeatures`, `AddStage3ConcurrencyRowVersion`), `DatabaseInitializer`, `RowVersionHelper`, `UpdateVersionHelper`, và 11 service (`CustomerMeterService`, `ReadingService`, `TariffService`, `InvoiceService`, `PaymentService`, `ReportService`, `DashboardService`, `AuthService`, `AuditService`, `AiAssistantService`, `MeterOcrService`).
- `src/DienChiNhanh.Api`: Máy chủ **ASP.NET Core Web API (`net10.0`)** cung cấp xác thực **JWT Bearer**, phân quyền RBAC theo vai trò, kênh đồng bộ thời gian thực **SignalR (`/hubs/branch`)**, cơ chế phát hiện xung đột `HTTP 409 Conflict` qua `RowVersion`, endpoint **AI Insights & OCR (`/api/ai/ask`, `/api/ai/ocr-meter`)**, API tra cứu công khai `/api/public/lookup` và cổng web tra cứu hóa đơn `/portal`.
- `src/DienChiNhanh.WebUI`: Giao diện React 19 + TypeScript + Tailwind CSS v4 (Đăng nhập phân quyền 4 vai trò, Tổng quan Dashboard + biểu đồ 6 kỳ, 5 màn hình nghiệp vụ, Quản trị tài khoản & Nhật ký Audit Log, Trợ lý AI Insights tiếng Việt, Quét ảnh công tơ AI/OCR kèm cảnh báo bất thường, kiểm tra cập nhật GitHub Releases + SHA-256, đổi công tơ giữa kỳ, nhập CSV hàng loạt, chuyển đổi 2 chế độ kết nối `SQL Server trực tiếp` / `Qua API Server & SignalR`), đóng gói thành 1 tệp `index.html` nhúng vào `.exe`.
- `src/DienChiNhanh.Desktop`: Ứng dụng WPF + WebView2 (`net10.0-windows`, `v4.0.0`) hỗ trợ chạy song song 2 chế độ (**DirectSql** và **ApiServer** qua `BranchApiClient` + SignalR), lưu cấu hình Gemini AI cục bộ (`%LOCALAPPDATA%\DienChiNhanh\ai-config.json`), tự động kiểm tra/tải cập nhật GitHub Releases kèm đối chiếu `SHA256SUMS.txt`, khởi động tức thì và xem trước bản in khổ A4 kèm mã VietQR (`InvoicePrintPreviewWindow`).
- `tests/DienChiNhanh.Tests`: 49 bài kiểm thử xUnit (25 unit test bảng giá/OCR/SemVer+SHA256 + 24 test tích hợp trên **Microsoft SQL Server** thật cho toàn bộ 4 giai đoạn).
- `docs/` & `.github/workflows/`: Tài liệu phân tích (`phan-tich.md`), thiết kế (`thiet-ke.md`), kịch bản demo (`demo.md`), biên bản nghiệm thu (`nghiem-thu.md`), hướng dẫn phát hành (`phat-hanh.md`), kịch bản T-SQL (`sql-server-schema.sql`) và pipeline CI/CD GitHub Actions (`ci-release.yml`).

---

## 2. Yêu cầu môi trường & Kết nối Microsoft SQL Server

- **Hệ điều hành:** Windows 10/11 (x64) có sẵn **Microsoft Edge WebView2 Runtime**.
- **Cơ sở dữ liệu:** **Microsoft SQL Server** (mặc định kết nối `Server=.;Database=DienChiNhanh;Trusted_Connection=True;TrustServerCertificate=True;`).
  - Ở lần chạy đầu tiên, ứng dụng tự tạo cơ sở dữ liệu `DienChiNhanh`, chạy toàn bộ bảng dữ liệu và nạp 3 hộ mẫu + biểu giá `01/01/2026`.
  - Bạn có thể đổi máy chủ (VD: `.\SQLEXPRESS`, `(localdb)\MSSQLLocalDB`, SQL Login `sa`...) ngay trong ứng dụng qua nút **Cấu hình SQL Server** ở góc dưới bên trái. Cấu hình được lưu tại `%LOCALAPPDATA%\DienChiNhanh\db-config.json` (hoặc truyền qua biến môi trường `DIENCHINHANH_CONNECTION_STRING`).
  - Tập lệnh tạo schema T-SQL thuần (idempotent) cũng được xuất sẵn tại `docs/sql-server-schema.sql`.
- **Chạy từ mã nguồn:** Cần [.NET 10 SDK](https://dotnet.microsoft.com/download) (`10.0.404`) và Node.js (khi sửa giao diện WebUI).
- **Chạy từ bản publish:**
  - `artifacts/publish/DienChiNhanh.Desktop.exe`: Ứng dụng Desktop độc lập (`win-x64` self-contained). Hỗ trợ chạy **DirectSql** (trực tiếp SQL Server) hoặc **ApiServer** (kết nối `DienChiNhanh.Api` qua JWT + SignalR, không cần lưu mật khẩu SQL trên máy trạm).
  - `artifacts/publish-api/DienChiNhanh.Api.exe`: Máy chủ Web API + SignalR + Cổng tra cứu khách hàng (`/portal`, mặc định lắng nghe `http://0.0.0.0:5088`).

---

## 3. Lệnh chạy, kiểm thử và đóng gói (PowerShell tại thư mục gốc)

### Đóng gói trọn bộ phát hành (`artifacts/release/` + `SHA256SUMS.txt` + Velopack nếu có `vpk`)
```powershell
powershell -ExecutionPolicy Bypass -File .\build-release.ps1
```

### Đóng gói riêng Desktop hoặc API
```powershell
powershell -ExecutionPolicy Bypass -File .\build-exe.ps1
powershell -ExecutionPolicy Bypass -File .\build-api.ps1
```

### Chạy từ mã nguồn
```powershell
dotnet restore DienChiNhanh.sln
dotnet build DienChiNhanh.sln
dotnet run --project src/DienChiNhanh.Desktop
# Hoặc chạy máy chủ API (tùy chọn):
dotnet run --project src/DienChiNhanh.Api
```

### Chạy bộ kiểm thử tự động (49 tests trên SQL Server thật)
```powershell
dotnet test DienChiNhanh.sln -c Release --verbosity normal
```
*(Nếu SQL Server trên máy không phải instance mặc định `.`, đặt biến môi trường `$env:DIENCHINHANH_TEST_SERVER=".\SQLEXPRESS"` trước khi chạy `dotnet test`.)*

### Chạy từ tệp `.exe` độc lập & Cổng tra cứu khách hàng
```powershell
# 1. Chạy Desktop (trực tiếp SQL Server hoặc nối tới API Server)
.\artifacts\publish\DienChiNhanh.Desktop.exe

# 2. (Tùy chọn nhiều máy qua API + SignalR) Chạy Web API Server & mở cổng tra cứu
.\artifacts\publish-api\DienChiNhanh.Api.exe
# Trình duyệt tra cứu hóa đơn công khai: http://localhost:5088/portal
```

---

## 4. Hướng dẫn tái hiện nhanh Ca bảo vệ `KH001` (125 kWh → 330.000 đ)

1. Mở ứng dụng (nếu muốn đặt lại dữ liệu demo ban đầu trên SQL Server, có thể xóa database `DienChiNhanh` trong SSMS rồi mở lại ứng dụng).
2. Tại màn hình **2. Ghi điện theo kỳ** (kỳ `01/2026`), chọn hộ `KH001` (**Nguyễn Văn An**, công tơ `CT-2026-0001`).
   - Quan sát **Chỉ số cũ (Chỉ đọc):** `1.250 kWh`.
3. Nhập **Chỉ số mới:** `1375` → Quan sát **Sản lượng tiêu thụ vừa tính:** `125 kWh` → Nhấn `Enter` (hoặc **Lưu nháp**).
4. Nhấn **Xem trước / Lập hóa đơn** để chuyển sang màn hình **4. Hóa đơn & thu tiền**.
5. Quan sát bảng bậc thang xem trước:
   - Bậc 1 (`1 – 50 kWh`): `50 × 2.000 đ = 100.000 đ`
   - Bậc 2 (`51 – 100 kWh`): `50 × 2.500 đ = 125.000 đ`
   - Bậc 3 (`Trên 100 kWh`): `25 × 3.000 đ = 75.000 đ`
   - Tiền trước thuế: `300.000 đ` · Thuế VAT (`10%`): `30.000 đ` · **Tổng thanh toán:** `330.000 đ`
6. Nhấn **Phát hành hóa đơn** → Xác nhận → Tắt ứng dụng và mở lại → Tra cứu lại hóa đơn kỳ `01/2026` để xác nhận dữ liệu trên SQL Server vẫn giữ nguyên.
7. Mở **5. Báo cáo đối chiếu** kỳ `01/2026` trước khi thu: Tổng sản lượng = `125 kWh`, Tổng phải thu = `330.000 đ`, Đã thu = `0 đ`, Còn nợ = `330.000 đ`.
8. Quay lại **4. Hóa đơn & thu tiền**, nhấn **Thu tiền đủ** → Mở lại **5. Báo cáo đối chiếu**: Tổng phải thu = `330.000 đ`, Đã thu = `330.000 đ`, Còn nợ = `0 đ`.
