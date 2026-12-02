# Thiết kế Kiến trúc & Dữ liệu – Hệ thống Điện Chi Nhánh

## 1. Kiến trúc thành phần

Giải pháp tổ chức theo mô hình 3 lớp gọn nhẹ, tách hoàn toàn nghiệp vụ tính toán khỏi WPF và EF Core:

```mermaid
flowchart LR
    subgraph Desktop["DienChiNhanh.Desktop (WPF .NET 10 + WebView2)"]
        WEB["WebUI nhúng (React 19 + TypeScript + Tailwind CSS)"]
        BRIDGE["WebBridgeHandler (JSON-RPC) + InvoicePrintPreviewWindow (A4 + VietQR)"]
        WEB <--> BRIDGE
    end

    subgraph Data["DienChiNhanh.Data (EF Core 10 + SQL Server)"]
        SVC["Services (CustomerMeter, Reading, Tariff, Invoice, Payment, Report, Dashboard)"]
        DB["AppDbContext + DynamicAppDbContextFactory + DatabaseInitializer"]
        SVC --> DB
    end

    subgraph Core["DienChiNhanh.Core (Thuần C#)"]
        ENT["Entities & Enums"]
        CALC["TariffCalculator & PeriodHelper"]
    end

    SQLSRV[("Microsoft SQL Server\n(Local / LAN / Cloud Somee)")]

    BRIDGE --> SVC
    SVC --> CALC
    SVC --> ENT
    DB --> ENT
    DB --> SQLSRV
```

- **`DienChiNhanh.Core`**: Không tham chiếu `EF Core`, `Data` hay `WPF`. Chứa các lớp thực thể, `TariffCalculator` (hàm thuần dùng chung cho xem trước và phát hành), `PeriodHelper`, `DomainValidationException`.
- **`DienChiNhanh.Data`**: Chứa `AppDbContext`, `DynamicAppDbContextFactory`, `DatabaseConfig`, EF Migrations SQL Server, `DatabaseInitializer` (migrate + seed 1 lần) và 7 Service nghiệp vụ dùng `IDbContextFactory<AppDbContext>` ngắn hạn cho từng thao tác.
- **`DienChiNhanh.WebUI` & `DienChiNhanh.Desktop`**: Giao diện React/Tailwind đóng gói thành 1 tệp `index.html` nhúng trong `.exe`, hiển thị qua WebView2 không viền (`WindowChrome`) và giữ `FlowDocument` khổ A4 (kèm mã VietQR vector minh họa) qua `PrintDialog`.

---

## 2. Mô hình Dữ liệu Thực thể – Quan hệ (ERD)

```mermaid
erDiagram
    Customer ||--o{ Meter : "sở hữu"
    Meter ||--o{ MeterReading : "ghi theo kỳ"
    BillingPeriod ||--o{ MeterReading : "thuộc kỳ"
    MeterReading ||--o| Invoice : "phát hành 1 hóa đơn"
    Meter ||--o{ Invoice : "hóa đơn của công tơ"
    BillingPeriod ||--o{ Invoice : "hóa đơn của kỳ"
    TariffVersion ||--o{ TariffTier : "gồm các bậc"
    TariffVersion ||--o{ Invoice : "áp dụng cho"
    Invoice ||--o{ InvoiceLine : "chi tiết snapshot"
    Invoice ||--o| Payment : "thu đủ 1 lần"

    Customer {
        int Id PK
        string Code UK "Mã hộ duy nhất"
        string FullName
        string Address
        bool IsActive
        datetime CreatedAt
    }

    Meter {
        int Id PK
        int CustomerId FK
        string SerialNumber UK "Sê-ri duy nhất"
        int StartYear
        int StartMonth
        int InitialIndex "kWh nguyên >= 0"
        bool IsActive
    }

    BillingPeriod {
        int Id PK
        int Year
        int Month "UK (Year, Month)"
    }

    MeterReading {
        int Id PK
        int MeterId FK "UK (MeterId, BillingPeriodId)"
        int BillingPeriodId FK
        int OldIndex "kWh nguyên"
        int NewIndex "kWh nguyên"
        int ConsumptionKwh "kWh nguyên"
        int Status "0=Draft, 1=Issued"
        datetime UpdatedAt
        datetime IssuedAt
    }

    TariffVersion {
        int Id PK
        date EffectiveFrom UK "Ngày 01 đầu tháng"
        string SourceLabel
        int VatBasisPoints "1000 = 10%"
        datetime CreatedAt
    }

    TariffTier {
        int Id PK
        int TariffVersionId FK "UK (TariffVersionId, TierOrder)"
        int TierOrder "1..N"
        int UpperBoundKwh "Nullable ở bậc cuối"
        long UnitPriceVnd "VND nguyên"
    }

    Invoice {
        int Id PK
        string InvoiceNumber UK
        int MeterReadingId FK "UK"
        int MeterId FK "UK (MeterId, BillingPeriodId)"
        int BillingPeriodId FK
        int TariffVersionId FK
        string CustomerCodeSnapshot
        string CustomerNameSnapshot
        string CustomerAddressSnapshot
        string MeterSerialSnapshot
        string TariffSourceSnapshot
        int PeriodYear
        int PeriodMonth
        int OldIndex
        int NewIndex
        int ConsumptionKwh
        long SubtotalVnd
        int VatBasisPoints
        long VatAmountVnd
        long TotalVnd
        datetime IssuedAt
    }

    InvoiceLine {
        int Id PK
        int InvoiceId FK "UK (InvoiceId, TierOrder)"
        int TierOrder
        string TierDescription
        int FromKwh
        int ToKwh "Nullable nếu bậc mở"
        int Kwh
        long UnitPriceVnd
        long LineAmountVnd
    }

    Payment {
        int Id PK
        int InvoiceId FK "UK"
        long AmountVnd "Bằng Invoice.TotalVnd"
        datetime PaidAt
        string Note
    }
```

