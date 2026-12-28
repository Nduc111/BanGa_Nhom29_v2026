# SOLID và sáu mẫu thiết kế

Đọc cùng [UML](../UML.md) và ba tệp [Combat](../../Assets/Scripts/Core/Combat.cs), [Enemies](../../Assets/Scripts/Core/Enemies.cs), [Shared](../../Assets/Scripts/Core/Shared.cs).

## Từ hành vi đến mẫu thiết kế

| Mẫu và nhóm | Điểm nhận diện | Quan sát và lý do lựa chọn |
|---|---|---|
| Factory Method · khởi tạo | EnemyCreator.CreateEnemy, ChickenCreator và BossCreator | Khi pool cần một đối tượng mới, loại creator quyết định cách dựng gà hay boss. Lấy lại đối tượng có sẵn từ pool là bước khác. |
| Decorator · cấu trúc | WeaponDecorator, RapidFireDecorator, PiercingDecorator | Nhặt hai hiệu ứng có thể vừa bắn nhanh vừa xuyên. Bọc IWeapon tránh phải tạo lớp riêng cho mọi tổ hợp. UT-30 kiểm hiệu ứng không rò sang lần dùng sau. |
| Command · hành vi | InputHandler → ICommand → IGameControls | Nhấn E chuyển thành LaunchMissileCommand. Lớp nhận phím không tự xử lý sát thương. IT-01 kiểm đường nhập và hành động trong một tick. |
| Observer · hành vi | IGameEventBus, GameEventBus | Khiên bật hoặc hết hiệu lực phát sự kiện để phía trình bày phản hồi. UT-12 kiểm số lần báo, không đo âm lượng thực. |
| Strategy · hành vi | IMovementStrategy, IAttackStrategy | SineMovement và BezierDiveMovement cho hai quỹ đạo khác nhau. AimedAttack tách lựa chọn hướng bắn khỏi đường bay. |
| State · hành vi | BossStateBase, EnteringState, StaggeredState và các pha chiến đấu | Boss đang vào sân chưa nhận sát thương. Hết choáng phải quay về pha phù hợp. IT-10 và RG-04 phân biệt khôi phục và chuyển pha. |

## Năm câu hỏi khi review

- **SRP** — Khi đổi cách ghi tệp, xem FileSaveStorage. GameSession quản lý trạng thái trận, không trực tiếp mở tệp JSON.
- **OCP** — Có thể thêm một chiến lược di chuyển qua IMovementStrategy. Vẫn phải đăng ký tại nơi chọn chiến lược và kiểm dữ liệu cấu hình liên quan.
- **LSP** — Với nhà cung cấp địch thay thế, mục tiêu vẫn phải tham gia va chạm và nhận sát thương đúng hợp đồng. RG-08 kiểm đường thay thế này.
- **ISP** — IDamageable mô tả khả năng nhận sát thương, IStaggerable mô tả khả năng bị choáng. Không buộc mọi đối tượng nhận sát thương phải có hành vi của boss.
- **DIP** — GameSession nhận IEnemyPool và phía nhập liệu gọi IGameControls. Có thể chạy CoreRunner tách khỏi vòng đời Unity.

## Giới hạn của bằng chứng

Sơ đồ và ca thử cho phép đọc ngược từ hành vi vào mã. Muốn đánh giá khả năng mở rộng trực tiếp, cần quan sát thay đổi thật, số điểm phải sửa và kết quả chạy lại. Tài liệu này không ghi nhận một lượt thực hành cá nhân.
