# Kiểm tra tích hợp và giao diện Windows

Các tệp sau thuộc đợt QA Windows giai đoạn 2. Bộ dò gọi callback UGUI và thao tác slider trong ứng dụng. Đây là kiểm tra kỹ thuật. Hình chụp minh họa phiên QA cũ, giao diện bản bàn giao xem [video](../../Presentation/VideoDemo_final.mp4).

| Phiên | Cách đọc | Kết quả |
|---|---|---|
| [Lần mở đầu](unity-first.csv) | UF-01…12 và RW-01…03 kiểm cấu hình, kho tệp và dữ liệu hồi phục | 15/15 tích hợp đạt |
| Cùng phiên | UP-01…10 kiểm menu, ba chế độ, tạm dừng, âm thanh, tải và chơi lại. RW-04 đi qua 20 vòng giao diện, RW-05 lưu phép đo có hiển thị | 12 đạt. UP-11 thiếu ảnh render và số đo bộ nhớ hợp lệ |
| [Khởi động lại](unity-restart.csv) | UP-12 dùng tiến trình mới mở lại thiết lập và ô L3 do tiến trình đầu tạo | 1 đạt |
| [Thiết lập hỏng](unity-bad-settings.csv) | UP-13 khởi động với dữ liệu lỗi trên hồ sơ riêng | 1 đạt, trả về mặc định và có thông báo |

Tổng hợp 30 dòng có 29 PASS và 1 INCONCLUSIVE. Trong nhóm giao diện có 14 PASS trên 15 phép kiểm, bao gồm 1 phép chưa thể kết luận. Không thay trạng thái UP-11 bằng kết quả RW-05.

## Ảnh đối chiếu theo thao tác

- [Tạm dừng](04-pause.png) — kiểm vị trí thực hiện lưu và trở lại trận. Đối chiếu UP-03, UP-04.
- [Ô lưu](09-slots.png) — kiểm trạng thái chọn ô. Dùng UP-09 và UP-12 để xác nhận khả năng tải thực tế.
- [Kết quả](10-results.png) — đối chiếu UP-10 về chơi lại. Ảnh tĩnh không xác nhận một trận mới đã được tạo.

Không dùng hồ sơ thật của người chơi để tái hiện tình huống hỏng tệp. Ghi riêng phiên bản, ô thử và các bước mở lại trước khi so kết quả.
