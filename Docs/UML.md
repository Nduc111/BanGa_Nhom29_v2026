# Sơ đồ triển khai Unity

Ba assembly thực thi gồm `CI.Core`, `CI.Infrastructure` và `CI.Presentation`. `Core` tắt tham chiếu engine. Các namespace Core đi theo chiều `Session → Domain/Shared, Combat → Enemies → Domain/Shared` và `Domain → Shared`. GameBootstrap truyền hàm BuildCombat khi tạo phiên. Lõi Session chỉ gọi các hợp đồng Domain/Shared. CombatLoop phối hợp tàu, va chạm và nhóm địch.

## Sơ đồ lớp tổng

Xem [báo cáo, trang 20–26](Report/Bao_Cao_Ban_Ga_Nhom29.pdf) để tra thuộc tính và phương thức. Sơ đồ này mở rộng thêm các lệnh bắn và lớp IonBlaster.

```mermaid
classDiagram
direction LR
class IGameControls {
    <<interface>>
    +SetDirection(V2)
    +RequestFire()
    +RequestMissile()
    +TogglePause()
}
class ICommand {
    <<interface>>
    +Execute(IGameControls)
}
class IInputProvider {
    <<interface>>
    +Poll() InputFrame
}
class IModeRules {
    <<interface>>
    +Wave(int, RandomState) WaveDefinition
    +Complete(int) bool
}
class IEnemyPool {
    <<interface>>
    +Rent(EnemySnapshot) Enemy
    +Release(Enemy)
}
class ITargetCollider {
    <<interface>>
    +ProjectileHitCue GameCue
    +TakeDamage(DamageInfo) bool
}
class IWeapon {
    <<interface>>
    +Fire(V2, int, ProjectileEmitter)
}
class ISaveStorage {
    <<interface>>
    +Read(int) GameSnapshot
    +Write(int, GameSnapshot)
}
class IGameEventBus {
    <<interface>>
}
class ICombatLoop {
    <<interface>>
    +Spawn(WaveDefinition)
    +Step(float,V2,bool,bool,int)
    +ResetCombo()
}
class CombatLoop
class IWaveGenerator {
    <<interface>>
    +Generate(int,RandomState) WaveDefinition
}
class GameSession {
    +Tick(float)
    +Capture(string) GameSnapshot
}
class Spaceship
class ShipStateMachine
class Health
class CombatResolver
class SpatialHashGrid
class ProjectileEmitter
class ScoreSystem
class LootTable
class GameSnapshot
class Enemy
class Chicken
class ArmoredChicken
class Boss
class BossStateBase
class EnemyCreator
class ChickenCreator
class BossCreator
class EnemyPool
class EndlessMode
class EndlessWaveGenerator
class WeaponDecorator
class PiercingDecorator
class RapidFireDecorator
class WeaponBase {
    <<abstract>>
}
class IonBlaster
class InputHandler
class MoveCommand {
    <<struct>>
}
class FireCommand
class LaunchMissileCommand
class GameConfig
class FileSaveStorage
class GameBootstrap
class BattleView
class ArcadeAudio
class GameEventBus

GameSession ..|> IGameControls
Enemy ..|> ITargetCollider
MoveCommand ..|> ICommand
EnemyPool ..|> IEnemyPool
EndlessMode ..|> IModeRules
WeaponDecorator ..|> IWeapon
WeaponBase ..|> IWeapon
IonBlaster --|> WeaponBase
FileSaveStorage ..|> ISaveStorage
GameEventBus ..|> IGameEventBus
Enemy <|-- Chicken
Enemy <|-- Boss
Chicken <|-- ArmoredChicken
EnemyCreator <|-- ChickenCreator
EnemyCreator <|-- BossCreator
WeaponDecorator <|-- PiercingDecorator
WeaponDecorator <|-- RapidFireDecorator
CombatLoop *-- Spaceship
CombatLoop *-- CombatResolver
CombatLoop *-- ProjectileEmitter
CombatLoop *-- ScoreSystem
CombatLoop *-- LootTable
GameSession o-- IModeRules
GameSession --> ICombatLoop
CombatLoop ..|> ICombatLoop
CombatLoop o-- IEnemyPool
CombatLoop --> GameSnapshot
GameBootstrap ..> CombatLoop : BuildCombat
GameSession --> GameSnapshot
GameSession --> IGameEventBus
Spaceship *-- ShipStateMachine
Spaceship *-- Health
Spaceship --> IWeapon
CombatResolver *-- SpatialHashGrid
CombatResolver ..> ITargetCollider
Boss --> BossStateBase
EnemyPool o-- Enemy
EnemyPool --> EnemyCreator
EndlessMode --> IWaveGenerator
EndlessWaveGenerator ..|> IWaveGenerator
InputHandler --> IInputProvider
GameBootstrap --> InputHandler
InputHandler ..> MoveCommand
InputHandler --> FireCommand
InputHandler --> LaunchMissileCommand
FireCommand ..|> ICommand
LaunchMissileCommand ..|> ICommand
ICommand ..> IGameControls
WeaponDecorator o-- IWeapon
GameBootstrap *-- BattleView
GameBootstrap *-- ArcadeAudio
GameBootstrap --> GameSession
GameBootstrap --> GameConfig
GameBootstrap --> FileSaveStorage
FileSaveStorage ..> GameSnapshot
BattleView ..> GameSession
ArcadeAudio --> IGameEventBus
```

