# Kiểm thử hợp đồng phiên chơi

[ContractRunner](../../../Tests/ContractRunner/Program.cs) chạy độc lập với phần chiến đấu thật. Các lớp thay thế ghi nhận lệnh và mô phỏng mất mạng. [Kết quả Release](results.tsv) gồm 7/7 ca đạt trên mã 72c0c3f.

| Ca | Điều kiện kiểm tra |
| --- | --- |
| DI01–02 | Khởi tạo đúng đợt và chuyển lệnh tới bộ xử lý một lần. |
| DI03–04 | Tạm dừng chặn bước mô phỏng. Lệnh cũ không lặp lại khi tiếp tục. |
| DI05–06 | Sát thương đặt lại combo. Phiên đã giải phóng không còn nhận sự kiện. |
| DI07 | Thay bộ xử lý khi tạo phiên mới mà không ảnh hưởng phiên cũ. |

Sau khi build theo [README](../../../README.md), chạy `dotnet Tests/ContractRunner/bin/Release/net10.0/ContractRunner.dll`. Các ca này được thống kê riêng với CoreRunner.
