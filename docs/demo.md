# Kịch bản Demo 5 phút, Dàn ý Slide & Phân công Nhóm

## 1. Kịch bản Demo trực tiếp (5 phút)

> **Chuẩn bị trước giờ bảo vệ:** Mở sẵn bản publish `artifacts\publish\DienChiNhanh.Desktop.exe` trên dữ liệu sạch (đã xóa `%LOCALAPPDATA%\DienChiNhanh\dien-chi-nhanh.db` trước khi chạy lần đầu để `KH001` chưa có hóa đơn).

| Thời lượng | Bước thao tác trên màn hình | Điểm cần chỉ rõ cho hội đồng (Bằng chứng dữ liệu) |
|---|---|---|
| **0:00 – 0:45** | Mở màn hình **1. Khách hàng & công tơ** và **3. Biểu giá**. | Chỉ ra dữ liệu seed `KH001` (chỉ số ban đầu `1.250`, công tơ `CT-2026-0001`) và biểu giá hiệu lực `01/01/2026` gắn nhãn `"Giá minh họa dùng cho đồ án"`, VAT `10%`, 3 bậc (`50 / 100 / mở`). |
| **0:45 – 1:45** | Vào **2. Ghi điện** kỳ `01/2026`, tìm `KH001`. Nhập thử `1200` (< `1250`) rồi nhập `1375` và nhấn `Enter`. | Chỉ rõ **Chỉ số cũ chỉ đọc (`1.250`)** đặt cạnh ô **Chỉ số mới**; hệ thống chặn số giảm tại trường sai; khi nhập `1375`, kWh nhảy tức thời thành `125 kWh` và lưu **Bản nháp**. |
| **1:45 – 2:45** | Nhấn **Xem trước / Lập hóa đơn** → Kiểm tra 3 dòng bậc (`50×2.000 + 50×2.500 + 25×3.000 = 300.000`, VAT `30.000`, Tổng `330.000`) → Nhấn **Phát hành hóa đơn** → Xác nhận. | Giải thích **cùng 1 hàm thuần `TariffCalculator.Calculate`** dùng cho cả xem trước và phát hành; phát hành chạy trong 1 transaction lưu snapshot + khóa `MeterReading` (`Issued`). Thử quay lại **Biểu giá** thấy phiên bản `01/01/2026` đã hiện **Đã khóa (đã dùng)**. |
| **2:45 – 3:30** | Đổi tên `KH001` ở màn hình **Khách hàng**, rồi đóng và mở lại ứng dụng. Vào lại **4. Hóa đơn & thu tiền** kỳ `01/2026`. | Chứng minh dữ liệu bền vững trong SQLite và **snapshot hóa đơn giữ nguyên tên cũ `Nguyễn Văn An`**, không bị biến đổi khi sửa hồ sơ hộ hay thêm biểu giá mới. |
| **3:30 – 4:15** | Vào **5. Báo cáo** kỳ `01/2026` (thấy Còn nợ `330.000 đ`). Quay lại **Hóa đơn**, nhấn **Thu tiền đủ**. Quay lại **5. Báo cáo** nhấn tải lại. | Chứng minh đối chiếu trước thu (`Phải thu 330.000 / Đã thu 0 / Còn nợ 330.000`) và sau thu (`Đã thu 330.000 / Còn nợ 0`). |
| **4:15 – 5:00** | Nhấn **Xem & In A4** → Trình bày phiếu có dòng `"PHIẾU TIỀN ĐIỆN MÔ PHỎNG"` và hộp thoại `PrintDialog` (chọn `Microsoft Print to PDF` nếu cần xuất PDF). | Chốt phạm vi MVP, nêu kết quả `31/31` test tự động (bảng 9 mốc chuẩn + SQLite transaction/snapshot). |

---

## 2. Dàn ý 8 Slide thuyết trình

