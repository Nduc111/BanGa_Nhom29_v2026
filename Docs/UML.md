# Sơ đồ triển khai Unity

Ba assembly thực thi gồm `CI.Core`, `CI.Infrastructure` và `CI.Presentation`. `Core` tắt tham chiếu engine. Các namespace Core đi theo chiều `Session → Combat/Enemies → Domain/Shared` và `Domain → Shared`. Combat và Enemies chỉ trao đổi tại các hợp đồng do Shared cung cấp.

## Sơ đồ lớp tổng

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
class IonBlaster
class InputHandler
class MoveCommand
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
IonBlaster ..|> IWeapon
FileSaveStorage ..|> ISaveStorage
GameEventBus ..|> IGameEventBus
Enemy <|-- Chicken
Enemy <|-- Boss
Chicken <|-- ArmoredChicken
EnemyCreator <|-- ChickenCreator
EnemyCreator <|-- BossCreator
WeaponDecorator <|-- PiercingDecorator
WeaponDecorator <|-- RapidFireDecorator
GameSession *-- Spaceship
GameSession *-- CombatResolver
GameSession *-- ProjectileEmitter
GameSession *-- ScoreSystem
GameSession *-- LootTable
GameSession o-- IModeRules
GameSession o-- IEnemyPool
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
EndlessMode --> EndlessWaveGenerator
InputHandler --> IInputProvider
InputHandler ..> ICommand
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
    Dying --> [*]: Session thu hồi
```

Pha sau choáng được suy từ HP. Nếu vẫn ở pha cũ, HUD và âm thanh không nhận thêm cue chuyển pha. Lưu ở giữa choáng chỉ hợp lệ nếu `nextPhase` chứa một pha chiến đấu. Token laser báo chủ phát bằng ID và hết quyền va chạm khi nguồn dừng.

## TV1 · Input → va chạm → kết quả

```mermaid
sequenceDiagram
    participant U as GameBootstrap
    participant I as InputHandler
    participant S as GameSession
    participant P as Spaceship
    participant C as CombatResolver
    participant T as ITargetCollider
    participant E as IGameEventBus
    U->>I: Poll(IGameControls)
    I->>S: Execute commands
    U->>S: Tick(deltaTime)
    loop Mỗi bước cố định khi Playing
        S->>P: Tick, Fire hoặc UseMissile
        S->>S: TickEnemies
        S->>C: Tick
        C->>T: TakeDamage
        C->>E: Publish hit cue
        S->>S: ResolveDefeatedEnemies, TickItems, EvaluateOutcome
    end
    U->>U: LateUpdate dựng HUD, sprite và hiệu ứng
```

## TV2 · Hoàn thành và sinh đợt

```mermaid
sequenceDiagram
    participant S as GameSession
    participant M as IModeRules
    participant G as EndlessWaveGenerator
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
        loop Theo từng EnemyGroup
            S->>P: Rent(snapshot)
            P-->>S: Enemy từ creator hoặc pool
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
    V->>F: Write(slot, snapshot)
    F->>F: Validate, checksum và thay tệp
    V->>F: Read(slot) khi tải
    F-->>V: Snapshot hợp lệ hoặc lỗi ô lưu
    V->>C: RulesFor(snapshot)
    C-->>V: Mode phù hợp và kiểm đợt
    V->>S: Tạo trận mới từ snapshot
```
