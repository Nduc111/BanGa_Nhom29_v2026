# Bắn Gà Vũ Trụ

Game bắn gà 2D cho Windows của **Nhóm 29**, phát triển bằng Unity và C#. Game có ba chế độ, hệ thống lưu trận và bảng xếp hạng riêng theo từng chế độ.

| Chế độ | Mục tiêu |
| --- | --- |
| Chiến dịch | Vượt qua sáu màn và hạ boss. |
| Endless | Sống sót qua các đợt quái. Boss xuất hiện mỗi 10 đợt. |
| Boss Rush | Hạ hai boss liên tiếp với một mạng. |

[Báo cáo PDF](Docs/Report/Bao_Cao_Ban_Ga_Nhom29.pdf) · [Slide](Docs/Presentation/ProjectBanGaNhom29_final.pptx) · [Video demo](Docs/Presentation/VideoDemo_final.mp4) · [Sơ đồ UML](Docs/UML.md)

## 1. Chạy bản Windows có sẵn

Bản build chạy offline trên Windows x64 và không cần cài Unity.

1. Nhận gói Windows `BanGa_Nhom29_Windows_x64.zip` từ nhóm rồi giải nén toàn bộ.
2. Mở thư mục đã giải nén và chạy **`BanGaVuTru.exe`**.
3. Chọn **Chơi mới**, chọn chế độ, rồi bấm **Chọn màn** ở Chiến dịch hoặc **Bắt đầu** ở Endless và Boss Rush.

Khi chuyển game sang máy khác, sao chép nguyên thư mục đã giải nén. Giữ `BanGaVuTru_Data`, `UnityPlayer.dll` và các tệp đi kèm ở cạnh `BanGaVuTru.exe`. Repo chứa mã nguồn. Để tự tạo gói chạy, làm theo mục 3.

## 2. Cài Unity và mở mã nguồn

