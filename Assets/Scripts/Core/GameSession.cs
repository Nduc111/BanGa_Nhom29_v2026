using System;
using System.Collections.Generic;
using CI.Core.Combat;
using CI.Core.Domain;
using CI.Core.Enemies;
using CI.Core.Shared;

namespace CI.Core.Session
{
    public interface IModeRules
    {
        int Difficulty(int wave);
        WaveDefinition Wave(int number, RandomState random);
        bool Complete(int wave);
    }
    public sealed class CampaignMode : IModeRules
    {
        private readonly LevelDefinition _level;
        public CampaignMode(LevelDefinition level) { _level = level; }
        public int Difficulty(int wave) => _level.difficulty;
        public WaveDefinition Wave(int number, RandomState random) => _level.waves[number - 1];
        public bool Complete(int wave) => wave >= _level.waves.Length;
    }
    public sealed class EndlessMode : IModeRules
    {
        private readonly EndlessWaveGenerator _generator;
        public EndlessMode(EndlessWaveGenerator generator) { _generator = generator; }
        public int Difficulty(int wave) => Math.Min(9, 1 + (wave - 1) / 3);
        public WaveDefinition Wave(int number, RandomState random) => _generator.Generate(number, random);
        public bool Complete(int wave) => false;
    }
    public sealed class BossRushMode : IModeRules
    {
        public int Difficulty(int wave) => 9;
        public WaveDefinition Wave(int number, RandomState random) => new WaveDefinition
        {
            name = "Boss " + number + "/2",
            groups = new[] { new EnemyGroup { kind = number == 1 ? EnemyKind.Mother : EnemyKind.Robot, count = 1 } }
        };
        public bool Complete(int wave) => wave >= 2;
    }

    public sealed class GameSession : IGameControls, IDisposable
    {
        public const float FixedStep = 1f / 60;
        private readonly GameSnapshot _state;
        private readonly Balance _balance;
        private readonly IModeRules _mode;
        private readonly IGameEventBus _events;
        private readonly Spaceship _ship;
        private readonly ScoreSystem _score;
        private readonly CombatResolver _combat;
        private readonly LootTable _loot;
        private readonly IEnemyPool _pool;
        private readonly List<Enemy> _enemies = new List<Enemy>(32);
        private readonly ProjectileEmitter _emitter;
        private readonly EmitEnemyShot _enemyShot;
        private readonly IReadOnlyList<EnemySnapshot> _visibleEnemies;
        private readonly IReadOnlyList<ProjectileSnapshot> _visibleProjectiles;
        private readonly IReadOnlyList<LootSnapshot> _visibleItems;
        private V2 _direction;
        private bool _fire, _missile;

        public PlayMode Mode => _state.mode;
        public string MatchId => _state.matchId;
        public int LevelId => _state.levelId;
        public SessionState State { get; private set; }
        public ShipSnapshot Ship => _state.ship;
        public IReadOnlyList<EnemySnapshot> Enemies => _visibleEnemies;
        public IReadOnlyList<ProjectileSnapshot> Projectiles => _visibleProjectiles;
        public IReadOnlyList<LootSnapshot> Items => _visibleItems;
        public float Elapsed => _state.elapsed;
        public int Wave => _state.wave;
        public int WavesCompleted => _state.wavesCompleted;
        public long Score => _state.score;
        public int Combo => _state.combo;
        public bool HasUnsavedProgress { get; private set; }
        public bool HasResult => State == SessionState.Won || State == SessionState.Lost;
        public GameSession(GameSnapshot state, Balance balance, IModeRules mode, IGameEventBus events)
            : this(state, balance, mode, events, EnemyPool.CreateDefault(balance)) { }

