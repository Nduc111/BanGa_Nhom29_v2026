# SOLID và sáu mẫu thiết kế

Đọc cùng [UML](../UML.md) và ba tệp [Combat](../../Assets/Scripts/Core/Combat.cs), [Enemies](../../Assets/Scripts/Core/Enemies.cs), [Shared](../../Assets/Scripts/Core/Shared.cs).

## Từ hành vi đến mẫu thiết kế

| Mẫu và nhóm | Điểm nhận diện | Quan sát và lý do lựa chọn |
|---|---|---|
| Factory Method · khởi tạo | EnemyCreator.CreateEnemy, ChickenCreator và BossCreator | Khi pool cần một đối tượng mới, loại creator quyết định cách dựng gà hay boss. Lấy lại đối tượng có sẵn từ pool là bước khác. |
| Decorator · cấu trúc | WeaponDecorator, RapidFireDecorator, PiercingDecorator | Nhặt hai hiệu ứng có thể vừa bắn nhanh vừa xuyên. Bọc IWeapon tránh phải tạo lớp riêng cho mọi tổ hợp. UT-30 kiểm hiệu ứng không rò sang lần dùng sau. |
| Command · hành vi | InputHandler → MoveCommand, FireCommand hoặc LaunchMissileCommand → IGameControls | Nhấn E chuyển thành LaunchMissileCommand. Lớp nhận phím không tự xử lý sát thương. IT-01 kiểm đường nhập và hành động trong một tick. |
| Observer · hành vi | IGameEventBus, GameEventBus | Khiên bật hoặc hết hiệu lực phát sự kiện để phía trình bày phản hồi. UT-12 kiểm số lần báo, không đo âm lượng thực. |
| Strategy · hành vi | IMovementStrategy, IAttackStrategy | SineMovement và BezierDiveMovement cho hai quỹ đạo khác nhau. AimedAttack tách lựa chọn hướng bắn khỏi đường bay. |
| State · hành vi | BossStateBase, EnteringState, StaggeredState và các pha chiến đấu | Boss đang vào sân chưa nhận sát thương. Hết choáng phải quay về pha phù hợp. IT-10 và RG-04 phân biệt khôi phục và chuyển pha. |

## Năm câu hỏi khi review

- **SRP** — Khi đổi cách ghi tệp, xem FileSaveStorage. GameSession quản lý trạng thái trận, không trực tiếp mở tệp JSON.
- **OCP** — Có thể thêm một chiến lược di chuyển qua IMovementStrategy. Vẫn phải đăng ký tại nơi chọn chiến lược và kiểm dữ liệu cấu hình liên quan.
- **LSP** — Với nhà cung cấp địch thay thế, mục tiêu vẫn phải tham gia va chạm và nhận sát thương đúng hợp đồng. RG-08 kiểm đường thay thế này.
- **ISP** — IDamageable mô tả khả năng nhận sát thương, IStaggerable mô tả khả năng bị choáng. Không buộc mọi đối tượng nhận sát thương phải có hành vi của boss.
- **DIP** — GameSession nhận CreateCombat, IModeRules và IGameEventBus. CombatLoop nhận IEnemyPool. Lớp nhập liệu dùng IGameControls.

## Giới hạn của bằng chứng

Sơ đồ và ca thử cho phép đọc ngược từ hành vi vào mã. Muốn đánh giá khả năng mở rộng trực tiếp, cần quan sát thay đổi thật, số điểm phải sửa và kết quả chạy lại. Tài liệu này không ghi nhận một lượt thực hành cá nhân.

## Kiểm tra thay thế ở mục 4.5

Trong [GameBootstrap.OpenSession](../../Assets/Scripts/Presentation/GameBootstrap.cs), đối số cuối của GameSession là BuildCombat. Hàm này nhận đúng snapshot, cấu hình, bus của phiên và trả về ICombatLoop. Kiểu [IWaveGenerator](../../Assets/Scripts/Core/BattleContracts.cs) cho phép thay riêng cách sinh đợt Endless.

Chạy từ gốc dự án với .NET SDK 10.

~~~powershell
dotnet build Tests/ContractRunner -c Release --configfile Tests/CoreRunner/NuGet.Config -warnaserror
dotnet Tests/ContractRunner/bin/Release/net10.0/ContractRunner.dll
~~~

[ContractRunner](../../Tests/ContractRunner/Program.cs) chỉ liên kết bốn tệp Core. DI01–DI04 kiểm đợt, lệnh, dừng và tiếp tục. DI05–DI06 kiểm ngắt sự kiện. DI07 chọn bộ xử lý thứ hai ngay lúc tạo phiên. Thay đổi GameSession để gọi trực tiếp mã chiến đấu thật sẽ khiến dự án kiểm tra này không biên dịch.

Các lớp cùng chia sẻ GameSnapshot có thể thay đổi được. Khi bổ sung trường trạng thái cần kiểm tra lại việc sao chép, khôi phục và đồng bộ với giao diện.