1. Cài **Unity Hub**, đăng nhập và kích hoạt giấy phép phù hợp. [Hướng dẫn Unity Hub](https://docs.unity.com/en-us/hub)
2. Cài Editor **Unity 6000.6.10f1**, đúng phiên bản lưu trong [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt). [Trang tải đúng bản Unity](https://unity.com/releases/editor/whats-new/6000.6.10f1)
3. Ở tab **Code**, clone bằng GitHub Desktop hoặc chọn **Download ZIP** rồi giải nén. Nếu bạn đang xem một nhánh cụ thể, hãy chọn đúng nhánh đó khi lấy mã nguồn.
4. Trong Unity Hub, vào **Projects** và thêm thư mục vừa lấy về. Chọn thư mục chứa **`Assets`**, **`Packages`** và **`ProjectSettings`**. Đợi Unity import lần đầu.
5. Trong cửa sổ **Project** của Unity, mở scene [Scene_Main.unity](Assets/Scenes/Scene_Main.unity) tại `Assets/Scenes/Scene_Main.unity`, rồi bấm **Play**. Sau màn tải, game sẽ vào menu chính.

## 3. Build bản Windows x64

1. Mở project trong Unity. Nếu Editor thiếu hỗ trợ build Windows, bổ sung **Windows Build Support (Mono)** cho phiên bản đang dùng. [Thành phần cài đặt Unity 6000.6.10f1](https://unity.com/releases/editor/whats-new/6000.6.10f1)
2. Trên thanh menu Editor, chọn **Bắn Gà → Build Windows x64**.
3. Khi build xong, mở **`Build/Windows/BanGaVuTru.exe`** để chạy. Để gửi cho người khác, nén toàn bộ nội dung `Build/Windows` thành `BanGa_Nhom29_Windows_x64.zip`.

[Quy trình kiểm tra từ bản tải sạch và hồ sơ bàn giao](Docs/GitVaBanGiao.md#kiểm-tra-từ-bản-tải-sạch)

## 4. Điều khiển và lưu trận

| Thao tác | Phím mặc định |
| --- | --- |
| Di chuyển | WASD hoặc phím mũi tên |
| Bắn | Giữ Space |
| Phóng tên lửa | E |
| Tạm dừng | Esc |

- Vào **Hướng dẫn** trên menu chính để xem điều khiển và công dụng của bảy vật phẩm rơi. Vào **Cài đặt** để chỉnh âm lượng hoặc bật, tắt riêng nhạc nền và hiệu ứng.
- Để lưu, nhấn **Esc → Lưu trận** và chọn một trong ba ô khi lưu lần đầu. Các lần lưu tiếp của cùng trận cập nhật ô đó. Mở **Tải trận** từ menu chính hoặc màn tạm dừng để chơi tiếp.
- Nếu thoát khi có tiến độ chưa lưu, chọn **Có, lưu rồi thoát** để lưu trước khi rời trận. Khi trận đã kết thúc, ô lưu của trận đó được giải phóng.

## 5. Chạy kiểm thử tự động

Cài **.NET SDK 10** và **PowerShell 7**, rồi mở terminal ở thư mục gốc của repo. [Tải .NET SDK 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) · [Cài PowerShell 7](https://learn.microsoft.com/en-us/powershell/scripting/install/install-powershell-on-windows?view=powershell-7.6)

```powershell
dotnet build ./BanGa_Nhom29_v2026.sln -c Release
dotnet ./Tests/ContractRunner/bin/Release/net10.0/ContractRunner.dll
pwsh -NoProfile -File ./Tests/Run-CoreRetest.ps1
```

Solution chứa thư viện C# thuần **BanGa.Core** và hai chương trình **CoreRunner**, **ContractRunner**. [ContractRunner](Docs/Design/SOLID-Patterns.md) kiểm tra riêng 7 trường hợp thay thế phụ thuộc, không liên kết mã chiến đấu thật. Thư viện biên dịch từ cùng mã Core mà Unity sử dụng. Bộ test đọc cấu hình hiện hành của game và chạy unit test, integration test, regression test cùng các kịch bản mô phỏng khi Unity đang đóng. Kết quả nằm trong `TestResults/core-results.csv`, log trong `TestResults/core-console.log`. Thêm `-CaseId UT-17` để chạy riêng ca kiểm tra va chạm của đạn nhanh.

### Kết quả trên mã nộp

| Phạm vi | Kết quả | Minh chứng |
| --- | ---: | --- |
| CoreRunner Release | 78/78 | [31 đơn vị, 15 tích hợp, 8 hồi quy, 24 mô phỏng](Docs/QA/AutomatedTests/README.md) |
| Chạy riêng từng ca đơn vị thuộc bộ trên | 31/31 | [Kết quả theo mã UT](Docs/QA/AutomatedTests/unit-isolated.csv) |
| ContractRunner | 7/7 | [Hợp đồng phiên chơi](Docs/QA/ContractTests/README.md) |
| Phương thức Core đã gọi | 116/119 | [Bộ đếm trên bản sao](Docs/QA/CodeAudit/README.md) |
| Chơi chéo sau sửa lỗi | 15/15 | [Xác nhận chung của nhóm](Docs/QA/Playtesting/README.md) |

## 6. Tìm mã nguồn và tài liệu

GameBootstrap khởi tạo phiên và cung cấp bộ xử lý chiến đấu. GameSession quản lý tiến trình qua [ICombatLoop](Assets/Scripts/Core/BattleContracts.cs). [CombatLoop](Assets/Scripts/Core/CombatLoop.cs) điều phối tàu, địch, va chạm và vật phẩm.

| Đường dẫn | Nội dung |
| --- | --- |
| [Assets/Scripts/Core](Assets/Scripts/Core) | Vòng lặp game, luật chơi, chiến đấu, AI và va chạm bằng C# thuần. |
| [src/BanGa.Core](src/BanGa.Core) | Dự án thư viện .NET biên dịch mã nguồn Core để dùng bên ngoài Unity. |
| [Assets/Scripts/Presentation](Assets/Scripts/Presentation) | Menu, HUD, nhập liệu, hình ảnh và âm thanh. |
| [Assets/Scripts/Infrastructure](Assets/Scripts/Infrastructure) | Đọc cấu hình, lưu cài đặt, lưu trận và bảng xếp hạng. |
| [Assets/StreamingAssets/Configs](Assets/StreamingAssets/Configs) | JSON mô tả sáu màn, cân bằng game và quy tắc Endless. |
| [Assets/Resources](Assets/Resources) | Hình ảnh, hiệu ứng âm thanh WAV/OGG và nhạc nền MP3. |
| [Tests](Tests) | Mã kiểm thử và script chạy bộ test Core. |

[Thiết kế và cài đặt](Docs/AsBuilt.md) · [Sơ đồ UML và luồng xử lý](Docs/UML.md) · [Git và hồ sơ bàn giao](Docs/GitVaBanGiao.md)
