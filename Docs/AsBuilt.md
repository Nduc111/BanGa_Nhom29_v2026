# Bắn Gà Vũ Trụ · khảo sát, thiết kế và cài đặt

Tài liệu mô tả thiết kế và cài đặt theo sản phẩm giai đoạn 2, sử dụng Unity **6000.6.10f1**, C# và Windows x64. Xem cùng [slide bàn giao](Presentation/ProjectBanGaNhom29_final.pptx) và [sơ đồ triển khai](UML.md).

## Từ thao tác tới một bước mô phỏng

[GameBootstrap](../Assets/Scripts/Presentation/GameBootstrap.cs) đọc đầu vào qua InputHandler. Khi người chơi bắn, FireCommand gọi RequestFire trên [GameSession](../Assets/Scripts/Core/GameSession.cs). Mỗi bước 1/60 giây, phiên chuyển lệnh qua [ICombatLoop](../Assets/Scripts/Core/BattleContracts.cs). [CombatLoop](../Assets/Scripts/Core/CombatLoop.cs) cập nhật tàu, địch, va chạm và vật phẩm. Phiên đọc trạng thái sau bước để quyết định kết quả hoặc sinh đợt tiếp theo.

## Khảo sát và các chế độ

Người chơi điều khiển một phi thuyền trong sân chơi cố định 16×9, tránh trứng/quái, bắn, dùng tên lửa và thu vật phẩm. Một lượt kết thúc khi hết mạng, hoặc khi hoàn thành điều kiện của chế độ. 

| Chế độ | Phạm vi và tiến trình |
|---|---|
| Chiến dịch | L1 đội hình/thả trứng, L2 bay hình sin, L3 bổ nhào Bézier, L4 Gà Mẹ, L5 xạ thủ ngắm đón đầu và gà giáp, L6 Robot quét laser. Chọn một trong sáu màn trước khi bắt đầu |
| Endless | Ngân sách tăng theo đợt. Boss xuất hiện mỗi 10 đợt, luân phiên Gà Mẹ và Robot. Bảng xếp hạng ưu tiên thời gian sống |
| Boss Rush | Hai boss liên tiếp, mỗi lượt một mạng. Chỉ lượt hạ đủ hai boss ghi bảng xếp hạng, ưu tiên thời gian thấp hơn |

## Cây chức năng và Use Case

- **Menu và chuẩn bị** gồm Chơi mới, chọn chế độ, chọn màn Chiến dịch, bắt đầu, tải trận, cài đặt âm thanh, hướng dẫn, bảng xếp hạng và xác nhận thoát.
- **Trận đấu** gồm di chuyển, bắn, tên lửa, AI, boss/đợt quái, vật phẩm, tính điểm, HUD, tạm dừng, tiếp tục, lưu/tải và xác nhận về menu.
- **Sau trận** gồm kết quả thắng/thua, điểm/thời gian/đợt, trạng thái ghi hạng, chơi lại, xem bảng xếp hạng và về menu.
- **Dữ liệu** gồm nạp cấu hình màn/cân bằng, tệp lưu ba ô, tệp thiết lập âm thanh và bảng xếp hạng chia theo chế độ.

| UC | Nhánh theo thiết kế | Điểm vào UGUI và triển khai |
|---|---|---|
| UC01 · Điều khiển và bắn | TV1 | HUD và `UnityKeyboard`, `InputHandler`, `IGameControls`, các command |
| UC02 · Thu vật phẩm và nâng cấp | TV1 | HUD, `CombatLoop.TickItems`, `Spaceship.Collect`, `BattleArt.Pickup` |
| UC03 · Dùng tên lửa | TV1 | Phím E, số tên lửa trên HUD, `LaunchMissileCommand`, `CombatLoop.LaunchMissile` |
| UC04 · Lưu và tải | TV1 | Pause → Lưu, Menu/Pause → Tải, `GameSession.Capture`, `FileSaveStorage` |
| UC05 · Cài đặt âm thanh | TV1 | Hai slider và hai nút bật/tắt BGM/SFX, mặc định, lưu hoặc quay lại. Phím mặc định ghi ở Hướng dẫn |
| UC06 · Chọn chế độ, màn và bắt đầu | TV2 | `ModePanel`, `LevelPanel`, `GameConfig.RulesFor` |
| UC07 · Tạm dừng và tiếp tục | TV2 | Nút trên HUD hoặc Esc, Pause và `TogglePauseCommand` |
| UC08 · Đánh boss | TV2 | Thanh boss ngoài sân, cue cảnh báo, `Boss`, `BattleSceneArt` |
| UC09 · Endless và Boss Rush | TV2 | Chọn chế độ, `EndlessMode`/`BossRushMode`, HUD theo mode |
| UC10 · Kết quả, chơi lại và BXH | TV2 | `EvaluateOutcome`, `FinishMatch`, `ResultPanel`, `HighScoreTable` |

## Luật ↔ mã nguồn ↔ ca kiểm thử

Thông số dưới đây mô tả bản cấu hình mặc định. Hành vi rơi và các điều chỉnh kỹ thuật giữ hợp đồng của game đã chốt.

