---
name: tier-billing
description: Thực hiện và kiểm chứng tính điện bậc thang, chọn giá theo kỳ và lưu hóa đơn.
---

Đọc biểu theo ngày đầu kỳ. Kiểm tra cận tăng, bậc cuối mở và giá không âm. Với mỗi bậc hữu hạn lấy min(kWh còn lại, cận trên − cận trước), bậc cuối lấy phần dư. Bỏ dòng 0. Tổng kWh dòng phải bằng lượng tiêu thụ. Tính thuế sau khi cộng dòng. Kiểm tra bảng số chuẩn bằng test cố định độc lập với hàm tính. Khi phát hành ghi snapshot và khóa chỉ số trong một giao dịch; khi đọc lại dùng dòng đã lưu.