---

## 3. Sơ đồ trình tự: Luồng Phát hành hóa đơn

```mermaid
sequenceDiagram
    actor NV as Nhân viên lập hóa đơn
    participant UI as InvoicesView (WebUI) / WebBridgeHandler
    participant SVC as InvoiceService
    participant CALC as TariffCalculator
    participant DB as SQL Server (AppDbContext)

    NV->>UI: Chọn chỉ số Draft -> Xem trước
    UI->>SVC: PreviewByReadingAsync(readingId)
    SVC->>DB: Đọc MeterReading + Customer + Meter + Period
    SVC->>DB: Chọn TariffVersion (EffectiveFrom <= đầu kỳ, mới nhất)
    alt Không có biểu giá phù hợp
        SVC-->>UI: Báo lỗi thiếu biểu giá, giữ nguyên Draft
    else Có biểu giá
        SVC->>CALC: Calculate(ConsumptionKwh, TariffSpec)
        CALC-->>SVC: BillingCalculationResult (Lines, Subtotal, Vat, Total)
        SVC-->>UI: Hiển thị bảng từng bậc và tổng tiền
    end

    NV->>UI: Nhấn Phát hành -> Xác nhận
    UI->>SVC: IssueAsync(readingId)
    SVC->>DB: BeginTransactionAsync()
    SVC->>DB: Đọc lại MeterReading, kiểm tra Status == Draft & chưa có Invoice
    SVC->>CALC: Calculate(ConsumptionKwh, TariffSpec)
    SVC->>DB: Insert Invoice (snapshot) + InvoiceLines
    SVC->>DB: Update MeterReading.Status = Issued, IssuedAt = now
    alt Lỗi hoặc trùng Unique Index
        SVC->>DB: RollbackAsync()
        SVC-->>UI: Thông báo lỗi tiếng Việt (không có hóa đơn mồ côi)
    else Thành công
        SVC->>DB: CommitAsync()
        SVC-->>UI: Trả về Invoice snapshot, khóa nút Phát hành
    end
```

---

## 4. Từ điển dữ liệu và Ràng buộc toàn vẹn

| Bảng | Cột chính & Kiểu | Đơn vị | Ràng buộc DB & Nghiệp vụ |
|---|---|---|---|
| `Customer` | `Code` (`string(32)`), `FullName` (`string(120)`), `Address` (`string(250)`), `IsActive` (`bool`) | - | `UNIQUE(Code)`; không rỗng; không xóa khi có `Meter` có lịch sử, chuyển `IsActive=false`. |
| `Meter` | `SerialNumber` (`string(50)`), `StartYear` (`int`), `StartMonth` (`int`), `InitialIndex` (`int`), `IsActive` (`bool`) | `kWh` nguyên | `UNIQUE(SerialNumber)`; `InitialIndex >= 0`; `1 <= StartMonth <= 12`; mỗi hộ chỉ 1 công tơ `IsActive=true`; khóa sửa `Start*`/`InitialIndex` khi đã có `MeterReading`. |
| `BillingPeriod` | `Year` (`int`), `Month` (`int`) | - | `UNIQUE(Year, Month)`; `1 <= Month <= 12`. |
| `MeterReading` | `OldIndex`, `NewIndex`, `ConsumptionKwh` (`int`), `Status` (`int`) | `kWh` nguyên | `UNIQUE(MeterId, BillingPeriodId)`; `NewIndex >= OldIndex >= 0`; `ConsumptionKwh = NewIndex - OldIndex`; cấm sửa khi `Status = Issued`. |
| `TariffVersion` | `EffectiveFrom` (`DateOnly`), `SourceLabel` (`string(150)`), `VatBasisPoints` (`int`) | `1/10000` | `UNIQUE(EffectiveFrom)`; `EffectiveFrom.Day == 1`; `VatBasisPoints >= 0`; khóa sửa khi đã có `Invoice` tham chiếu. |
| `TariffTier` | `TierOrder` (`int`), `UpperBoundKwh` (`int?`), `UnitPriceVnd` (`long`) | `kWh`, `VND` | `UNIQUE(TariffVersionId, TierOrder)`; `UnitPriceVnd >= 0`; cận tăng nghiêm ngặt; chỉ bậc cuối `UpperBoundKwh IS NULL`. |
| `Invoice` | `InvoiceNumber`, các cột `*Snapshot`, `SubtotalVnd`, `VatAmountVnd`, `TotalVnd` (`long`) | `kWh`, `VND` | `UNIQUE(InvoiceNumber)`, `UNIQUE(MeterReadingId)`, `UNIQUE(MeterId, BillingPeriodId)`; `FK` dùng `Restrict`. |
| `InvoiceLine` | `TierOrder`, `FromKwh`, `ToKwh`, `Kwh`, `UnitPriceVnd`, `LineAmountVnd` | `kWh`, `VND` | `UNIQUE(InvoiceId, TierOrder)`; `Kwh > 0`; `LineAmountVnd = Kwh * UnitPriceVnd`. |
| `Payment` | `InvoiceId` (`int`), `AmountVnd` (`long`), `PaidAt` (`DateTime`) | `VND` | `UNIQUE(InvoiceId)`; `AmountVnd == Invoice.TotalVnd`; tạo bản ghi = Đã thu (kể cả `0 đ`). |

