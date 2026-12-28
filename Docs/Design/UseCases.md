# Đặc tả 10 use case

Tác nhân chính là người chơi. Mã UC khớp với [cây chức năng](../AsBuilt.md). Các mã UT, IT, RG thuộc bộ kiểm thử Core. UP là phép kiểm trên bản Windows QA. Mỗi ca chỉ xác nhận phần hành vi mà nó thực sự đi qua.

| Mã và mục tiêu | Điều kiện vào | Luồng chính | Ngoại lệ hoặc nhánh khác | Hậu điều kiện và ca đối chiếu |
|---|---|---|---|---|
| UC01 Điều khiển và bắn | Tàu còn hoạt động | Nhận hướng, chuẩn hóa, di chuyển rồi xử lý bắn | Chặn vượt biên và chặn phát bắn khi đang hồi | Tàu trong sân, chỉ tạo đạn khi hợp lệ. UT-04, UT-05, UT-09, IT-01 |
| UC02 Thu vật phẩm | Vật phẩm còn trong sân | Chạm vật phẩm, áp hiệu ứng và bỏ vật phẩm khỏi sân | Nhặt tinh thể khi đã tối đa thì nhận điểm | Hiệu ứng áp một lần. UT-10, IT-08 |
| UC03 Phóng tên lửa | Đang chơi | Nhấn E, tiêu hao tên lửa và xử lý sát thương | Hết đạn thì báo cạn, boss đang vào sân chưa bị choáng | Cập nhật số đạn và trạng thái boss. UT-13, UT-23, IT-05 |
| UC04 Lưu và tải | Lưu khi tạm dừng, tải từ menu hoặc tạm dừng | Chụp trạng thái, ghi một ô rồi chọn lại ô để phục hồi | Ô lỗi bị khóa. Chơi tiếp và lưu lại cùng trận dùng ô cũ | Dữ liệu không đổi theo trận đang chạy sau khi chụp. IT-02, RG-07, UP-09, UP-12 |
| UC05 Âm thanh | Mở cài đặt | Chỉnh hai kênh, bật hoặc tắt rồi lưu | Hủy bản nháp thì giữ giá trị đã lưu | Mở lại ứng dụng giữ cấu hình. UP-07, UP-12 |
| UC06 Chọn màn | Ở menu chính | Chọn Chơi mới, Chiến dịch, xác nhận, chọn một trong sáu màn rồi bắt đầu | Chỉ chọn chế độ chưa khởi chạy | Trận áp dụng cấu hình màn đã chọn. UP-02 |
| UC07 Tạm dừng | Trận đang chạy | Esc hoặc nút tạm dừng, sau đó tiếp tục | Hủy yêu cầu về menu thì trở về màn tạm dừng | Không mất thời gian mô phỏng khi dừng. IT-02, UP-04 |
| UC08 Đánh boss | Đến đợt có boss | Né đòn, gây sát thương và theo dõi chuyển pha | Tên lửa có thể ngắt laser. Hết choáng không báo lại cùng pha | Xử lý đợt kế hoặc kết thúc theo chế độ. RG-01, RG-02, IT-10 |
| UC09 Chơi chế độ phụ | Ở mục chọn chế độ | Chọn rồi xác nhận Endless hoặc Boss Rush | Endless gặp boss mỗi 10 đợt. Boss Rush chỉ có một mạng | Tiến trình theo quy tắc đã chọn. UT-27, IT-14, UP-05, UP-06 |
| UC10 Kết quả và xếp hạng | Đã đạt điều kiện kết thúc | Xem kết quả và thứ hạng, chọn chơi lại | Cùng tick hạ địch cuối và hết mạng thì xử thua. Boss Rush thua không ghi hạng | Chơi lại tạo trạng thái mới. IT-04, IT-13, UP-10 |

## Một đường kiểm tra xuyên chức năng

Chọn L3 (UC06), điều khiển tàu (UC01), tạm dừng (UC07), lưu rồi tải lại từ menu (UC04). So màn, đợt, máu và điểm trước khi tiếp tục. Nếu chỉ so tên màn, lỗi khôi phục sai trạng thái đạn hoặc kẻ địch sẽ bị bỏ sót.
