# Điện Chi Nhánh · Bộ khởi động Antigravity IDE
1. Trên Windows, cài .NET 10 SDK và Antigravity IDE. Mở PowerShell, chạy `dotnet --list-sdks` và `dotnet new list wpf`. Cần thấy SDK 10.x và mẫu WPF. Lần restore đầu cần Internet. Ứng dụng mẫu sau khi build phải chạy ngoại tuyến.
2. Giải nén toàn bộ ZIP vào thư mục mới. Trong IDE chọn Open Folder đúng thư mục có AGENTS.md và .agents. Nếu Windows giải nén thêm một lớp thư mục, mở lớp trong.
3. Mở cuộc trò chuyện agent tại workspace. Dán đoạn sau:

Đọc AGENTS.md và toàn bộ PROMPT-TRIEN-KHAI.md. Nêu tên các skill trong .agents/skills và mục tiêu của mốc đầu. Thực hiện prompt từ M0 đến M4 ngay trong workspace này. Bắt đầu bằng đặc tả ngắn và một ca tính tay, sau đó tạo dự án và chạy kiểm thử. Cuối mỗi mốc ghi kết quả thật vào TIEN-DO.md rồi tiếp tục. Khi hết phiên, để lại đúng lệnh và bước cần chạy tiếp.

4. Để tiếp tục ở phiên khác, dán: “Đọc TIEN-DO.md, AGENTS.md và PROMPT-TRIEN-KHAI.md, kiểm tra trạng thái thật của workspace rồi hoàn thành mốc đang dở.”
5. Nếu muốn làm theo nhóm, giao từng mốc hoặc màn hình, dùng chung số liệu nghiệm thu trong prompt. Khi bảo vệ, đi từ sổ ghi điện tới hóa đơn rồi đến báo cáo và chỉ ra dữ liệu nào đóng vai trò bằng chứng tại mỗi bước.