| Mã | Luật được thi hành | Điểm trong mã | Ca chính |
|---|---|---|---|
| R01 | Tàu bắt đầu 100 HP, ba mạng. Boss Rush một mạng | `GameSession.NewGame`, `Health` | UT-01/02, IT-14, UP-05/06 |
| R02 | Mỗi lần nổ mất một mạng, hạ một cấp súng, không chiến đấu khi nổ. Hồi sinh có hai giây bất tử | `Spaceship.TakeDamage`, `ShipStateMachine` | UT-06–09, IT-06 |
| R03 | Mất mạng cuối thì thua | `GameSession.EvaluateOutcome` | IT-04, UP-10 |
| R04 | Hết đợt trong Chiến dịch hoặc hạ đủ hai boss trong Boss Rush thì thắng | `IModeRules.Complete` và `EvaluateOutcome` | IT-03/09/14, SIM-01–18/22–24 |
| R05 | Cùng một tick thỏa điều kiện thắng và thua, xét thua trước | `EvaluateOutcome` | IT-04 |
| R06 | Điểm gốc × combo × hệ số khó. Combo tối đa ×5, cửa sổ 1,5 giây, nhận sát thương thì reset | `ScoreSystem`, `GameSession.OnEvent` | UT-14–16, IT-06/08 |
| R07 | Tinh thể nâng súng đến cấp 5. Nhặt tinh thể ở cấp 5 nhận 500 điểm | `Spaceship.Collect` | UT-06/10/11/29 |
| R08 | Tối đa 5 tên lửa, tác động toàn sân. Boss chịu 30% sát thương quy định và choáng 1,5 giây | `LaunchMissile`, `Boss.Stagger` | UT-13/23, IT-05/10/11, RG-01/02/04 |
| R09 | Đạn, thân quái và vật phẩm kiểm va chạm riêng. Laser còn sát thương khi nguồn Robot đang quét | `CombatResolver`, `SpatialHashGrid`, `ContinuousCollision`, `TickItems` | UT-17–19/22/31, IT-06–08/11, RG-01/02/08 |
| R10 | Vật phẩm chọn theo trọng số. Một lần hạ gà không rơi đồ giữ nguyên pity. Sau 12 vật phẩm thường liên tiếp, lần hạ địch kế tiếp bảo đảm rơi đồ hiếm và reset pity | `LootTable.EnemyKilled` | UT-21, RG-06 |
| R11 | Endless tính ngân sách theo số đợt và cap quái. Boss luân phiên ở đợt 10, 20, … | `EndlessWaveGenerator`, `HighScoreTable` | UT-27/28, RG-05, UF-10/12 |
| R12 | Save khi Pause. Snapshot lưu ship, địch/boss, đạn, loot, RNG, thời gian, điểm và đợt trên cùng schema | `GameSession.Capture`, `GameSnapshot`, `FileSaveStorage` | IT-02/12/15, UF-04–08, RG-03/07, RW-01/02, UP-12 |

## Dữ liệu, thuật toán và các mẫu thiết kế

- `Assets/StreamingAssets/Configs` chứa `level_01.json` đến `level_06.json`, `endless.json` và `balance.json`. Balance thống nhất tàu, súng, quái và vật phẩm. Sửa chỉ số hoặc đợt trong schema của sáu màn không đòi build lại. Thêm màn mới là thay đổi cấu hình cùng logic danh mục.
- Dữ liệu người chơi dùng `Application.persistentDataPath`. `save_slot_*.json` có schema 1, payload và checksum. Capture tạo một bản tách riêng, giữ định dạng lưu cũ. `settings.json` giữ BGM/SFX. `leaderboard.json` giữ tối đa 10 thành tích mỗi mode.
- Spatial Hash thu hẹp đối tượng theo ô của vùng quét. Chi phí phụ thuộc số ô phủ và số ứng viên. CCD giải thời điểm giao nhau của hai hình tròn O(1) mỗi cặp. Loot tạo tổng trọng số O(n) rồi tìm O(log n).
- Bézier tạo bảng mẫu theo chiều dài cung O(N), lấy vị trí O(log N). Intercept giải tối đa phương trình bậc hai O(1) và chọn nghiệm dương. Endless chọn quái mua được theo ngân sách O(T·k), với T là trần quái và k là số loại thường.
- Command ánh xạ input vào `IGameControls`. Observer phát cue tới HUD và âm thanh. Decorator cộng dồn bắn nhanh/xuyên. Strategy tách hướng bay/tấn công. State điều phối boss. Factory Method tạo gà/boss, và `IEnemyPool` cho phép thay nhà cung cấp địch từ nơi dựng trận.

Ma trận này ghi phần triển khai của sản phẩm. Phân công theo tài liệu là mốc đối chiếu, còn minh chứng từng người thực hiện nằm ở phiếu playtest và hồ sơ bảo vệ của nhóm.

## Đặc tả chi tiết

- [Đặc tả 10 use case](Design/UseCases.md) — điều kiện, luồng chính, ngoại lệ và kết quả.
- [Cấu trúc dữ liệu và vòng đời bản lưu](Design/DataSchema.md) — đọc cấu hình, khôi phục và phân hạng.
- [Sáu thuật toán trong một trận](Design/Algorithms.md) — giả mã bằng lời, chi phí và ca biên.
- [SOLID và sáu mẫu thiết kế](Design/SOLID-Patterns.md) — từ thao tác trên màn hình đến hợp đồng C#.
