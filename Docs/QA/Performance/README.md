# Hiệu năng và độ bền

## Hiển thị Windows trong đợt QA giai đoạn 2

[CSV sáu lần đo](display-benchmark.csv) ở 1280 × 720. Mỗi cảnh chạy ba lần, mỗi lần xấp xỉ 60 giây. Khoảng dưới đây lấy giá trị nhỏ nhất và lớn nhất của ba lần, không gộp khung hình của các lần chạy.

| Cảnh | FPS trung bình mỗi lần | FPS nhóm 1% thấp | p95 thời gian khung |
|---|---:|---:|---:|
| Thường | 164,80–164,95 | 146,07–159,00 | 6,08 ms |
| Boss | 164,49–164,80 | 124,94–146,02 | 6,08 ms |

Lần boss thứ hai có 1% thấp nhất dù FPS trung bình gần cảnh thường. Khi kiểm lại, ưu tiên lưu thời gian từng khung quanh lúc có nhiều hiệu ứng. Unity dành trước 280,25 MiB trong sáu mẫu. Mono đang sử dụng tăng từ 2,56 lên 6,68 MiB giữa mẫu đầu và cuối. Sáu mẫu ngắn chưa xác định nguyên nhân tăng bộ nhớ.

## Logic Core tại b87632e

[Bảng tải riêng](headless-performance.csv) không dựng hình. Cột p95_ms là thời gian mà khoảng 95% bước xử lý không vượt quá.

| Kịch bản | Tick | p95 (ms) | Tick sai |
|---|---:|---:|---:|
| Thường | 1.800 | 0,0100 | 0 |
| Tăng tải | 1.800 | 0,0508 | 0 |
| Chạm trần đạn | 1.800 | 0,0999 | 0 |
| Độ bền | 108.000 | 0,0094 | 0 |

108.000 tick ở 60 tick/giây tương đương 1.800 giây trong thế giới game. Không quy đổi kết quả này thành 30 phút chạy cửa sổ liên tục. Khi so hai bản, giữ cùng cấu hình máy, độ phân giải, chế độ hiển thị và kịch bản. Báo riêng bộ nhớ, GC, p95 và 1% thấp.
