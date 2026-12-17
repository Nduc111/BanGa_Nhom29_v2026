# Bắn Gà Vũ Trụ

Dự án Unity 6 của nhóm 29. Mở thư mục này bằng Unity Hub, mở `Assets/Scenes/Scene_Main.unity` và bấm **Play**. Có thể dùng Unity **6000.6.10f1**, phiên bản dùng để dựng project. Để xuất bản Windows x64, chọn **Bắn Gà → Build Windows x64**. Unity sẽ đặt bản thực thi và thư mục dữ liệu cạnh nhau trong `Build/Windows/`.

| Thao tác | Phím mặc định |
|---|---|
| Di chuyển | WASD hoặc mũi tên |
| Bắn | Space |
| Tên lửa | E |
| Tạm dừng | Esc |

Trong **Chơi mới**, chọn Chiến dịch, Endless hoặc Boss Rush rồi xác nhận bằng **Chọn màn** hoặc **Bắt đầu**. Chiến dịch có sáu màn. Khi tạm dừng, chọn một trong ba ô cho lần lưu đầu tiên của mỗi trận. Lưu tiếp sẽ cập nhật ô đã chọn, kể cả sau khi tải lại trận. Có thể tải trận từ Menu chính hoặc màn Tạm dừng. Mục **Cài đặt** lưu âm lượng và trạng thái bật/tắt riêng cho nhạc nền và hiệu ứng. Mục **Hướng dẫn** trình bày điều khiển và tác dụng của bảy vật phẩm rơi.

Nếu các ô của bản cũ chứa cùng một trạng thái trận, danh sách chỉ hiện bản lưu mới nhất. Game giữ các bản trùng trong thư mục `save_duplicate_backups` của hồ sơ người chơi khi ghi ô lưu tiếp theo.

Nếu rời trận khi có tiến độ chưa lưu, chọn **Có, lưu rồi thoát** để cập nhật ô cũ trước khi thoát. Với trận chưa từng lưu, chọn ô lưu trước. Bạn cũng có thể thoát mà giữ mốc lưu trước đó hoặc quay lại trận.

Khi trận kết thúc vì thắng hoặc thua, game giải phóng ô lưu của trận đó. Bản lưu được chuyển vào thư mục `save_completed_backups` của hồ sơ người chơi.

## Project

- `Assets/Scripts/Core` chứa vòng lặp, điều khiển, thể trạng, chiến đấu, va chạm, AI, chế độ và dữ liệu chung trong `CI.Core.Domain`. Assembly `CI.Core` dùng C# thuần.
- `Assets/Scripts/Infrastructure` đọc cấu hình, lưu thiết lập, snapshot và bảng xếp hạng.
- `Assets/Scripts/Presentation` chuyển các màn từ thiết kế Stitch sang Unity Canvas và kết nối HUD, input cùng âm thanh.
- `Assets/StreamingAssets/Configs` chứa sáu màn, cân bằng tàu, quái, vũ khí, vật phẩm và quy tắc sinh đợt Endless.

Ảnh nền Stitch và các texture gameplay nằm trong `Assets/Resources/Art`. Các clip hiệu ứng OGG nằm trong `Assets/Resources/Audio/Effects`, còn các bản nhạc MP3 nằm trong `Assets/Resources/Audio/Theme`. Nhạc Christmas lặp ngoài trận và tiếp tục từ chỗ đã dừng khi rời trận. Trong trận, CIU Boss Music 1 phát lặp. Màn kết quả phát Game Over hoặc Mission Complete một lần. Bản Windows sử dụng tài nguyên đóng gói và chạy offline.

[Thiết kế và cài đặt theo mã hiện tại](Docs/AsBuilt.md) · [Sơ đồ UML và luồng chạy](Docs/UML.md)

## Kiểm thử tự động

Cài .NET SDK 10 và PowerShell 7. Từ thư mục gốc của repo, chạy bộ kiểm thử Core bằng lệnh sau.

```powershell
pwsh -NoProfile -File ./Tests/Run-CoreRetest.ps1
```

Bộ chạy biên dịch trực tiếp mã C# trong `Assets/Scripts/Core`, đọc các cấu hình game hiện hành và chạy unit test, integration test, regression test cùng các kịch bản mô phỏng. Không cần mở Unity. Kết quả từng ca nằm trong `TestResults/core-results.csv` và log nằm trong `TestResults/core-console.log`. Dùng `-CaseId UT-17` để chạy riêng ca va chạm của đạn nhanh.
