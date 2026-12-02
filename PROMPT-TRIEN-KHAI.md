# Prompt triển khai trọn đồ án Điện Chi Nhánh
Bạn nhận workspace của nhóm 4–6 sinh viên. Hãy trực tiếp phân tích, thiết kế, lập trình, chạy test và soạn tài liệu để nhóm thuyết trình một ứng dụng Windows bằng C#. Đề gốc là “Tìm hiểu và đặt bài toán: Bài toán tính tiền điện tại một chi nhánh điện. Phân tích, thiết kế và xây dựng phần mềm để thực hiện bài toán đó.”

## Sản phẩm cần đạt
Một nhân viên ngồi tại máy của chi nhánh có thể chọn kỳ, tìm hộ, nhập chỉ số mới, giải thích từng đồng trên hóa đơn, xác nhận thu và đối chiếu cuối kỳ. Ưu tiên luồng này từ đầu đến cuối trước khi trang trí giao diện. Màn hình và dữ liệu mẫu đều dùng tiếng Việt. Các vai trò ghi điện, lập hóa đơn và thu ngân mô tả người thực hiện nghiệp vụ. MVP dùng một máy, một người vận hành mỗi lần, không cần tài khoản. Chỉ xử lý hộ sinh hoạt có một công tơ và định mức chuẩn, hệ số 1, chỉ số kWh nguyên. Ngoài phạm vi: đổi công tơ giữa kỳ, quay vòng chỉ số, điện theo giờ, trả từng phần, phát hành hóa đơn điện tử pháp lý. Ứng dụng hiển thị “Phiếu tiền điện mô phỏng” trên bản in.

## Quy trình và dữ liệu
1. Quản lý khách hàng (mã duy nhất, họ tên, địa chỉ), công tơ (số sê-ri duy nhất, khách hàng, tháng bắt đầu và chỉ số ban đầu). Cho tìm theo mã, tên, sê-ri. Ngừng sử dụng thay cho xóa khi có lịch sử.
2. Kỳ là tháng/năm. Với kỳ đầu lấy chỉ số ban đầu. Kỳ sau dùng chỉ số mới của kỳ liền trước đã phát hành; thiếu kỳ thì báo chính xác kỳ cần bổ sung. Nhập mới ≥ cũ; bằng nhau hợp lệ. Lưu nháp để sửa, một bản ghi/công tơ/kỳ. Cấm sửa sau phát hành. Không dùng chỉ số nháp làm đầu kỳ kế tiếp.
3. Phiên bản giá bắt đầu từ đầu tháng, gồm ngày hiệu lực, nhãn nguồn, thuế suất cấu hình, danh sách bậc có cận trên tích lũy tăng dần, bậc cuối không giới hạn. Chọn phiên bản gần nhất có ngày hiệu lực ≤ đầu kỳ. Chặn hai phiên bản cùng ngày. Thiếu giá thì giữ nháp và nêu lý do. Khóa sửa phiên bản đã dùng, tạo phiên bản mới cho kỳ sau. Trong MVP chỉ áp dụng một biểu cho trọn kỳ.
4. Xem trước hóa đơn và hiển thị kWh × đơn giá theo từng bậc. Chỉ phát hành sau xác nhận. Một giao dịch lưu số phiếu duy nhất, khách hàng/địa chỉ/sê-ri tại thời điểm lập, chỉ số cũ–mới, kỳ, phiên bản, từng dòng giá, tiền trước thuế, thuế suất, thuế và tổng; khóa bản ghi cùng giao dịch. In lại từ dữ liệu đã chốt, kể cả sau khi đổi tên khách hàng hoặc đổi giá. Hai lần nhấn phát hành chỉ có một hóa đơn.
5. Thu toàn bộ đúng số tiền của một phiếu. Lưu ngày thu và liên kết hóa đơn, mỗi hóa đơn có tối đa một lần thu. Trạng thái đã thu dựa trên bản ghi thu, kể cả khi tiền bằng 0. Báo cáo theo kỳ hóa đơn tại thời điểm xem: tổng kWh, tổng phải thu, đã thu, còn nợ = phải thu − đã thu. Có bộ lọc trạng thái và danh sách hóa đơn để đối chiếu.
6. Bản in A4 gồm tên chi nhánh giả lập, số phiếu, kỳ, hộ, sê-ri, chỉ số, các dòng bậc giá và tổng tiền. Dùng WPF PrintDialog và bản xem trước. Người dùng có thể chọn máy in PDF của Windows nếu có.

## Bảng giá giả lập và kết quả chuẩn
Gắn nhãn “Giá minh họa dùng cho đồ án”. Seed từ 01/01/2026: 50 kWh đầu × 2.000 đ; 50 kWh tiếp × 2.500 đ; phần trên 100 × 3.000 đ. Thuế mô phỏng 10%. Dùng decimal trong C#, kWh nguyên và tiền VND nguyên trong SQLite. Tính thuế một lần trên tổng trước thuế, làm tròn tới đồng theo MidpointRounding.AwayFromZero. Thuế suất có thể lưu theo điểm cơ bản (10% = 1000/10000).
| kWh | Trước thuế | Thuế | Tổng VND |
|---:|---:|---:|---:|
|0|0|0|0|
|1|2000|200|2200|
|49|98000|9800|107800|
|50|100000|10000|110000|
|51|102500|10250|112750|
|99|222500|22250|244750|
|100|225000|22500|247500|
|101|228000|22800|250800|
|125|300000|30000|330000|

