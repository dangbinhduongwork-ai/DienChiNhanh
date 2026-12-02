# Biên bản Nghiệm thu & Truy vết Yêu cầu – Điện Chi Nhánh

## 1. Kết quả kiểm tra tự động đã quan sát

Tất cả các lệnh dưới đây được chạy trực tiếp tại thư mục gốc `E:\30.my\DienChiNhanh` với `.NET SDK 10.0.404` và **Microsoft SQL Server** thật (`build-exe.ps1`):

| Lệnh đã chạy | Kết quả quan sát thực tế |
|---|---|
| `npm run build` (`src/DienChiNhanh.WebUI`) | Đóng gói giao diện React/Tailwind vào 1 tệp `Assets/webui/index.html` (`466.96 kB`) |
| `dotnet build DienChiNhanh.sln -c Release` | `Build succeeded. 0 Warning(s), 0 Error(s)` |
| `dotnet test DienChiNhanh.sln -c Release --no-build --verbosity normal` | `Total: 49, Passed: 49, Failed: 0, Skipped: 0` (chạy trên SQL Server thật qua tất cả 4 giai đoạn) |
| `build-release.ps1` | Xuất bản `DienChiNhanh.Desktop.exe` (`win-x64`), `DienChiNhanh.Api.exe` (`win-x64`) và `SHA256SUMS.txt` tại `artifacts/release/` |

---

## 2. Bảng truy vết: Yêu cầu → Màn hình → Kiểm thử → Kết quả

> **Nguyên tắc ghi nhận:** Các dòng dùng kiểm thử xUnit hoặc build/publish phản ánh đúng kết quả đã chạy trên SQL Server thật. Các thao tác **tương tác giao diện WebView2 và hộp thoại in `PrintDialog`** được kiểm tra khởi động tự động (`ALIVE=True`) và liệt kê trong mục 4 để kiểm tra thủ công đầy đủ trên Windows.

