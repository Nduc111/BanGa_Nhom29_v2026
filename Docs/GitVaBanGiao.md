# Git và hồ sơ bàn giao

Tài liệu đối chiếu mục IV.4 và V của *Hướng dẫn xây dựng game v2026* với tiêu chí 1.4 trên sheet **Nhóm 02 người** của checklist.

## Hồ sơ

| Hạng mục | Vị trí và trạng thái |
| --- | --- |
| Mã nguồn Unity | `Assets`, `Packages` và `ProjectSettings`. Thêm thư mục gốc bằng Unity Hub. |
| Solution C# | [BanGa_Nhom29_v2026.sln](../BanGa_Nhom29_v2026.sln) chứa thư viện `BanGa.Core` và hai chương trình kiểm thử `CoreRunner`, `ContractRunner`. |
| Hướng dẫn cài đặt, build và chạy | [README.md](../README.md). |
| Thiết kế và sơ đồ | [AsBuilt.md](AsBuilt.md) và [UML.md](UML.md). |
| Slide | [ProjectBanGaNhom29_final.pptx](Presentation/ProjectBanGaNhom29_final.pptx). |
| Gói thực thi Windows x64 | `BanGa_Nhom29_Windows_x64.zip` được tạo trên máy làm dự án. Thư mục `Build` thuộc danh sách bỏ qua của Git. Khi bàn giao, gửi nguyên gói ZIP kèm mã nguồn. |
| Video demo 3–5 phút | [Xem video demo](Presentation/VideoDemo_final.mp4), 3 phút 05 giây. |
| Ma trận phân công | Xem mục **Phân công dọc** bên dưới. Dùng lịch sử Git và PR để đối chiếu phần thực hiện của từng người. |

## Mở hồ sơ từ bản tải về

1. Mở slide trong PowerPoint để theo dõi sơ đồ và các luồng của trò chơi. Slide 21 minh họa giao diện trận.
2. Mở video MP4 cùng thư mục bằng trình phát cục bộ. Nếu trình duyệt chỉ hiển thị thông tin tệp lớn, dùng nút tải của GitHub trên trang tệp.
3. Để chạy game từ gói bàn giao, giải nén cả thư mục. Giữ tệp thực thi cạnh thư mục dữ liệu và các thư viện đi kèm. Nếu chỉ tải mã nguồn, thực hiện quy trình build bên dưới.

## Kiểm tra từ bản tải sạch

1. Chuẩn bị Unity 6000.6.10f1 đã kích hoạt và hỗ trợ Windows x64 (Mono). Lấy mã nguồn vào một thư mục mới để Unity import từ đầu.
2. Thực hiện mục 3 trong [README](../README.md). Bắt đầu đo khi mở project để import và build. Sau khi build xong, mở `Build/Windows/BanGaVuTru.exe` và dừng đo khi menu chính sẵn sàng.
3. Nếu chỉ kiểm tra khả năng chạy từ gói thực thi, giải nén `BanGa_Nhom29_Windows_x64.zip` vào thư mục mới và chạy `BanGaVuTru.exe` ở đó. Ghi riêng thời gian thử gói thực thi.
4. Cài .NET SDK 10 và PowerShell 7 để build solution và chạy kiểm thử theo mục 5 trong README.

Lượt Unity bên dưới là phép đo ban đầu. [Đợt đo tại b87632e](Delivery/CleanRoom.md) được trích trong báo cáo với tổng 81,09 giây. Đợt đồng bộ mã nộp chạy lại các kiểm thử .NET.

| Kiểm tra trên máy dự án | Kết quả |
| --- | --- |
| Unity import và build Windows x64 từ `Assets`, `Packages`, `ProjectSettings` trong thư mục mới | 97,499 giây. Có bản thực thi và Unity trả mã thoát 0. |
| Khởi động bản vừa build ở chế độ headless, đo đến log menu chính sẵn sàng | 8,141 giây. Tổng hai phép đo là khoảng 1 phút 46 giây trên máy dự án. |
| `dotnet build` cấu hình Release | Thành công với 0 cảnh báo và 0 lỗi. |
| Bộ kiểm thử Core | 78/78 PASS. |

Mốc checklist là build và chạy trong tối đa 3 phút. Kết quả trên ghi nhận phép đo tự động trên máy dự án. Khi nghiệm thu, đo lại thời gian và quan sát menu trên máy dùng để chấm.

## Phân công dọc

