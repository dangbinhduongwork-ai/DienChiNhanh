# Hướng dẫn Phát hành, Tự động Cập nhật, Ký số & AI (Giai đoạn 4)

## 1. Cấu trúc gói phát hành (`artifacts/release/`)
Chạy script tại thư mục gốc bằng PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\build-release.ps1
```

Lệnh này tự động biên dịch WebUI, kiểm thử toàn bộ 49 bài kiểm thử trên SQL Server, xuất bản:
- `artifacts/release/DienChiNhanh.Desktop.exe`: Ứng dụng Desktop độc lập (`win-x64` self-contained).
- `artifacts/release/DienChiNhanh.Api.exe`: Máy chủ Web API + SignalR + Cổng tra cứu khách hàng (`/portal`).
- `artifacts/release/DienChiNhanh-win-Setup.exe`: Bộ cài đặt Windows qua Velopack (tự tạo khi máy có `vpk` hoặc trên GitHub Actions).
- `artifacts/release/SHA256SUMS.txt`: Bảng băm SHA-256 kiểm tra toàn vẹn tệp tải về.

---

## 2. Phát hành tự động lên GitHub Releases (CI/CD + Velopack)
Quy trình `.github/workflows/ci-release.yml` tự động chạy:
- Trên mỗi lần `push` / `pull_request`: build WebUI, build toàn bộ solution `.NET 10` và chạy kiểm thử đơn vị.
- Khi đẩy một tag dạng `v*` (ví dụ `git tag v4.0.0 && git push origin v4.0.0`):
  1. Đóng gói `DienChiNhanh.Desktop.exe`, `DienChiNhanh.Api.exe` và bộ cài `DienChiNhanh-win-Setup.exe` (qua `vpk`).
  2. Nếu kho GitHub đã khai báo các biến bí mật **Azure Trusted Signing** (`AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET`, `AZURE_SIGNING_ENDPOINT`, `AZURE_SIGNING_ACCOUNT`, `AZURE_CERT_PROFILE`), quy trình tự ký số các tệp `.exe` trước khi xuất bản để loại bỏ cảnh báo Windows SmartScreen.
  3. Tính `SHA256SUMS.txt` và tạo bản phát hành trên GitHub Releases (`https://github.com/dangbinhduongwork-ai/DienChiNhanh/releases`).

### Kiểm tra cập nhật trong ứng dụng Desktop
Trong thanh điều hướng bên trái (hoặc bấm `Ctrl+K` → **Kiểm tra bản cập nhật mới**), ứng dụng gọi GitHub Releases API (`repos/dangbinhduongwork-ai/DienChiNhanh/releases/latest`), so sánh phiên bản hiện tại với bản phát hành mới nhất, cho phép tải về `%LOCALAPPDATA%\DienChiNhanh\updates\` và tự đối chiếu `SHA256SUMS.txt` trước khi mở tệp cập nhật.

---

## 3. Tính năng AI Insights & OCR chỉ số công tơ
1. **Trợ lý phân tích dữ liệu chi nhánh (`07 · Trợ lý AI`):**
   - Hoạt động ngay cả khi **không có Internet / không cần API Key** (`Offline SQL`): tự phân tích câu hỏi tiếng Việt (lọc công nợ quá hạn, ngưỡng tiền `trên 200.000`, so sánh 2 kỳ, top tiêu thụ, tra cứu `KHxxx`, doanh thu theo phương thức).
   - Khi nhập **Gemini API Key** (lấy tại Google AI Studio, lưu cục bộ tại `%LOCALAPPDATA%\DienChiNhanh\ai-config.json`), hệ thống dùng số liệu SQL đã kiểm chứng kết hợp Gemini để diễn giải điều hành tự nhiên.
2. **Quét ảnh chụp công tơ (`AI/OCR` tại màn hình Ghi điện):**
   - Bấm **Quét ảnh AI** ở ô *Chỉ số mới* để chọn ảnh mặt công tơ (`.png/.jpg/.webp`).
   - Hỗ trợ đọc bằng **Gemini Vision** (khi có Gemini Key) hoặc nhận diện **Offline Heuristic** từ thông tin tệp ảnh mẫu.
   - Mọi kết quả đều qua bộ kiểm tra bất thường tự động: cảnh báo nếu nhỏ hơn chỉ số cũ, tiêu thụ tăng đột biến `> 2,5x` kỳ trước hoặc độ tin cậy `< 80%`.
