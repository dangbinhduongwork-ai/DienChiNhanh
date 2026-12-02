# Đặc tả Phân tích Nghiệp vụ – Hệ thống Điện Chi Nhánh (MVP)

## 1. Bối cảnh và Tuyên bố giả định mô phỏng

Hệ thống **Điện Chi Nhánh** được xây dựng phục vụ đồ án môn học: *“Tìm hiểu và đặt bài toán: Bài toán tính tiền điện tại một chi nhánh điện. Phân tích, thiết kế và xây dựng phần mềm để thực hiện bài toán đó.”*

> [!IMPORTANT]
> **Tuyên bố trung thực nguồn dữ liệu:** Nhóm **không** thực hiện phỏng vấn thực tế tại chi nhánh điện lực. Toàn bộ quy trình nghiệp vụ rút gọn, bộ dữ liệu khách hàng mẫu (`KH001`, `KH002`, `KH003`) và bảng giá bậc thang (`2.000 / 2.500 / 3.000 đ/kWh`, thuế mô phỏng `10%`) đều là **dữ liệu mô phỏng phục vụ đồ án**, được gắn nhãn `"Giá minh họa dùng cho đồ án"` và bản in hiển thị `"PHIẾU TIỀN ĐIỆN MÔ PHỎNG"`.

