# Nhật ký lỗi và hồi quy

Bảng này tổng hợp đợt khắc phục giai đoạn 2. Trong [CSV đối chiếu](regression-before-after.csv), lọc issue rồi so before_actual với after_actual. ADDED là ca mới, không phải ca đã thất bại trước khi sửa.

| Lỗi | Cách tái hiện và nguyên nhân | Kết quả sau sửa |
|---|---|---|
| BG-01 · P1 | Cho tàu đi qua phần laser vừa tắt. Gói va chạm sống lâu hơn tia nên HP từ 70 còn 40. | IT-11 và RG-02 đạt khi tắt hoặc ngắt tia. RG-01 vẫn gây sát thương lúc quét. |
| BG-02 · P1 | Tải boss đang choáng có nextPhase bằng 99 nhưng checksum đúng. Chỉ kiểm pha hiện tại khiến truy cập ngoài bảng. | UF-08, RG-03 loại trạng thái sai. IT-15 kiểm đường xử lý hết choáng. RW-01 so với tệp hợp lệ. |
| BG-03 · P2 | Để boss hồi từ choáng khi HP không đổi pha. Hàm khôi phục phát thừa sự kiện chuyển pha. | IT-10 không báo trùng. RG-04 vẫn báo nếu HP thực sự vượt ngưỡng. |
| BG-04 · P2 | Dùng điểm cơ sở 2.147.483.647 với combo 5 và hệ số 9. Tích trung gian bị tràn trước khi đổi kiểu. | UT-16 giữ kết quả 19.327.352.823. UT-15 bảo vệ trần tích lũy. |
| BG-05 · P2 | Sinh đợt Endless với ngân sách lớn. Phép tính ngân sách có thể tràn và tạo đợt trống. | UT-28, RG-05 và UF-12 có địch ở biên lớn. RW-03 chặn cấu hình không mua nổi địch. |
| BG-06 · P3 | Khởi động với thiết lập âm thanh lỗi. Dùng mặc định nhưng thiếu thông báo cho người chơi. | UP-13 ghi nhận phục hồi và hiển thị thông báo trong bản QA. |

Trong 108 dòng sau sửa có 107 PASS và UP-11 chưa đủ dữ liệu. Sáu mã lỗi có nhiều ca đối chiếu, không diễn giải số dòng là số lỗi. Khi tái kiểm, dùng dữ liệu thử riêng và lưu lại phiên bản, mã lỗi cùng cả kết quả không đạt.