        public GameSession(GameSnapshot state, Balance balance, IModeRules mode, IGameEventBus events, IEnemyPool pool)
        {
            foreach (EnemySnapshot enemy in state.enemies)
                if (!BossPhaseRules.IsValid(enemy.phase, enemy.nextPhase))
                    throw new GameException("Trạng thái chuyển pha của kẻ địch không hợp lệ.");

            _state = state; _balance = balance; _mode = mode; _events = events;
            _pool = pool ?? throw new ArgumentNullException(nameof(pool));
            _visibleEnemies = state.enemies.AsReadOnly();
            _visibleProjectiles = state.projectiles.AsReadOnly();
            _visibleItems = state.loot.AsReadOnly();
            _ship = new Spaceship(state.ship, balance, events);
            _score = new ScoreSystem(state, balance);
            _loot = new LootTable(balance);
            _combat = new CombatResolver(events);
            _emitter = new ProjectileEmitter(state.projectiles);
            foreach (ProjectileSnapshot shot in state.projectiles)
            {
                if (shot.kind != ProjectileKind.Unknown) continue;
                if (!shot.hostile) shot.kind = state.ship.weapon == WeaponKind.Ion ? ProjectileKind.Ion : ProjectileKind.Neutron;
                else if (shot.radius >= .18f) shot.kind = ProjectileKind.Laser;
                else shot.kind = shot.radius >= .13f ? ProjectileKind.Egg : ProjectileKind.EnemyBolt;
            }
            _enemyShot = EmitShot;
            foreach (EnemySnapshot enemy in state.enemies) _enemies.Add(_pool.Rent(enemy));
            _events.Published += OnEvent;
            State = SessionState.Playing;
            if (_state.wave == 0) SpawnNextWave();
        }
        public static GameSnapshot NewGame(PlayMode mode, int level, Balance balance, int seed)
        {
            return new GameSnapshot
            {
                matchId = Guid.NewGuid().ToString("N"),
                mode = mode, levelId = level, sinceKill = balance.comboWindow + 1,
                random = new RandomState { value = seed == 0 ? 29 : seed },
                ship = new ShipSnapshot
                {
                    hp = balance.maxHp, lives = mode == PlayMode.BossRush ? 1 : balance.lives,
                    position = new V2(0, -3.35f), state = ShipState.Invulnerable, stateRemaining = balance.invulnerability
                }
            };
        }
        public void SetDirection(V2 direction) => _direction = direction;
        public void RequestFire() { if (State == SessionState.Playing) _fire = true; }
        public void RequestMissile() { if (State == SessionState.Playing) _missile = true; }
        public void TogglePause()
        {
            if (HasResult) return;
            State = State == SessionState.Playing ? SessionState.Paused : SessionState.Playing;
            _direction = default;
            _fire = _missile = false;
        }
        public void Tick(float dt)
        {
            if (State != SessionState.Playing) return;
            _state.accumulator += Math.Min(.10f, Math.Max(0, dt));
            if (_state.accumulator < FixedStep) return;
            while (_state.accumulator >= FixedStep && State == SessionState.Playing)
            {
                _state.accumulator -= FixedStep;
                Step(FixedStep);
            }
            _fire = false;
        }
        public GameSnapshot Capture(string savedAt)
        {
            if (State != SessionState.Paused) throw new GameException("Chỉ có thể lưu khi đang tạm dừng.");
            return _state.CopyForSave(savedAt);
        }

        public void MarkSaved() => HasUnsavedProgress = false;