| Thành viên | Phần phụ trách theo hướng dẫn | Ví dụ tệp và chức năng dùng để đối chiếu |
| --- | --- | --- |
| [@DanG08506](https://github.com/DanG08506) | Luật chơi và AI | Tàu và vũ khí (`Combat.cs`), va chạm và sát thương (`Collisions.cs`), hành vi của gà và boss (`Enemies.cs`). |
| [@Nduc111](https://github.com/Nduc111) | Màn chơi và UI | `GameSession.cs`, `Assets/Scripts/Presentation`, `Assets/Scripts/Infrastructure` và `Assets/StreamingAssets/Configs`. Điều phối màn và đợt, menu/HUD, lưu và tải trận, bảng xếp hạng. |

### Kiểm thử phần Luật chơi và AI

Phạm vi phụ trách của **@DanG08506** và các ca kiểm thử để đối chiếu khi báo cáo OOP:

| Mảng phụ trách | Mã nguồn | Ca kiểm thử tiêu biểu |
| --- | --- | --- |
| Tàu và vũ khí | [Combat.cs](../Assets/Scripts/Core/Combat.cs) | `UT-06` kiểm tra mất mạng và hạ cấp súng, `UT-09` kiểm tra thời gian chờ giữa các phát bắn, `UT-30` kiểm tra kết hợp bắn nhanh và bắn xuyên. |
| Va chạm và sát thương | [Collisions.cs](../Assets/Scripts/Core/Collisions.cs) | `UT-17` kiểm tra đạn nhanh đi qua mục tiêu giữa hai bước cập nhật, `UT-18` kiểm tra ranh giới va chạm, `UT-31` kiểm tra mục tiêu trải qua nhiều ô chỉ được trả về một lần. |
| Hành vi của gà và boss | [Enemies.cs](../Assets/Scripts/Core/Enemies.cs) | `UT-23` kiểm tra boss chưa nhận sát thương hoặc choáng khi đang vào sân, `UT-24` kiểm tra ngắm đón đầu, `SIM-22` đến `SIM-24` mô phỏng Boss Rush. |

Chạy lại toàn bộ bộ kiểm thử Core trên bản [`98d5f90`](https://github.com/Nduc111/BanGa_Nhom29_v2026/commit/98d5f90313df2cb3bb4e29dd07907cbeb16779e1) bằng .NET SDK 10 ở cấu hình Release. Kết quả **78/78 ca đạt**, dòng tổng kết `Total 78, failed 0`. [Hướng dẫn chạy lại](../README.md#5-chạy-kiểm-thử-tự-động).

## Nhánh, PR và minh chứng Git

Mỗi thành viên dùng tài khoản của mình, tạo nhánh từ `main` cho phần việc phụ trách, commit theo thay đổi có thể kiểm tra và mở PR vào `main`. Thành viên còn lại review thay đổi và kết quả build/test trước khi merge. Gắn PR với tệp logic và kịch bản kiểm tra liên quan để truy được phần đóng góp.

```powershell
git log --stat origin/main
git shortlog -sn --no-merges origin/main
git blame origin/main -- Assets/Scripts/Core/Combat.cs
git blame origin/main -- Assets/Scripts/Core/GameSession.cs
```

`shortlog` đếm commit theo tác giả. Khi xác định tỷ lệ đóng góp, dùng `git blame` trên các tệp logic thuộc hai phần việc và cộng số dòng được quy cho từng người. Loại tài liệu, tài nguyên hình/âm thanh, `.meta` và các tệp sinh tự động khỏi phép đếm. Trang **Pull requests** trên GitHub lưu minh chứng review và merge qua PR.

Tiêu chí 1.4 yêu cầu ít nhất **24 commit thực chất trong tối thiểu 3 tuần**, có Branch/PR/Merge và mỗi người đóng góp **40–60% mã logic**.

## Hồ sơ đối chiếu

- [Kiểm thử hợp đồng](QA/ContractTests/README.md) và [thống kê phương thức](QA/CodeAudit/README.md).

- [Đối chiếu phân công và lịch sử Git](Delivery/TeamContributions.md) — phạm vi công việc, PR và cách đọc số dòng.

- [Báo cáo môn học, 60 trang](Report/Bao_Cao_Ban_Ga_Nhom29.pdf) — trang 2–3 tự đánh giá, chương 5 kiểm thử, trang 52 đối chiếu chơi chéo. Số liệu Git trong PDF chốt tại 4279572.
- [Kiểm tra từ bản sao sạch](Delivery/CleanRoom.md) — số đo ngày 29/12 và điều kiện lặp lại.
- [Kiểm thử Core](QA/AutomatedTests/README.md) — 78 kết quả chi tiết và cách chạy lại.
- [Nhật ký lỗi và hồi quy](QA/Regression/README.md) — sáu lỗi gốc và bằng chứng trước, sau.
- [Kiểm tra khả năng phát hiện lỗi](QA/MutationTesting/README.md) — năm thay đổi có chủ đích và ca phát hiện.
- [Kiểm tra tích hợp và giao diện Windows](QA/WindowsIntegration/README.md) — kết quả qua nhiều tiến trình và giới hạn phép đo.
- [Hiệu năng và độ bền](QA/Performance/README.md) — phân biệt khung hình Windows và tick mô phỏng.
- [Phiếu chơi chéo và điều kiện nghiệm thu](QA/Playtesting/README.md) — 15 tình huống, tách kiểm tự động khỏi quan sát cá nhân.
