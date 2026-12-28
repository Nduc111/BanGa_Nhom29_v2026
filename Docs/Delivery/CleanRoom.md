# Kiểm tra từ bản sao sạch

Mốc b87632e · Windows x64 Mono · Unity 6000.6.10f1 đã kích hoạt. [Dữ liệu thời gian gốc](clean-room.json).

| Khoảng đo | Điểm kết thúc | Thời gian |
|---|---|---:|
| Khởi động Editor, nhập tài nguyên và build | Editor thoát thành công | 73,57 s |
| Chạy bản vừa tạo với đồ họa tắt | Log xác nhận menu và cấu hình sẵn sàng | 7,52 s |
| Tổng | Dưới ngưỡng 180 s | 81,09 s |

## Cách lặp lại

1. Dùng thư mục mới tại đúng mốc, có Assets, Packages và ProjectSettings. Không chép Library hoặc Build cũ. Chuẩn bị sẵn module Windows và quyền chạy Editor.
2. Bắt đầu bấm giờ khi gọi Unity với các đối số `-batchmode -quit -projectPath "<thư mục mới>" -executeMethod CI.Build.BuildGame.Windows -logFile "<log build>"`. Kiểm mã thoát và sự hiện diện của Build/Windows/BanGaVuTru.exe.
3. Mở tệp vừa tạo với `-batchmode -nographics -logFile "<log game>"`. Dừng giờ khi log có dòng “Menu chính và cấu hình đã sẵn sàng”. Nếu thiếu dòng này, ghi là chưa xác nhận kể cả khi build thành công.
4. Muốn kiểm giao diện, mở lại không có các cờ trên và thử bắt đầu một trận. Ghi riêng kết quả quan sát.

Phép đo loại thời gian tải repo, cài công cụ và thao tác người dùng. Con số 106 giây trong [bảng bàn giao](../GitVaBanGiao.md) thuộc lần đo trước. Không suy ra mức tăng tốc giữa hai phiên có điều kiện bộ nhớ đệm khác nhau.