| Mã | Yêu cầu nghiệp vụ | Màn hình (`WebUI` / `WPF`) | Kiểm thử tự động (`tests/DienChiNhanh.Tests`) | Kết quả tầng nghiệp vụ/DB | Trạng thái UI/In tương tác |
|---|---|---|---|---|---|
| `FR-01` | Thêm, sửa, tìm hộ & công tơ (mã, tên, sê-ri duy nhất) | `CustomersView` | `WorkflowIntegrationTests` (tạo `KH010`, sửa tên `KH001`), `CustomerMeterService` | Đạt (SQL Server) | Cần kiểm tra thủ công trên Windows |
| `FR-02` | Ngừng sử dụng thay xóa khi có lịch sử | `CustomersView` | `WorkflowIntegrationTests.ReportService_WithOnePaidAndOneUnpaidInvoice_...` | Đạt (SQL Server) | Cần kiểm tra thủ công trên Windows |
| `FR-03` | Phiên bản giá đầu tháng, chặn trùng ngày | `TariffsView` | `WorkflowIntegrationTests.SnapshotAndTariffLock_...` | Đạt (SQL Server) | Cần kiểm tra thủ công trên Windows |
| `FR-04` | Khóa sửa biểu giá đã phát hành hóa đơn | `TariffsView` | `WorkflowIntegrationTests.SnapshotAndTariffLock_...` | Đạt (SQL Server) | Cần kiểm tra thủ công trên Windows |
| `FR-05` | Chỉ số cũ: kỳ đầu từ `InitialIndex`, kỳ sau từ kỳ trước đã phát hành; thiếu kỳ báo chính xác kỳ thiếu | `ReadingsView` | `InvoiceIntegrationTests` (`KH001` 1250), `WorkflowIntegrationTests.SaveDraftReading_MissingOrDraftPreviousPeriod_...` | Đạt (SQL Server) | Cần kiểm tra thủ công trên Windows |
| `FR-06` | Lưu nháp (1 bản ghi/công tơ/kỳ), chặn mới < cũ, cấm sửa sau phát hành | `ReadingsView` | `TariffCalculatorTests` (âm), `InvoiceIntegrationTests` (`Status = Issued`), `ReadingService` | Đạt (SQL Server) | Cần kiểm tra thủ công trên Windows |
| `FR-07` | Chọn giá `EffectiveFrom <= đầu kỳ`; thiếu giá giữ nháp & nêu lý do | `InvoicesView` | `WorkflowIntegrationTests.PreviewAndIssue_MissingApplicableTariff_...` | Đạt (SQL Server) | Cần kiểm tra thủ công trên Windows |
| `FR-08` | Xem trước theo bậc dùng chung `TariffCalculator`, khớp bảng 9 mốc & làm tròn `0,5 đ` | `InvoicesView` | `TariffCalculatorTests` (22 unit test: 9 mốc `0..125`, `0,5`/`2,5`, biểu lỗi) | Đạt (Unit Test) | Cần kiểm tra thủ công trên Windows |
| `FR-09` | Phát hành trong 1 transaction (snapshot + khóa chỉ số), chống trùng, rollback & phát hành hàng loạt | `InvoicesView` | `InvoiceIntegrationTests` (4 test) + `WorkflowIntegrationTests` + `Stage1FeatureTests` (`IssueAllDraftsInPeriodAsync`) | Đạt (SQL Server) | Cần kiểm tra thủ công trên Windows |
| `FR-10` | Thu toàn bộ (kể cả `0 đ`), tối đa 1 lần thu, chặn thu trùng | `InvoicesView` | `WorkflowIntegrationTests.Payment_RecordTwiceAndZeroVndInvoice_...` | Đạt (SQL Server) | Cần kiểm tra thủ công trên Windows |
| `FR-11` | Tổng quan (biểu đồ 6 kỳ, cảnh báo bất thường) & Báo cáo đối chiếu + xuất CSV Excel | `DashboardView`, `ReportsView` | `WorkflowIntegrationTests.ReportService_...` + `Stage1FeatureTests.DashboardService_GetOverviewAsync_...` | Đạt (SQL Server) | Cần kiểm tra thủ công trên Windows |
| `FR-12` | Xem trước & In phiếu A4 `"PHIẾU TIỀN ĐIỆN MÔ PHỎNG"` kèm mã VietQR minh họa qua `PrintDialog` | `InvoicePrintPreviewWindow` | Biên dịch thành công trong `DienChiNhanh.Desktop` (Release `win-x64`) | Đã build & publish | Cần mở cửa sổ in & xuất thử PDF trên Windows |
| `FR-13` | Phân quyền RBAC 4 vai trò, Audit Log, khách hàng Sinh hoạt / Kinh doanh, đổi công tơ giữa kỳ, nhập CSV hàng loạt & 3 phương thức thu tiền | `LoginView`, `AdminView`, `ReplaceMeterModal`, `ReadingsView`, `InvoicesView` | `Stage2FeatureTests` (5 test tích hợp SQL Server) | Đạt (SQL Server) | Cần kiểm tra thủ công trên Windows |
| `FR-14` | Chống ghi đè đồng thời `RowVersion` (`HTTP 409`), Web API JWT + SignalR `/hubs/branch`, chế độ kép Client & Cổng tra cứu `/portal` | `DbSettingsModal`, `Sidebar`, `App`, `/portal` | `Stage3ApiAndConcurrencyTests` (5 test tích hợp SQL Server + WebApplicationFactory + SignalR) | Đạt (SQL Server) | Đã smoke test Desktop + API |
| `FR-15` | Trợ lý AI Insights tiếng Việt, Quét ảnh công tơ AI/OCR kèm phát hiện bất thường & Kiểm tra cập nhật GitHub Releases + SHA-256 | `AiAssistantView`, `ReadingsView`, `UpdateModal` | `Stage4AiAndUpdateTests` (6 test AI/OCR/API/SemVer/SHA-256) | Đạt (SQL Server + Unit) | Đã smoke test Desktop v4 + API v4 |

