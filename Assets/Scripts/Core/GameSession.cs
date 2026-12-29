using System;
using System.Collections.Generic;
using CI.Core.Domain;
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
        private readonly IWaveGenerator _generator;
        public EndlessMode(IWaveGenerator generator) { _generator = generator; }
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
        private readonly IModeRules _mode;
        private readonly IGameEventBus _events;
        private readonly ICombatLoop _combat;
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
        public GameSession(GameSnapshot state, Balance balance, IModeRules mode, IGameEventBus events, CreateCombat createCombat)
        {
            if (createCombat == null) throw new ArgumentNullException(nameof(createCombat));
            foreach (EnemySnapshot enemy in state.enemies)
                if (!BossPhaseRules.IsValid(enemy.phase, enemy.nextPhase))
                    throw new GameException("Trạng thái chuyển pha của kẻ địch không hợp lệ.");

            _state = state;
            _mode = mode ?? throw new ArgumentNullException(nameof(mode));
            _events = events ?? throw new ArgumentNullException(nameof(events));
            _visibleEnemies = state.enemies.AsReadOnly();
            _visibleProjectiles = state.projectiles.AsReadOnly();
            _visibleItems = state.loot.AsReadOnly();
            foreach (ProjectileSnapshot shot in state.projectiles)
            {
                if (shot.kind != ProjectileKind.Unknown) continue;
                if (!shot.hostile) shot.kind = state.ship.weapon == WeaponKind.Ion ? ProjectileKind.Ion : ProjectileKind.Neutron;
                else if (shot.radius >= .18f) shot.kind = ProjectileKind.Laser;
                else shot.kind = shot.radius >= .13f ? ProjectileKind.Egg : ProjectileKind.EnemyBolt;
            }
            _combat = createCombat(state, balance, events)
                ?? throw new InvalidOperationException("Missing combat implementation.");
            State = SessionState.Playing;
            if (_state.wave == 0) SpawnNextWave();
            _events.Published += OnEvent;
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
            _combat.Step(dt, _direction, _fire, _missile, _mode.Difficulty(_state.wave));
            _missile = false;
            EvaluateOutcome(dt);
        }
        private void EvaluateOutcome(float dt)
        {
            if (_state.ship.lives == 0)
            {
                State = SessionState.Lost;
                _events.Publish(GameEventKind.Outcome, "Hết mạng");
                return;
            }
            if (_state.enemies.Count != 0) return;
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
            _combat.Spawn(wave);
        }
        private void OnEvent(GameEvent gameEvent)
        {
            if (gameEvent.Kind == GameEventKind.Damage) _combat.ResetCombo();
        }
        public void Dispose() => _events.Published -= OnEvent;
    }
}
