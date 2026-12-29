# Đối chiếu phân công và lịch sử Git

Báo cáo ở trang 50 chốt 25 commit tại [4279572](https://github.com/Nduc111/BanGa_Nhom29_v2026/tree/4279572). Hai commit tiếp theo đến 94ed817 chỉ cập nhật PDF. Đợt đồng bộ sau đó đưa mã của gói nộp lên GitHub. Số commit hiện hành có thể kiểm tra bằng `git rev-list --count origin/main` sau khi fetch. Tỷ lệ phân công trong báo cáo áp dụng cho bảy tệp trước khi tách CombatLoop.

## Lịch sử trước đợt bổ sung hồ sơ

Mốc kiểm tra là [b87632e](https://github.com/Nduc111/BanGa_Nhom29_v2026/tree/b87632e) trước đợt bổ sung hồ sơ. [Lịch sử](git-history.txt) có 11 commit từ 18 đến 28/12/2026, gồm một commit merge.

| Thành viên | Phạm vi theo nhóm | Điểm đối chiếu |
|---|---|---|
| Trần Ngọc Đức · Nduc111 | Điều phối màn, giao diện và dữ liệu | GameSession, Presentation, Infrastructure, cấu hình màn |
| Lại Nguyễn Ngọc Dũng · DanG08506 | Tàu, va chạm, địch và boss | Combat, Collisions, Enemies và các ca thử trong [bảng bàn giao](../GitVaBanGiao.md) |

[Issue 1](https://github.com/Nduc111/BanGa_Nhom29_v2026/issues/1) ghi việc xác nhận phạm vi. [PR 2](https://github.com/Nduc111/BanGa_Nhom29_v2026/pull/2) cập nhật tài liệu và kết quả kiểm thử, được hợp nhất ở 8ddb6f5. Theo nhóm, Đức nhập mã ban đầu thay cả hai.

## Đọc số liệu

[Bảng theo tệp](blame.csv) đếm các dòng do Git quy cho tác giả trong sáu tệp Core và một tệp Infrastructure. Không tính Presentation, cấu hình hay test. Cả 1.941 dòng kể cả chú thích và dòng trống thuộc Duck111. Ba tệp được giao cho Dũng có 981 dòng. Tỷ lệ 981/1.941 mô tả kích thước phạm vi giao việc. Chưa thể dùng con số này để xác nhận tỷ lệ 40–60% theo tác giả.

Để đối chiếu một tệp, chạy `git blame b87632e -- Assets/Scripts/Core/Combat.cs` ở thư mục gốc. Dùng `git log --oneline b87632e` để cố định cùng mốc khi có thêm commit. Các lần bổ sung tài liệu sau mốc này không thay đổi nguồn gốc dòng mã.