Kế thừa mô tả quái/vũ khí chuyên biệt. Realization gắn implementation vào interface. Composition áp dụng cho đối tượng con được lớp cha tạo và quản lý riêng mỗi trận. Aggregation thể hiện mode hoặc pool truyền từ nơi dựng trận, và đối tượng Enemy có thể được cho mượn qua `Rent/Release`. Association mô tả tham chiếu giữ lại. Dependency mô tả kiểu được gọi hoặc truyền vào khi thao tác.

## TV1 · Trạng thái phi thuyền

```mermaid
stateDiagram-v2
    [*] --> Invulnerable: Bắt đầu
    Invulnerable --> Active: Hết thời gian bảo vệ
    Active --> Exploding: Sát thương khiến HP về 0
    Exploding --> Invulnerable: Hết hiệu ứng và còn mạng
    Exploding --> Destroyed: Hết hiệu ứng và hết mạng
    Destroyed --> [*]
```

`Spaceship.TakeDamage` kiểm bất tử/khiên trước khi gọi `ShipStateMachine.LoseLife`. Điều kiện thua trong Session dựa trên số mạng ngay trong tick. Trạng thái op của tàu và phán quyết của trận là hai phạm vi khác nhau.

Khi hết mạng, GameSession có thể kết thúc trận ngay trong bước mất mạng, trước khi máy trạng thái tàu chuyển sang Destroyed.

## TV2 · Trạng thái boss

```mermaid
stateDiagram-v2
    [*] --> Entering
    Entering --> Phase1: Tới vị trí chiến đấu
    Phase1 --> Phase2: HP còn tối đa 60 phần trăm
    Phase1 --> Enraged: HP còn tối đa 25 phần trăm
    Phase2 --> Enraged: HP còn tối đa 25 phần trăm
    Phase1 --> Staggered: Trúng tên lửa
    Phase2 --> Staggered: Trúng tên lửa
    Enraged --> Staggered: Trúng tên lửa
    Staggered --> Phase1: Hết choáng và HP thuộc pha 1
    Staggered --> Phase2: Hết choáng và HP thuộc pha 2
    Staggered --> Enraged: Hết choáng và HP thuộc pha 3
    Phase1 --> Dying: HP về 0
    Phase2 --> Dying: HP về 0
    Enraged --> Dying: HP về 0
    Staggered --> Dying: HP về 0
    Dying --> [*]: CombatLoop thu hồi
```

Pha sau choáng được suy từ HP. Nếu vẫn ở pha cũ, HUD và âm thanh không nhận thêm cue chuyển pha. Lưu ở giữa choáng chỉ hợp lệ nếu `nextPhase` chứa một pha chiến đấu. Token laser báo chủ phát bằng ID và hết quyền va chạm khi nguồn dừng.

## TV1 · Input → va chạm → kết quả

```mermaid
sequenceDiagram
    participant U as GameBootstrap
    participant I as InputHandler
    participant F as FireCommand
    participant S as GameSession
    participant L as CombatLoop
    participant P as Spaceship
    participant C as CombatResolver
    participant T as ITargetCollider
    participant E as IGameEventBus
    U->>I: Poll(IGameControls)
    I->>F: Execute(controls)
    F->>S: RequestFire() qua IGameControls
    U->>S: Tick(Time.unscaledDeltaTime)
    loop Mỗi bước cố định khi Playing
        S->>L: Step qua ICombatLoop
        L->>P: Tick, Fire hoặc UseMissile
        L->>L: TickEnemies
        L->>C: Tick
        opt Đạn trúng mục tiêu
            C->>T: TakeDamage
            opt Mục tiêu nhận sát thương
                C->>E: Publish hit cue
            end
        end
        L->>L: ResolveDefeatedEnemies, TickItems
        L-->>S: Trạng thái mới
        S->>S: EvaluateOutcome
    end
    Note over U,S: Trong LateUpdate, GameBootstrap gọi BattleView.Show
```

## TV2 · Hoàn thành và sinh đợt

```mermaid
sequenceDiagram
    participant S as GameSession
    participant M as IModeRules
    participant G as EndlessWaveGenerator
    participant L as CombatLoop
    participant P as IEnemyPool
    participant E as IGameEventBus
    S->>S: EvaluateOutcome
    S->>M: Complete(wave)
    opt Còn đợt và hết khoảng nghỉ
        S->>M: Wave(next, random)
        opt Endless
            M->>G: Generate(next, random)
            G-->>M: WaveDefinition
        end
        M-->>S: WaveDefinition
        S->>E: Publish NewWave
        S->>L: Spawn(wave)
        loop Theo từng EnemyGroup
            L->>P: Rent(snapshot)
            P-->>L: Enemy từ creator hoặc pool
        end
    end
```

## TV1 và TV2 · Lưu/Tải

```mermaid
sequenceDiagram
    participant V as GameMenus trong GameBootstrap
    participant S as GameSession
    participant F as FileSaveStorage
    participant C as GameConfig
    V->>S: Capture(timestamp) chỉ khi Pause
    S-->>V: GameSnapshot tách dữ liệu cả hai hệ
    alt Trận đã có ô
        V->>F: Update(slot, snapshot)
    else Ghi vào ô đã chọn
        V->>F: Write(slot, snapshot)
    end
    F->>F: Validate, checksum và thay tệp
    opt Ghi thành công
        V->>S: MarkSaved()
    end
    V->>F: Read(slot) khi tải
    F-->>V: Snapshot hợp lệ hoặc lỗi ô lưu
    V->>C: RulesFor(snapshot, createGenerator)
    C-->>V: Mode phù hợp và kiểm đợt
    V->>S: Tạo phiên với snapshot, mode, events và BuildCombat
```
