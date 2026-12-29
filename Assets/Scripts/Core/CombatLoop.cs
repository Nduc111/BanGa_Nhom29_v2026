using System;
using System.Collections.Generic;
using CI.Core.Domain;
using CI.Core.Enemies;
using CI.Core.Shared;

namespace CI.Core.Combat
{
    // One instance owns the live combat objects for a single match.
    public sealed class CombatLoop : ICombatLoop
    {
        private readonly GameSnapshot _state;
        private readonly Balance _balance;
        private readonly IGameEventBus _events;
        private readonly Spaceship _ship;
        private readonly ScoreSystem _score;
        private readonly CombatResolver _combat;
        private readonly LootTable _loot;
        private readonly IEnemyPool _pool;
        private readonly List<Enemy> _enemies = new List<Enemy>(32);
        private readonly ProjectileEmitter _emitter;
        private readonly EmitEnemyShot _enemyShot;

        public CombatLoop(GameSnapshot state, Balance balance, IGameEventBus events, IEnemyPool pool)
        {
            _state = state;
            _balance = balance;
            _events = events;
            _pool = pool ?? throw new ArgumentNullException(nameof(pool));
            _ship = new Spaceship(state.ship, balance, events);
            _score = new ScoreSystem(state, balance);
            _loot = new LootTable(balance);
            _combat = new CombatResolver(events);
            _emitter = new ProjectileEmitter(state.projectiles);
            _enemyShot = EmitShot;
            foreach (EnemySnapshot enemy in state.enemies) _enemies.Add(_pool.Rent(enemy));
        }

        public void ResetCombo() => _score.ResetCombo();

        public void Step(float dt, V2 direction, bool fire, bool missile, int difficulty)
        {
            _score.Tick(dt);
            V2 previousShip = _ship.Position;
            _ship.Tick(dt, direction);
            if (fire) _ship.Fire(_emitter);
            if (missile && _ship.UseMissile()) LaunchMissile();
            TickEnemies(dt);
            _combat.Tick(dt, previousShip, _ship, _enemies, _state.projectiles, _emitter, _balance);
            ResolveDefeatedEnemies(difficulty);
            TickItems(dt);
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
        private void ResolveDefeatedEnemies(int difficulty)
        {
            for (int i = 0; i < _enemies.Count;)
            {
                Enemy enemy = _enemies[i];
                if (enemy.Health.Current > 0) { i++; continue; }
                EnemyKind kind = enemy.State.kind;
                long added = _score.EnemyKilled(_balance.Enemy(kind).score, difficulty);
                bool boss = EnemyPool.IsBoss(kind);
                _events.Publish(GameEventKind.EnemyKilled, "+" + added + "   ×" + _state.combo, enemy.Position,
                    boss ? GameCue.BossDefeat : GameCue.ChickenDefeat);
                _loot.EnemyKilled(_state, enemy.Position, boss);
                _pool.Release(enemy);
                _enemies.RemoveAt(i);
                _state.enemies.RemoveAt(i);
            }
        }
        public void Spawn(WaveDefinition wave)
        {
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
    }
}