### Phạm vi MVP
- **Mô hình vận hành:** Ứng dụng Windows desktop chạy trên **1 máy đơn**, do **1 nhân viên** vận hành tại chi nhánh tại mỗi thời điểm, không yêu cầu đăng nhập/phân quyền tài khoản trong MVP.
- **Đối tượng khách hàng:** Hộ sinh hoạt có **1 công tơ đang hoạt động**, áp dụng **định mức chuẩn**, **hệ số nhân = 1**, chỉ số công tơ và lượng tiêu thụ là **số nguyên kWh**.
- **Đơn vị & làm tròn:**
  - Sản lượng điện (`kWh`): số nguyên không âm (`int`).
  - Tiền tệ (`VND`): số nguyên (`long` trong C# / `INTEGER` trong SQLite), tính toán trung gian bằng `decimal`.
  - Thuế suất: lưu theo **điểm cơ bản (basis points)**, ví dụ `10% = 1000 / 10000`.
  - Tính thuế **một lần duy nhất trên tổng tiền trước thuế**, làm tròn đến đồng theo quy tắc `MidpointRounding.AwayFromZero` (`0,5` làm tròn lên `1`).
- **Biểu giá theo kỳ:** Trong MVP, mỗi kỳ hóa đơn áp dụng **một phiên bản biểu giá** duy nhất là phiên bản gần nhất có `EffectiveFrom <= ngày đầu kỳ (01/MM/yyyy)`.

### Ngoài phạm vi MVP
- Đổi công tơ giữa kỳ hoặc một hộ có nhiều công tơ hoạt động song song.
- Công tơ quay vòng chỉ số (tràn đồng hồ) hoặc chỉ số thập phân.
- Biểu giá điện theo khung giờ cao điểm / bình thường / thấp điểm (3 giá).
- Thu tiền từng phần, nợ gối đầu nhiều lần trả cho cùng một hóa đơn.
- Tích hợp cổng thanh toán trực tuyến hoặc phát hành hóa đơn điện tử có chữ ký số pháp lý.

---

## 2. Tác nhân nghiệp vụ (Business Actors)

Mặc dù MVP triển khai cho 1 người vận hành trên 1 máy, về mặt nghiệp vụ hệ thống phân tách rõ 3 vai trò thực hiện quy trình khép kín tại chi nhánh:

| Tác nhân | Trách nhiệm trong bài toán chi nhánh điện | Chức năng sử dụng |
|---|---|---|
| **Nhân viên ghi điện** | Quản lý hồ sơ hộ, công tơ; mở kỳ; nhập chỉ số công tơ hàng tháng; kiểm tra chênh lệch và lưu nháp. | Khách hàng & công tơ, Ghi điện |
| **Nhân viên lập hóa đơn** | Quản lý phiên bản biểu giá bậc thang; xem trước hóa đơn từng bậc; xác nhận phát hành hóa đơn chính thức; in phiếu. | Biểu giá, Hóa đơn & thu tiền |
| **Thu ngân** | Xác nhận thu đủ số tiền của từng phiếu; kiểm tra hóa đơn đã thu/chưa thu; đối chiếu báo cáo doanh thu & công nợ cuối kỳ. | Hóa đơn & thu tiền, Báo cáo |

---

## 3. Dữ liệu đầu vào và đầu ra

### Dữ liệu đầu vào
- **Hồ sơ khách hàng & công tơ:** Mã khách hàng (duy nhất), họ tên, địa chỉ; số sê-ri công tơ (duy nhất), tháng/năm bắt đầu sử dụng, chỉ số ban đầu (`kWh >= 0`).
- **Phiên bản biểu giá:** Ngày hiệu lực (ngày `01` đầu tháng), nhãn nguồn (vd: `"Giá minh họa dùng cho đồ án"`), thuế suất (basis points), danh sách bậc (`TierOrder`, `UpperBoundKwh` tăng dần nghiêm ngặt ở các bậc đầu và `null` ở bậc cuối, `UnitPriceVnd >= 0`).
- **Chỉ số kỳ:** Kỳ (`Tháng/Năm`), công tơ, chỉ số mới (`kWh >= chỉ số cũ`).
- **Xác nhận thu tiền:** Hóa đơn cần thu, ngày/giờ thu (`PaidAt`).

### Dữ liệu đầu ra
- **Bản ghi chỉ số (`Draft` / `Issued`):** Chỉ số cũ, chỉ số mới, sản lượng tiêu thụ (`kWh`).
- **Phiếu/Hóa đơn mô phỏng đã chốt (Snapshot):** Số phiếu duy nhất (`HD-YYYYMM-XXXX`), thông tin khách hàng/địa chỉ/sê-ri tại thời điểm phát hành, chỉ số cũ–mới, chi tiết từng dòng bậc giá (`kWh × đơn giá = thành tiền`), tiền trước thuế, thuế suất, tiền thuế, tổng thanh toán (`VND`).
- **Bản ghi thu tiền:** Số tiền đã thu (bằng `TotalVnd`), ngày thu.
- **Báo cáo đối chiếu theo kỳ:** Tổng kWh, tổng phải thu, tổng đã thu, tổng còn nợ (`= phải thu − đã thu`), bộ lọc trạng thái (Tất cả / Đã thu / Chưa thu), danh sách hóa đơn chi tiết.
- **Bản in A4 / PDF:** Tài liệu `FlowDocument` hiển thị qua hộp thoại xem trước và `PrintDialog` của Windows.

---

## 4. Bảng yêu cầu chức năng & Truy vết dữ liệu – Nghiệm thu

| Mã | Yêu cầu chức năng | Thực thể lưu trữ | Ca nghiệm thu tương ứng |
|---|---|---|---|
| `FR-01` | Thêm, sửa, tìm kiếm hộ (theo mã, tên, sê-ri công tơ) | `Customer`, `Meter` | Tạo/tìm `KH001`, chặn trùng mã/sê-ri |
| `FR-02` | Ngừng sử dụng hộ/công tơ thay cho xóa khi đã có lịch sử | `Customer.IsActive`, `Meter.IsActive` | Ngừng sử dụng công tơ đã có chỉ số/hóa đơn |
| `FR-03` | Quản lý phiên bản biểu giá theo ngày đầu tháng, chặn trùng ngày | `TariffVersion`, `TariffTier` | Seed `01/01/2026`, thêm biểu giá `01/02/2026`, chặn trùng `01/01/2026` |
| `FR-04` | Khóa sửa phiên bản biểu giá đã được dùng phát hành hóa đơn | `Invoice.TariffVersionId` | Thử sửa biểu `01/01/2026` sau khi phát hành `KH001` → bị từ chối |
| `FR-05` | Xác định chỉ số cũ: kỳ đầu từ `InitialIndex`, kỳ sau từ kỳ liền trước đã phát hành | `Meter`, `MeterReading`, `BillingPeriod` | `KH001` kỳ `01/2026` cũ `1.250`; kỳ `02/2026` cũ `1.375`; thiếu `01/2026` → báo chính xác kỳ `01/2026` |
| `FR-06` | Lưu nháp chỉ số (1 bản ghi/công tơ/kỳ), kiểm tra `mới >= cũ`, cho sửa nháp, cấm sửa khi đã phát hành | `MeterReading` (`Status = Draft/Issued`) | Nhập `1.200 < 1.250` báo lỗi; nhập `1.250 == 1.250` (0 kWh) hợp lệ; sửa sau phát hành bị chặn |
| `FR-07` | Chọn biểu giá gần nhất `EffectiveFrom <= đầu kỳ`; thiếu giá giữ nháp & báo lý do | `TariffVersion` | Ghi chỉ số kỳ `12/2025` (trước `01/01/2026`) → giữ nháp, báo chưa có biểu giá hiệu lực |
| `FR-08` | Xem trước hóa đơn chi tiết theo bậc dùng chung 1 hàm thuần với phát hành | `TariffCalculator` (Core) | Đối chiếu đủ 9 mốc bảng chuẩn (0..125 kWh) và ca `KH001` = 330.000 đ |
| `FR-09` | Phát hành hóa đơn trong 1 transaction: lưu snapshot + khóa chỉ số, chống nhấn đôi/phát hành trùng | `Invoice`, `InvoiceLine`, `MeterReading` | Phát hành `KH001`, nhấn 2 lần chỉ tạo 1 hóa đơn; đổi tên `KH001` sau phát hành → hóa đơn giữ tên cũ |
| `FR-10` | Thu toàn bộ đúng `TotalVnd`, tối đa 1 lần thu/hóa đơn, trạng thái dựa vào bản ghi thu (kể cả 0 đ) | `Payment` | Thu `330.000 đ` cho `KH001`; thu trùng bị chặn; thu hóa đơn `0 đ` chuyển sang Đã thu |
| `FR-11` | Báo cáo theo kỳ: Tổng kWh, Phải thu, Đã thu, Còn nợ, lọc trạng thái | `Invoice`, `Payment` | Kỳ có `KH001` (đã thu 330.000) & `KH002` (chưa thu 110.000) → Phải thu 440.000, Đã thu 330.000, Nợ 110.000 |
| `FR-12` | Xem trước và in phiếu tiền điện mô phỏng khổ A4 qua `PrintDialog` | `Invoice`, `InvoiceLine` | Xem trước bản in A4 có `"Phiếu tiền điện mô phỏng"`, in PDF nếu chọn máy in PDF Windows |

---

## 5. Đặc tả Use Case chi tiết

### UC-01: Quản lý khách hàng & công tơ
- **Tác nhân:** Nhân viên ghi điện.
- **Tiền điều kiện:** Ứng dụng đã khởi tạo CSDL SQLite.
- **Đầu vào:** Mã khách hàng, họ tên, địa chỉ, số sê-ri công tơ, tháng/năm bắt đầu, chỉ số ban đầu (`>= 0`).
- **Luồng chính:**
  1. Nhân viên mở màn hình **Khách hàng & công tơ**, nhập từ khóa tìm kiếm (mã, tên hoặc sê-ri) để tra cứu nhanh.
  2. Khi thêm mới: nhập thông tin hộ + công tơ và nhấn **Lưu**.
  3. Hệ thống chuẩn hóa mã/sê-ri, kiểm tra hợp lệ và tính duy nhất, lưu `Customer` và `Meter` vào SQLite.
  4. Khi cần ngừng cấp/ngừng dùng công tơ đã có lịch sử: nhấn **Ngừng sử dụng** → cập nhật `IsActive = false` thay vì xóa bản ghi.
- **Thay đổi trạng thái:** Tạo/cập nhật bản ghi `Customer`, `Meter`.
- **Đầu ra:** Danh sách hộ/công tơ cập nhật ngay, thông báo thành công bằng tiếng Việt.
- **Luồng ngoại lệ:**
  - Trùng `Customer.Code` hoặc `Meter.SerialNumber` → từ chối lưu, nêu rõ trường bị trùng.
  - Công tơ đã có `MeterReading` mà sửa `InitialIndex` hoặc `StartYear/StartMonth` → từ chối lưu và thông báo lý do bảo toàn lịch sử.

### UC-02: Quản lý phiên bản biểu giá bậc thang
- **Tác nhân:** Nhân viên lập hóa đơn.
- **Tiền điều kiện:** Không có.
- **Đầu vào:** Ngày hiệu lực (`01/MM/yyyy`), nhãn nguồn, thuế suất (%), danh sách bậc (`Cận trên`, `Đơn giá`).
- **Luồng chính:**
  1. Nhân viên xem danh sách phiên bản giá (hiển thị trạng thái *Đã khóa do đã dùng* hoặc *Có thể sửa*).
  2. Chọn **Tạo phiên bản mới**, nhập ngày hiệu lực (đầu tháng), nhãn nguồn, thuế suất và các bậc (bậc cuối để trống cận trên = không giới hạn).
  3. Hệ thống gọi `TariffCalculator.ValidateTariff(...)` kiểm tra cận tăng dần nghiêm ngặt, bậc cuối mở, đơn giá `>= 0`.
  4. Lưu `TariffVersion` và các `TariffTier` vào SQLite.
- **Thay đổi trạng thái:** Tạo mới (hoặc sửa nếu chưa dùng) `TariffVersion` + `TariffTier`.
- **Đầu ra:** Phiên bản giá mới sẵn sàng cho các kỳ có đầu kỳ `>= EffectiveFrom`.
- **Luồng ngoại lệ:**
  - Ngày hiệu lực không phải ngày 01 đầu tháng hoặc trùng với phiên bản đã có → từ chối lưu, nêu rõ trường Ngày hiệu lực.
  - Sửa/xóa phiên bản đã có hóa đơn tham chiếu → chặn thao tác, yêu cầu tạo phiên bản mới cho kỳ sau.

### UC-03: Ghi chỉ số điện theo kỳ
- **Tác nhân:** Nhân viên ghi điện.
- **Tiền điều kiện:** Hộ và công tơ đang hoạt động (`IsActive = true`), kỳ ghi `>= tháng bắt đầu công tơ`.
- **Đầu vào:** Kỳ (`Tháng/Năm`), công tơ, chỉ số mới (`int`).
- **Luồng chính:**
  1. Nhân viên chọn kỳ (vd: `01/2026`) và chọn hộ (hoặc tìm `KH001`).
  2. Hệ thống xác định chỉ số cũ:
     - Nếu là kỳ bắt đầu công tơ: lấy `Meter.InitialIndex`.
     - Nếu là kỳ sau: tìm `MeterReading` của kỳ liền trước có `Status == Issued`, lấy `NewIndex`.
  3. Hệ thống hiển thị chỉ số cũ (chỉ đọc) bên cạnh ô nhập chỉ số mới và tự động tính `ConsumptionKwh = NewIndex - OldIndex`.
  4. Nhân viên nhập chỉ số mới (vd `1.375`), nhấn `Enter` hoặc nút **Lưu nháp**.
  5. Hệ thống lưu `MeterReading` với `Status = Draft` (tối đa 1 bản ghi/công tơ/kỳ; nếu đã có bản nháp thì cập nhật).
- **Thay đổi trạng thái:** Tạo hoặc cập nhật `MeterReading` (`Draft`).
- **Đầu ra:** Bản nháp chỉ số sẵn sàng cho bước xem trước & phát hành.
- **Luồng ngoại lệ:**
  - Thiếu chỉ số đã phát hành của kỳ liền trước (chưa ghi hoặc mới là `Draft`) → không cho nhập/lưu và báo chính xác kỳ cần bổ sung (vd: `"Thiếu chỉ số đã phát hành của kỳ 01/2026"`).
  - `NewIndex < OldIndex` hoặc không phải số nguyên không âm → báo lỗi ngay tại trường chỉ số mới, không lưu.
  - Bản ghi đã `Issued` → cấm chỉnh sửa.

### UC-04: Xem trước & Phát hành hóa đơn
- **Tác nhân:** Nhân viên lập hóa đơn.
- **Tiền điều kiện:** Đã có `MeterReading` ở trạng thái `Draft` cho công tơ và kỳ.
- **Đầu vào:** Chọn bản ghi chỉ số cần xem trước/phát hành, xác nhận của nhân viên.
- **Luồng chính:**
  1. Nhân viên mở màn hình **Hóa đơn & thu tiền**, chọn kỳ và chọn dòng `Draft` (vd `KH001` kỳ `01/2026`).
  2. Hệ thống tìm phiên bản biểu giá gần nhất có `EffectiveFrom <= đầu kỳ`, gọi hàm thuần `TariffCalculator.Calculate(consumptionKwh, tariffSpec)` hiển thị bảng xem trước từng bậc (`kWh × đơn giá`), tiền trước thuế, thuế, tổng tiền.
  3. Nhân viên nhấn **Phát hành hóa đơn** và bấm **Xác nhận** trên hộp thoại.
  4. Hệ thống mở một transaction SQLite duy nhất:
     - Kiểm tra `MeterReading` vẫn là `Draft` và chưa có `Invoice` cho `(MeterId, BillingPeriodId)`.
     - Tính lại bằng `TariffCalculator.Calculate(...)` (cùng hàm thuần với bước xem trước).
     - Sinh số phiếu duy nhất (`HD-202601-0001`).
     - Lưu `Invoice` (gồm snapshot `CustomerCode`, `CustomerName`, `CustomerAddress`, `MeterSerialNumber`, chỉ số, kỳ, phiên bản giá, nhãn nguồn, tổng tiền) và các `InvoiceLine`.
     - Đổi `MeterReading.Status = Issued` và gán `IssuedAt`.
     - Commit transaction.
- **Thay đổi trạng thái:** `MeterReading`: `Draft` → `Issued`; tạo mới `Invoice` + `InvoiceLine`.
- **Đầu ra:** Hóa đơn chính thức đã khóa dữ liệu; nút Phát hành bị vô hiệu hóa, mở khóa nút Thu tiền và In A4.
- **Luồng ngoại lệ:**
  - Không có biểu giá nào có `EffectiveFrom <= đầu kỳ` → giữ nguyên `Draft`, không cho phát hành và nêu rõ lý do `"Chưa có biểu giá hiệu lực cho kỳ MM/yyyy"`.
  - Nhấn đúp hoặc phát hành trùng → nút bị khóa khi `IsBusy`; ở tầng DB/service, transaction kiểm tra trùng & unique index `(MeterId, BillingPeriodId)` chặn sinh hóa đơn thứ 2 và rollback nếu có xung đột.

### UC-05: Thu tiền toàn bộ
- **Tác nhân:** Thu ngân.
- **Tiền điều kiện:** Hóa đơn đã phát hành (`Invoice` tồn tại) và chưa có bản ghi `Payment`.
- **Đầu vào:** Chọn hóa đơn, xác nhận thu đủ `Invoice.TotalVnd`.
- **Luồng chính:**
  1. Thu ngân chọn hóa đơn chưa thu, nhấn **Thu tiền**.
  2. Hộp thoại xác nhận hiển thị số phiếu, tên hộ và số tiền thu đủ (vd `330.000 đ`).
  3. Sau khi xác nhận, hệ thống lưu bản ghi `Payment` (`InvoiceId`, `AmountVnd = Invoice.TotalVnd`, `PaidAt = DateTime.Now`) trong transaction.
  4. Trạng thái hóa đơn cập nhật thành **Đã thu** (dựa trên sự tồn tại của bản ghi `Payment`, kể cả khi `TotalVnd == 0`).
- **Thay đổi trạng thái:** Tạo bản ghi `Payment` (quan hệ 1-0..1 với `Invoice`).
- **Đầu ra:** Hóa đơn chuyển trạng thái **Đã thu**, hiển thị ngày thu.
- **Luồng ngoại lệ:**
  - Hóa đơn đã có bản ghi `Payment` (hoặc nhấn trùng) → chặn thao tác, báo `"Hóa đơn này đã được thu tiền trước đó"`.

### UC-06: Báo cáo đối chiếu cuối kỳ & In phiếu A4
- **Tác nhân:** Thu ngân, Nhân viên lập hóa đơn.
- **Tiền điều kiện:** Có kỳ hóa đơn cần đối chiếu.
- **Đầu vào:** Kỳ (`Tháng/Năm`), bộ lọc trạng thái (`Tất cả` / `Đã thu` / `Chưa thu`).
- **Luồng chính:**
  1. Người dùng mở màn hình **Báo cáo**, chọn kỳ (vd `01/2026`).
  2. Hệ thống truy vấn tất cả `Invoice` thuộc kỳ kèm trạng thái `Payment`:
     - `Tổng kWh` = tổng `ConsumptionKwh`
     - `Tổng phải thu` = tổng `TotalVnd`
     - `Tổng đã thu` = tổng `Payment.AmountVnd`
     - `Còn nợ` = `Tổng phải thu − Tổng đã thu`
  3. Hiển thị 4 thẻ số liệu và bảng đối chiếu chi tiết theo bộ lọc đã chọn.
  4. Khi nhấn **Xem & In A4** ở màn hình Hóa đơn hoặc Báo cáo, hệ thống dựng `FlowDocument` khổ A4 từ dữ liệu snapshot (`Invoice` + `InvoiceLine`) và mở cửa sổ xem trước kèm `PrintDialog`.
- **Luồng ngoại lệ:**
  - Kỳ chưa có hóa đơn nào → hiển thị trạng thái rỗng rõ ràng và các tổng bằng `0`.

---

## 6. Ca tính tay chuẩn (Ca bảo vệ KH001) và Bảng 9 mốc kiểm thử

### Giả định công thức tính
- Biểu giá seed hiệu lực `01/01/2026` (`"Giá minh họa dùng cho đồ án"`):
  - **Bậc 1:** `0 → 50 kWh` (tối đa `50 kWh`) × `2.000 đ/kWh`
  - **Bậc 2:** `51 → 100 kWh` (tối đa `50 kWh`) × `2.500 đ/kWh`
  - **Bậc 3:** `> 100 kWh` (không giới hạn) × `3.000 đ/kWh`
- **Thuế suất mô phỏng:** `10%` (`1000 / 10000` basis points).
- **Công thức:**
  - `Tiền trước thuế = Σ (kWh bậc i × Đơn giá bậc i)`
  - `Thuế VAT = Round(Tiền trước thuế × 1000 / 10000, 0, AwayFromZero)`
  - `Tổng cộng = Tiền trước thuế + Thuế VAT`

### Diễn giải tính tay ca bảo vệ KH001
- Khách hàng: `KH001` – Công tơ `CT-2026-0001`
- Kỳ `01/2026` (kỳ đầu): Chỉ số cũ = `1.250 kWh` (từ `InitialIndex`), Chỉ số mới = `1.375 kWh`
- Lượng tiêu thụ: `1.375 − 1.250 = 125 kWh`
- Phân bổ bậc thang:
  - Bậc 1: `min(125, 50 − 0) = 50 kWh` × `2.000 đ` = `100.000 đ` (còn lại `75 kWh`)
  - Bậc 2: `min(75, 100 − 50) = 50 kWh` × `2.500 đ` = `125.000 đ` (còn lại `25 kWh`)
  - Bậc 3: phần dư `25 kWh` × `3.000 đ` = `75.000 đ`
- **Tổng trước thuế:** `100.000 + 125.000 + 75.000 = 300.000 đ`
- **Thuế VAT 10%:** `300.000 × 10% = 30.000 đ`
- **Tổng thanh toán:** `300.000 + 30.000 = 330.000 đ`
- **Đối chiếu báo cáo tháng 01/2026 (khi chỉ có phiếu KH001):**
  - *Trước khi thu:* Tổng kWh = `125`, Phải thu = `330.000 đ`, Đã thu = `0 đ`, Còn nợ = `330.000 đ`.
  - *Sau khi thu:* Tổng kWh = `125`, Phải thu = `330.000 đ`, Đã thu = `330.000 đ`, Còn nợ = `0 đ`.

### Bảng 9 mốc kiểm thử chuẩn

| kWh | Bậc 1 (×2.000) | Bậc 2 (×2.500) | Bậc 3 (×3.000) | Trước thuế (đ) | Thuế 10% (đ) | Tổng VND |
|---:|---:|---:|---:|---:|---:|---:|
| 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 1 | 1 | 0 | 0 | 2.000 | 200 | 2.200 |
| 49 | 49 | 0 | 0 | 98.000 | 9.800 | 107.800 |
| 50 | 50 | 0 | 0 | 100.000 | 10.000 | 110.000 |
| 51 | 50 | 1 | 0 | 102.500 | 10.250 | 112.750 |
| 99 | 50 | 49 | 0 | 222.500 | 22.250 | 244.750 |
| 100 | 50 | 50 | 0 | 225.000 | 22.500 | 247.500 |
| 101 | 50 | 50 | 1 | 228.000 | 22.800 | 250.800 |
| 125 | 50 | 50 | 25 | 300.000 | 30.000 | 330.000 |