        private void Step(float dt)
        {
            HasUnsavedProgress = true;
            _state.elapsed += dt;
            _score.Tick(dt);
            V2 previousShip = _ship.Position;
            _ship.Tick(dt, _direction);
            if (_fire) _ship.Fire(_emitter);
            if (_missile && _ship.UseMissile()) LaunchMissile();
            _missile = false;
            TickEnemies(dt);
            _combat.Tick(dt, previousShip, _ship, _enemies, _state.projectiles, _emitter, _balance);
            ResolveDefeatedEnemies();
            TickItems(dt);
            EvaluateOutcome(dt);
        }
        private void EmitShot(V2 origin, V2 velocity, int damage, float radius, ProjectileKind kind, int sourceEnemyId)
        {
            if (_emitter.Spawn(origin, velocity, damage, kind, radius, sourceEnemyId) && kind == ProjectileKind.Egg)
                _events.Publish(GameCue.EggDrop, origin);
        }
        private void TickEnemies(float dt)
        {
            int existing = _enemies.Count;
            for (int i = 0; i < existing; i++)
            {
                Enemy enemy = _enemies[i];
                if (enemy.Health.Current == 0) continue;
                enemy.Tick(dt, _ship, _enemyShot, _state.random, _events);
                EnemySnapshot data = enemy.State;
                if (data.kind == EnemyKind.Mother && !data.summoned &&
                    (data.phase == BossState.Phase2 || data.phase == BossState.Enraged))
                {
                    data.summoned = true;
                    for (int child = 0; child < 3; child++)
                        SpawnEnemy(EnemyKind.Scout, new V2(Math.Max(-6, Math.Min(6, data.position.x + (child - 1) * 1.65f)), 1.5f));
                    _events.Publish(GameEventKind.BossWarning, "Gà Mẹ triệu hồi gà con", data.position, GameCue.MotherCry);
                }
            }
        }
        private void LaunchMissile()
        {
            _events.Publish(GameEventKind.Missile, "Đã phóng tên lửa", _ship.Position, GameCue.MissileLaunch);
            _events.Publish(GameCue.MissileExplosion, _ship.Position + new V2(0, 3.1f));
            foreach (Enemy enemy in _enemies)
            {
                bool boss = EnemyPool.IsBoss(enemy.State.kind);
                int damage = boss ? (int)Math.Round(_balance.missileDamage * _balance.missileBossRatio) : _balance.missileDamage;
                enemy.TakeMissile(damage, _balance.missileStagger);
            }
        }
        private void TickItems(float dt)
        {
            for (int i = _state.loot.Count - 1; i >= 0; i--)
            {
                LootSnapshot item = _state.loot[i];
                item.position += new V2(0, -1.75f) * dt;
                if (_ship.CanFight && (item.position - _ship.Position).LengthSquared <= .32f)
                {
                    _ship.Collect(item.kind, _score);
                    _state.loot.RemoveAt(i);
                }
                else if (item.position.y < -_balance.arenaHeight / 2 - .25f) _state.loot.RemoveAt(i);
            }
        }
        private void ResolveDefeatedEnemies()
        {
            for (int i = 0; i < _enemies.Count;)
            {
                Enemy enemy = _enemies[i];
                if (enemy.Health.Current > 0) { i++; continue; }
                EnemyKind kind = enemy.State.kind;
                long added = _score.EnemyKilled(_balance.Enemy(kind).score, _mode.Difficulty(_state.wave));
                bool boss = EnemyPool.IsBoss(kind);
                _events.Publish(GameEventKind.EnemyKilled, "+" + added + "   ×" + _state.combo, enemy.Position,
                    boss ? GameCue.BossDefeat : GameCue.ChickenDefeat);
                _loot.EnemyKilled(_state, enemy.Position, boss);
                _pool.Release(enemy);
                _enemies.RemoveAt(i);
                _state.enemies.RemoveAt(i);
            }
        }
        private void EvaluateOutcome(float dt)
        {
            if (_state.ship.lives == 0)
            {
                State = SessionState.Lost;
                _events.Publish(GameEventKind.Outcome, "Hết mạng");
                return;
            }
            if (_enemies.Count != 0) return;
            _state.wavesCompleted = _state.wave;
            if (_mode.Complete(_state.wave))
            {
                State = SessionState.Won;
                _events.Publish(GameEventKind.Outcome, "Đã hạ hết các đợt quái");
                return;
            }
            _state.waveDelay -= dt;
            if (_state.waveDelay <= 0) SpawnNextWave();
        }
        private void SpawnNextWave()
        {
            _state.wave++;
            _state.waveDelay = 1.25f;
            WaveDefinition wave = _mode.Wave(_state.wave, _state.random);
            _events.Publish(GameEventKind.NewWave, "Đợt " + _state.wave + " · " + wave.name, cue: GameCue.WaveStart);
            int index = 0;
            foreach (EnemyGroup group in wave.groups)
            {
                for (int i = 0; i < group.count; i++)
                {
                    bool boss = EnemyPool.IsBoss(group.kind);
                    V2 position = boss ? new V2(0, 2.8f) : new V2((index % 8 - 3.5f) * 1.66f, 3.4f - index / 8 * 1.04f);
                    SpawnEnemy(group.kind, position);
                    if (boss)
                        _events.Publish(GameEventKind.BossWarning, "Cảnh báo · " + _balance.Enemy(group.kind).name,
                            position, group.kind == EnemyKind.Mother ? GameCue.MotherCry : GameCue.None);
                    else index++;
                }
            }
        }
        private void SpawnEnemy(EnemyKind kind, V2 origin)
        {
            EnemyDefinition definition = _balance.Enemy(kind);
            bool boss = EnemyPool.IsBoss(kind);
            V2 position = boss ? origin + new V2(0, 2.6f) : origin;
            var snapshot = new EnemySnapshot
            {
                id = ++_state.nextEnemyId, kind = kind, hp = definition.hp, origin = origin,
                position = position, previous = position,
                phase = boss ? BossState.Entering : BossState.Phase1,
                fireTimer = definition.fireInterval * (.4f + .6f * _state.random.Next())
            };
            _state.enemies.Add(snapshot);
            _enemies.Add(_pool.Rent(snapshot));
        }
        private void OnEvent(GameEvent gameEvent)
        {
            if (gameEvent.Kind == GameEventKind.Damage) _score.ResetCombo();
        }
        public void Dispose() => _events.Published -= OnEvent;
    }
}