1. **Slide 1 – Tên đề tài & Phạm vi bài toán:** Tên đề tài, mục tiêu MVP tại chi nhánh điện (1 máy, 1 nhân viên vận hành), ranh giới trong/ngoài phạm vi và tuyên bố dữ liệu mô phỏng.
2. **Slide 2 – Quy trình nghiệp vụ & Use Case:** Luồng khép kín `Hộ/Công tơ → Biểu giá → Ghi điện → Phát hành → Thu tiền → Báo cáo` cùng 3 vai trò nghiệp vụ.
3. **Slide 3 – Thiết kế Dữ liệu (ERD 9 thực thể):** Nhấn mạnh các khóa duy nhất (`Code`, `SerialNumber`, `(MeterId, BillingPeriodId)`, `EffectiveFrom`, `Payment.InvoiceId`) và bảng `Invoice`/`InvoiceLine` lưu snapshot.
4. **Slide 4 – Kiến trúc 3 tầng (.NET 10 WPF):** `Core` (thuần C#) ← `Data` (EF Core SQLite, transaction) ← `Desktop` (WPF MVVM). Lý do tách `TariffCalculator` làm nguồn tính duy nhất.
5. **Slide 5 – Thuật toán tính bậc thang & Ca tay KH001:** Bảng 3 bậc giả lập, công thức VAT `AwayFromZero` trên tổng trước thuế, diễn giải 125 kWh = 330.000 đ.
6. **Slide 6 – Cơ chế bảo toàn lịch sử (Lock & Snapshot):** Khóa sửa chỉ số sau phát hành, khóa sửa biểu giá đã dùng, không dùng chỉ số nháp cho kỳ sau, đổi tên hộ không ảnh hưởng phiếu cũ.
7. **Slide 7 – Kiểm thử & Đóng gói:** Kết quả xUnit (`31/31` ca gồm 9 mốc biên 49/50/51, 99/100/101 và test tích hợp SQLite thật), bản publish `win-x64` self-contained.
8. **Slide 8 – Demo trực tiếp & Hướng phát triển:** Tóm tắt kịch bản demo 5 phút và hướng mở rộng (đa công tơ, thu từng phần, điện 3 giá theo giờ, phân quyền).

---

## 3. Phân công công việc cho nhóm 4–6 sinh viên (có thể gộp vai trò)

| Thành viên | Phụ trách chính (Khi 6 người) | Gộp khi nhóm 4–5 người | Phần trình bày khi bảo vệ |
|---|---|---|---|
| **SV 1** | Phân tích nghiệp vụ, Use Case, bảng kiểm thử chuẩn (`docs/phan-tich.md`) | Kiêm luôn Slide & Kịch bản demo | Slide 1–2, dẫn dắt bài toán chi nhánh |
| **SV 2** | Thiết kế ERD, Kiến trúc & Lõi tính tiền `Core` + Unit Test (`TariffCalculatorTests`) | Giữ nguyên | Slide 3–5, giải thích công thức bậc thang & làm tròn |
| **SV 3** | Tầng `Data`: `AppDbContext`, Migrations, Seed, `ReadingService`, `InvoiceService` | Kiêm luôn `CustomerMeterService`, `TariffService` (nếu 4 người) | Slide 6, giải thích transaction & snapshot |
| **SV 4** | Tầng `Data` mở rộng (`PaymentService`, `ReportService`) & Test tích hợp SQLite | Gộp vào SV 3 hoặc SV 5 | Trình bày kết quả kiểm thử SQLite & ca biên |
| **SV 5** | Giao diện WPF MVVM (`ReadingView`, `InvoiceView`, `CustomerMeterView`) | Kiêm toàn bộ 5 màn hình WPF nếu 4 người | Thao tác Demo trực tiếp trên phần mềm |
| **SV 6** | Giao diện `TariffView`, `ReportView`, In A4 (`FlowDocument`), Nghiệm thu & Publish | Gộp vào SV 5 và SV 1 | Demo báo cáo, bản in A4 & kết luận Slide 7–8 |