---

## 5. Phác thảo bố cục màn hình (UI Layout)

Cửa sổ chính (`MainWindow` không viền qua WebView2) gồm **Thanh tiêu đề tùy biến** (kéo thả, `Ctrl+K` Command Palette, chuyển Dark/Light Mode), **Thanh điều hướng bên trái** (thu gọn được, cấu hình kết nối `DirectSql` / `ApiServer + SignalR`, nút kiểm tra cập nhật GitHub Releases) và **Vùng nội dung chính** gồm 8 màn hình (`Ctrl+0` đến `Ctrl+7`):

0. **Tổng quan chi nhánh (`DashboardView`):** 4 thẻ KPI tiến độ ghi/sản lượng/doanh thu/công nợ, biểu đồ cột xu hướng 6 kỳ (chuyển đổi Doanh thu / kWh), danh sách cảnh báo thông minh (tăng >50%, chưa ghi, nháp chờ phát hành, nợ chưa thu) và Top 5 hộ tiêu thụ cao nhất.
1. **Khách hàng & công tơ (`CustomersView`):** Tìm kiếm mã/tên/sê-ri, lọc *Đang hoạt động*, thêm/sửa thông tin hộ (Sinh hoạt / Kinh doanh) & công tơ (kèm `CustomerRowVersion` chống ghi đè), đổi công tơ giữa kỳ (`ReplaceMeterModal`) và *Ngừng sử dụng* giữ lịch sử.
2. **Ghi điện (`ReadingsView`):** Chọn kỳ, hiển thị chỉ số cũ (chỉ đọc), cộng dồn kWh công tơ cũ, nhập hàng loạt qua CSV/Excel, quét ảnh chụp mặt công tơ bằng **AI/OCR** (`ai.pickAndOcrMeter` kèm cảnh báo bất thường), nhập chỉ số mới tính kWh tức thời, nút *Lưu nháp (`Enter`, kiểm tra `RowVersion`)* và chuyển sang Hóa đơn.
3. **Biểu giá (`TariffsView`):** Danh sách phiên bản biểu giá theo nhóm Sinh hoạt / Kinh doanh (khóa sửa nếu đã dùng), tạo/sửa bậc thang động và thuế VAT (%) kèm `RowVersion`.
4. **Hóa đơn & thu tiền (`InvoicesView`):** Lọc trạng thái, xem trước/chi tiết phiếu tiền điện, nút **Phát hành hóa đơn**, **Phát hành tất cả nháp**, **Thu tiền đủ** (Tiền mặt / VietQR / Ví điện tử) và **Xem & In A4**.
5. **Báo cáo (`ReportsView`):** 4 thẻ tổng hợp, thanh tiến độ thu, bảng đối chiếu, nút **Xuất Excel (CSV)** (UTF-8 BOM) và mở xem/in A4 từng dòng.
6. **Tài khoản & Nhật ký (`AdminView`):** Phân quyền 4 vai trò (`Admin`, `MeterReader`, `BillingClerk`, `Cashier`) và tra cứu nhật ký thao tác `AuditLog`.
7. **Trợ lý AI Insights (`AiAssistantView`):** Hỏi đáp bằng tiếng Việt tự nhiên trực tiếp trên SQL Server (hoặc kết hợp Gemini API), hiển thị câu trả lời, bảng số liệu đối soát và gợi ý hỏi tiếp.
8. **Cửa sổ xem trước bản in A4 (`InvoicePrintPreviewWindow`):** `FlowDocumentScrollViewer` hiển thị `"PHIẾU TIỀN ĐIỆN MÔ PHỎNG"`, bảng bậc giá, thông tin chuyển khoản kèm mã VietQR vector minh họa và nút `PrintDialog`.
9. **Cổng tra cứu khách hàng công khai (`/portal` & `/api/public/lookup`):** Cho phép hộ dân tự tra cứu hóa đơn chi tiết theo mã khách hàng trên trình duyệt.