Ca bảo vệ: KH001 có chỉ số ban đầu 1.250 kWh, tháng 01/2026 nhập 1.375. Hóa đơn phải hiện 50 × 2.000 + 50 × 2.500 + 25 × 3.000. Thu 330.000 đ và mở lại sau khi tắt ứng dụng. Với bộ dữ liệu chỉ có phiếu này, báo cáo tháng 1 phải có 125 kWh, phải thu = đã thu = 330.000 đ, còn nợ = 0 đ. Trước khi thu, còn nợ = 330.000 đ.

## Kiến trúc và các màn hình
- Dùng .NET 10 LTS, WPF net10.0-windows, CommunityToolkit.Mvvm, EF Core 10 SQLite, xUnit. Các gói EF và công cụ migration cùng nhánh phiên bản. Tạo solution với src/DienChiNhanh.Core (model, calculator, quy tắc), src/DienChiNhanh.Data (DbContext, migrations, use case có giao dịch), src/DienChiNhanh.Desktop (WPF, ViewModel, khởi tạo DI) và tests/DienChiNhanh.Tests. Core không tham chiếu Data hoặc Desktop. Chỉ tạo lớp trừu tượng khi có người dùng thực.
- ERD tối thiểu: Customer, Meter, BillingPeriod, MeterReading, TariffVersion, TariffTier, Invoice, InvoiceLine, Payment. Ghi PK/FK, unique indexes, quan hệ và đơn vị. Migrations được đưa vào source. Tạo DB trong LocalApplicationData/DienChiNhanh ở lần chạy đầu, áp migration, seed minh họa đúng một lần; mở lại giữ dữ liệu. Các lần kiểm thử dùng DB tạm riêng.
- Cửa sổ chính có thanh điều hướng: Khách hàng & công tơ, Ghi điện, Biểu giá, Hóa đơn & thu tiền, Báo cáo. Màn ghi điện đặt chỉ số cũ chỉ đọc bên cạnh ô chỉ số mới và kWh vừa tính. Báo lỗi ở trường sai. Hóa đơn có phần xem trước theo bậc, nút phát hành, thu và in phụ thuộc trạng thái. Hỗ trợ nhập chỉ số và lưu bằng bàn phím. Tiền và ngày hiển thị theo vi-VN. Binding hai chiều đúng thời điểm và cập nhật danh sách sau khi lưu.
- Màn hình có trạng thái danh sách rỗng, đang lưu và lỗi. Kiểm tra dữ liệu tại use case kể cả khi người dùng bỏ qua validation UI. Mỗi thao tác dùng DbContext ngắn hạn. Không đặt SQL hoặc công thức giá vào code-behind.

## Các mốc thực hiện theo thứ tự
**M0 – Phân tích.** Viết docs/phan-tich.md gồm bối cảnh chi nhánh giả lập, dữ liệu đầu vào/đầu ra, tác nhân, bảng yêu cầu chức năng, giả định, luồng chính/ngoại lệ của ghi điện, phát hành và thu tiền. Tạo docs/thiet-ke.md có ERD Mermaid, sơ đồ thành phần, trình tự phát hành, phác thảo màn hình, từ điển dữ liệu và ràng buộc. Không bịa rằng nhóm đã phỏng vấn chi nhánh.
**M1 – Lõi có thể kiểm chứng.** Khởi tạo solution và bộ tính bậc. Viết xUnit Theory dùng toàn bộ bảng chuẩn. Kiểm thử biểu lỗi, chỉ số âm/giảm, làm tròn đúng 0,5 đồng với biểu test riêng. Build và test trước khi làm UI.
**M2 – Một luồng chạy xuyên suốt.** Migration và seed KH001 chưa có hóa đơn để demo. Từ WPF nhập 1.375 → xem trước → phát hành → đóng/mở app → tra lại hóa đơn. Test tích hợp trên SQLite thật cho uniqueness, rollback và đọc lại snapshot. Ghi lệnh chạy và đường dẫn DB.
**M3 – Hoàn thiện nghiệp vụ.** Quản lý hộ/công tơ, phiên bản giá, ghi điện kỳ sau, thu tiền, báo cáo, in. Test thiếu kỳ, thiếu giá, hai thao tác phát hành/thu trùng, thay đổi giá hoặc tên khách sau phát hành và hai kỳ liên tiếp. Kiểm tra báo cáo bằng ít nhất một ca đã thu và một ca chưa thu.
**M4 – Bàn giao.** Chạy restore/build/test ở thư mục solution, publish bản Release win-x64 self-contained vào artifacts/publish; ghi chính xác lệnh có tên project. Soạn README chạy từ mã nguồn và từ thư mục publish, docs/demo.md (kịch bản 5 phút), docs/nghiem-thu.md (yêu cầu → màn hình → test → kết quả), dàn ý 8 slide và phân công có thể gộp cho nhóm 4–6 người. Chỉ đánh dấu thao tác in/giao diện là đạt nếu thực sự đã quan sát. Ghi hạn chế, điều kiện Windows và các bước còn cần kiểm tra.

Kết thúc bằng bảng mốc, tệp chính, số test pass/fail đã quan sát, lệnh chạy app và cách tái hiện ca 125 kWh. Nếu thiếu Windows SDK/runtime, hoàn thiện phần độc lập, ghi lỗi chính xác và lệnh kiểm tra lại trên Windows. Không thay nền tảng đích. Không dừng sau khi sinh kế hoạch.
