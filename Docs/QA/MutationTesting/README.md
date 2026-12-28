# Kiểm tra khả năng phát hiện lỗi

[CSV gốc](mutations.csv) ghi biểu thức ban đầu, biểu thức thay thế, kết quả hai lượt và mã thoát ở giai đoạn 2. Mỗi phép thử dùng một biến thể độc lập. Đối chiếu baseline PASS, mutated FAIL và processExit bằng 1 để xác nhận ca thử phát hiện biến thể.

| Ca | Lỗi cấy | Tính chất cần bảo vệ |
|---|---|---|
| UT-14 | Hạ trần combo từ 5 xuống 4 | Không giảm sai mức thưởng tối đa |
| UT-22 | Bỏ điều kiện loại trừ đạn xuyên | Giáp trước không được giảm sát thương đạn xuyên |
| UT-27 | Đổi phần dư từ 0 sang 1 | Boss xuất hiện đúng bội số chu kỳ |
| RG-02 | Thay kiểm tra nguồn laser hoạt động bằng so sánh mã âm | Tên lửa ngắt tia trước khi giải quyết va chạm |
| RG-03 | Luôn coi pha hồi phục hợp lệ | Không nhận pha sai sau khi boss bị choáng |

Cả 5 biến thể đều bị phát hiện. Đây là tỷ lệ trên 5 lỗi được chọn, không đo độ bao phủ dòng lệnh hay mọi lỗi có thể phát sinh. FAIL ở cột mutated là kết quả mong đợi. Repo chỉ lưu kết quả lịch sử, không áp dụng các biến thể vào game.