---

## 3. Phạm vi hoàn thiện & Điều kiện môi trường Windows

- **Phạm vi đã hoàn thành (Giai đoạn 1–4):** Hỗ trợ đầy đủ phân quyền 4 vai trò + nhật ký `AuditLog`, biểu giá riêng cho **Sinh hoạt** và **Kinh doanh**, đổi công tơ giữa kỳ cộng dồn kWh, nhập/xuất CSV, in A4 + VietQR, Web API JWT + SignalR thời gian thực + cổng tra cứu `/portal`, kiểm soát xung đột `RowVersion`, Trợ lý AI Insights tiếng Việt + OCR ảnh công tơ phát hiện bất thường và hệ thống CI/CD GitHub Actions + kiểm tra cập nhật GitHub Releases kèm SHA-256. Một số nghiệp vụ chuyên sâu ngoài phạm vi đồ án (trả góp từng phần, hóa đơn điện tử có chữ ký số cơ quan thuế) chưa triển khai.
- **Điều kiện Windows:** Yêu cầu Windows 10/11 (`x64`) có sẵn **Microsoft Edge WebView2 Runtime**. Bản `artifacts/release/DienChiNhanh.Desktop.exe` và `DienChiNhanh.Api.exe` đều là **single-file self-contained `win-x64`** nên không cần cài .NET Runtime.

---

## 4. Danh sách thao tác kiểm tra thủ công trên Windows trước khi bảo vệ

Khởi chạy từ `artifacts\publish\DienChiNhanh.Desktop.exe`:

1. **Khởi động tức thì & Kết nối SQL Server:** Mở `DienChiNhanh.Desktop.exe` → cửa sổ hiện ngay lập tức với màn hình chờ mượt và tự chuyển vào **00. Tổng quan** sau khi kết nối SQL Server xong.
2. **Thao tác bàn phím & Validation tại `2. Ghi điện`:**
   - Chọn kỳ `01/2026`, tìm `KH001`, thử nhập `1200` (< `1250`) → hiện báo lỗi hợp lệ.
   - Nhập `1375` → **Sản lượng tiêu thụ** hiển thị `125 kWh` → nhấn `Enter` để lưu nháp.
3. **Xem trước, Phát hành & Snapshot tại `4. Hóa đơn & thu tiền`:**
   - Nhấn **Xem trước / Lập hóa đơn** → đối chiếu 3 bậc (`50 × 2.000`, `50 × 2.500`, `25 × 3.000`), trước thuế `300.000 đ`, VAT `30.000 đ`, tổng `330.000 đ`.
   - Nhấn **Phát hành hóa đơn** → xác nhận → nút Phát hành biến mất, mở nút **Thu tiền đủ** và **Xem & In phiếu A4**.
4. **Tổng quan & Cảnh báo (`00. Tổng quan`):**
   - Kiểm tra 4 thẻ KPI, biểu đồ 6 tháng (chuyển đổi qua lại *Doanh thu* / *Sản lượng kWh*), và bấm vào một dòng cảnh báo để kiểm tra chuyển màn hình.
5. **Báo cáo & Xuất Excel (`5. Báo cáo`):**
   - Kiểm tra số liệu tổng hợp, lọc *Đã thu* / *Chưa thu*, và bấm **Xuất Excel (CSV)** để mở thử bằng Excel không bị lỗi font tiếng Việt.
6. **Xem trước & In A4 kèm mã QR (`InvoicePrintPreviewWindow`):**
   - Bấm **Xem & In phiếu A4** → kiểm tra bố cục A4 có `"PHIẾU TIỀN ĐIỆN MÔ PHỎNG"` và khung **Thông tin chuyển khoản (VietQR minh họa)** → thử **In phiếu / Lưu PDF** qua `Microsoft Print to PDF`.
