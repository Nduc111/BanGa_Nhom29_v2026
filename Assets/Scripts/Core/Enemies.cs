using System;
using System.Collections.Generic;
using CI.Core.Domain;
using CI.Core.Shared;

namespace CI.Core.Enemies
{
    public delegate void EmitEnemyShot(V2 origin, V2 velocity, int damage, float radius, ProjectileKind kind, int sourceEnemyId = 0);
    public interface IMovementStrategy { void Move(EnemySnapshot state, EnemyDefinition data, IPlayerTarget player, float dt); }
    public interface IAttackStrategy { void Attack(EnemySnapshot state, EnemyDefinition data, IPlayerTarget player, EmitEnemyShot emit); }

    public sealed class FormationMovement : IMovementStrategy
    {
        public void Move(EnemySnapshot s, EnemyDefinition d, IPlayerTarget target, float dt)
        {
            float y = Math.Max(-2.9f, s.origin.y - s.age * d.speed);
            s.position = new V2(s.origin.x + .52f * (float)Math.Sin(s.age * 1.8f), y);
        }
    }
    public sealed class SineMovement : IMovementStrategy
    {
        public void Move(EnemySnapshot s, EnemyDefinition d, IPlayerTarget target, float dt)
        {
            float y = Math.Max(-2.8f, s.origin.y - s.age * d.speed);
            s.position = new V2(s.origin.x + 1.35f * (float)Math.Sin(s.age * 2.3f), y);
        }
    }
    public sealed class OrbitMovement : IMovementStrategy
    {
        public void Move(EnemySnapshot s, EnemyDefinition d, IPlayerTarget target, float dt)
        {
            s.position = s.origin + new V2((float)Math.Sin(s.age * 1.8f), .62f * (float)Math.Cos(s.age * 1.8f));
        }
    }
    public sealed class BossGlide : IMovementStrategy
    {
        public void Move(EnemySnapshot s, EnemyDefinition d, IPlayerTarget target, float dt)
        {
            s.position = new V2((float)Math.Sin(s.age * d.speed) * 4.4f, s.origin.y);
        }
    }
    public sealed class BezierPath
    {
        private readonly V2[] _points = new V2[33];
        private readonly float[] _distance = new float[33];
        public float Length => _distance[_distance.Length - 1];
        public void Set(V2 a, V2 b, V2 c, V2 d)
        {
            _points[0] = a;
            _distance[0] = 0;
            for (int i = 1; i < _points.Length; i++)
            {
                float t = i / (float)(_points.Length - 1);
                float u = 1 - t;
                _points[i] = a * (u*u*u) + b * (3*u*u*t) + c * (3*u*t*t) + d * (t*t*t);
                _distance[i] = _distance[i - 1] + (float)Math.Sqrt((_points[i] - _points[i - 1]).LengthSquared);
            }
        }
        public V2 Sample(float distance)
        {
            if (distance <= 0) return _points[0];
            if (distance >= Length) return _points[_points.Length - 1];
            int index = Array.BinarySearch(_distance, distance);
            if (index >= 0) return _points[index];
            index = ~index;
            float width = _distance[index] - _distance[index - 1];
            if (width < .00001f) return _points[index];
            return _points[index - 1] + (_points[index] - _points[index - 1]) * ((distance - _distance[index - 1]) / width);
        }
    }
    public sealed class BezierDiveMovement : IMovementStrategy
    {
        private readonly BezierPath _path = new BezierPath();
        private float _originX = float.NaN, _originY;
        public void Move(EnemySnapshot s, EnemyDefinition d, IPlayerTarget target, float dt)
        {
            if (_originX != s.origin.x || _originY != s.origin.y)
            {
                _originX = s.origin.x; _originY = s.origin.y;
                _path.Set(s.origin, s.origin + new V2(2.5f, -.3f),
                    s.origin + new V2(-2.3f, -2.1f), s.origin + new V2(0, -2.5f));
            }
            if (s.pathDistance < _path.Length)
            {
                s.pathDistance += d.speed * dt;
                s.position = _path.Sample(s.pathDistance);
                return;
            }
            if (s.position.y < -4.9f)
            {
                s.position = s.previous = s.origin;
                s.pathDistance = 0;
                return;
            }
            s.position += new V2(Math.Max(-1, Math.Min(1, target.Position.x - s.position.x)), -3.2f) * dt;
        }
    }
    public static class InterceptSolver
    {
        public static V2 Aim(V2 origin, V2 position, V2 velocity, float speed)
        {
            V2 offset = position - origin;
            float a = velocity.LengthSquared - speed * speed;
            float b = 2 * V2.Dot(offset, velocity);
            float c = offset.LengthSquared;
            float time = -1;
            if (Math.Abs(a) < .0001f)
            {
                if (Math.Abs(b) > .0001f) time = -c / b;
            }
            else
            {
                float delta = b * b - 4 * a * c;
                if (delta >= 0)
                {
                    float root = (float)Math.Sqrt(delta);
                    float first = (-b - root) / (2 * a), second = (-b + root) / (2 * a);
                    time = first > 0 && second > 0 ? Math.Min(first, second) : Math.Max(first, second);
                }
            }
            return (offset + velocity * Math.Max(0, time)).Unit * speed;
        }
    }
    public sealed class EggAttack : IAttackStrategy
    {
        public void Attack(EnemySnapshot s, EnemyDefinition d, IPlayerTarget target, EmitEnemyShot emit)
            => emit(s.position + new V2(0, -.35f), new V2(0, -4.5f), d.damage, .13f, ProjectileKind.Egg);
    }
    public sealed class AimedAttack : IAttackStrategy
    {
        public void Attack(EnemySnapshot s, EnemyDefinition d, IPlayerTarget target, EmitEnemyShot emit)
            => emit(s.position + new V2(0, -.25f), InterceptSolver.Aim(s.position, target.Position, target.Velocity, 6f),
                d.damage, .10f, ProjectileKind.EnemyBolt);
    }
    public sealed class MotherAttack : IAttackStrategy
    {
        public void Attack(EnemySnapshot s, EnemyDefinition d, IPlayerTarget target, EmitEnemyShot emit)
        {
            int count = s.phase == BossState.Phase1 ? 3 : s.phase == BossState.Phase2 ? 5 : 7;
            for (int i = 0; i < count; i++)
            {
                float angle = (i - (count - 1) * .5f) * .24f;
                emit(s.position + new V2(0, -.72f), new V2((float)Math.Sin(angle), -(float)Math.Cos(angle)) * 5,
                    d.damage, .13f, ProjectileKind.Egg);
            }
        }
    }
    public sealed class RobotAttack : IAttackStrategy
    {
        public void Attack(EnemySnapshot s, EnemyDefinition d, IPlayerTarget target, EmitEnemyShot emit)
        {
            int count = s.phase == BossState.Enraged ? 11 : 7;
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2 * (float)Math.PI / count + s.patternStep * .29f;
                emit(s.position, new V2((float)Math.Sin(angle), (float)Math.Cos(angle)) * 5, d.damage, .10f, ProjectileKind.RobotBolt);
            }
        }
    }

    public abstract class Enemy : ITargetCollider
    {
        protected readonly EnemyDefinition Data;
        protected readonly IMovementStrategy Movement;
        protected readonly IAttackStrategy Attack;
        protected Enemy(EnemyDefinition data, IMovementStrategy movement, IAttackStrategy attack)
        { Data = data; Movement = movement; Attack = attack; }
        public EnemySnapshot State { get; private set; }
        public Health Health { get; private set; }
        public int Id => State.id;
        public V2 Position => State.position;
        public V2 Previous => State.previous;
        public float Radius => Data.radius;
        public int ContactDamage => Data.damage;
        public bool IsDiver => State.kind == EnemyKind.Diver;
        public bool HasActiveLaser => State.HasActiveLaser;
        public virtual GameCue ProjectileHitCue => GameCue.PlasmaHit;
        public virtual bool CanCollide => Health.Current > 0;
        public void Reset(EnemySnapshot state)
        {
            State = state;
            Health = new Health(Data.hp, state.hp);
        }
        public virtual void Tick(float dt, IPlayerTarget target, EmitEnemyShot emit, RandomState random, IGameEventBus events)
        {
            State.previous = State.position;
            State.age += dt;
            Movement.Move(State, Data, target, dt);
            if (Attack == null) return;
            State.fireTimer -= dt;
            if (State.fireTimer > 0) return;
            State.fireTimer += Data.fireInterval * (.72f + random.Next() * .56f);
            Attack.Attack(State, Data, target, emit);
        }
        public virtual bool TakeDamage(DamageInfo damage)
        {
            if (!CanCollide || damage.Amount <= 0) return false;
            Health.TakeDamage(damage.Amount);
            State.hp = Health.Current;
            return true;
        }
        public virtual void TakeMissile(int damage, float stagger) =>
            TakeDamage(new DamageInfo(damage, default, true));
    }
    public class Chicken : Enemy
    {
        public Chicken(EnemyDefinition data, IMovementStrategy movement, IAttackStrategy attack) : base(data, movement, attack) { }
    }
    public sealed class ArmoredChicken : Chicken
    {
        public ArmoredChicken(EnemyDefinition data, IMovementStrategy movement, IAttackStrategy attack) : base(data, movement, attack) { }
        public override GameCue ProjectileHitCue => GameCue.MetalHit;
        public override bool TakeDamage(DamageInfo hit)
        {
            int damage = !hit.Piercing && hit.Direction.y > 0
                ? Math.Max(1, (int)Math.Round(hit.Amount * .30f)) : hit.Amount;
            return hit.Amount > 0 && base.TakeDamage(new DamageInfo(damage, hit.Direction, hit.Piercing));
        }
    }
    public sealed class Boss : Enemy, IStaggerable
    {
        private static readonly BossStateBase[] States =
        {
            new EnteringState(), new PhaseOneState(), new PhaseTwoState(),
            new EnragedState(), new StaggeredState(), new DyingState()
        };
        public Boss(EnemyDefinition data, IMovementStrategy movement, IAttackStrategy attack) : base(data, movement, attack) { }
        public override bool CanCollide => base.CanCollide && State.phase != BossState.Entering;
        public override GameCue ProjectileHitCue => State.kind == EnemyKind.Robot ? GameCue.MetalHit : base.ProjectileHitCue;
        public void Stagger(float seconds)
        {
            if (!CanCollide) return;
            if (State.phase != BossState.Staggered) State.nextPhase = State.phase;
            State.phase = BossState.Staggered;
            State.stagger = Math.Max(seconds, State.stagger);
            State.warning = 0;
            State.laserRemaining = 0;
            State.fireTimer = Data.fireInterval;
        }
        public override void Tick(float dt, IPlayerTarget target, EmitEnemyShot emit, RandomState random, IGameEventBus events)
        {
            State.previous = Position;
            States[(int)State.phase].Tick(this, dt, target, emit, events);
        }
        private void Fight(float dt, IPlayerTarget target, EmitEnemyShot emit, IGameEventBus events, float fireCadence)
        {
            State.age += dt;
            Movement.Move(State, Data, target, dt);
            if (State.laserRemaining > 0)
            {
                SweepLaser(dt, emit);
                return;
            }
            State.fireTimer -= dt;
            if (State.warning > 0)
            {
                State.warning -= dt;
                if (State.warning > 0) return;
                State.laserRemaining = .8f;
                State.laserAngle = -.64f;
                State.fireTimer = 0;
                events.Publish(GameCue.LaserSweep, Position);
                return;
            }
            if (State.fireTimer > 0) return;
            State.patternStep++;
            if (State.kind == EnemyKind.Robot && State.patternStep % 3 == 0)
            {
                State.warning = .8f;
                events.Publish(GameEventKind.BossWarning, "Cảnh báo · Laser quét", Position, GameCue.LaserWarning);
                return;
            }
            State.fireTimer = Data.fireInterval * fireCadence;
            Attack.Attack(State, Data, target, emit);
        }
        public override bool TakeDamage(DamageInfo hit)
        {
            if (!base.TakeDamage(hit)) return false;
            if (Health.Current == 0) State.phase = BossState.Dying;
            return true;
        }
        public override void TakeMissile(int damage, float stagger)
        {
            base.TakeMissile(damage, stagger);
            Stagger(stagger);
        }
        private void SweepLaser(float dt, EmitEnemyShot emit)
        {
            State.laserRemaining = Math.Max(0, State.laserRemaining - dt);
            if (State.laserRemaining == 0)
            {
                State.fireTimer = Data.fireInterval;
                return;
            }

            State.laserAngle = .64f - State.laserRemaining * 1.6f;
            State.fireTimer -= dt;
            if (State.fireTimer <= 0)
            {
                State.fireTimer += .071f;
                V2 direction = new V2((float)Math.Sin(State.laserAngle), -(float)Math.Cos(State.laserAngle));
                emit(Position + direction * .66f, direction * 21f, Data.damage, .18f, ProjectileKind.Laser, Id);
            }
        }
        private BossState PhaseFromHealth() => (long)Health.Current * 4 <= Health.Max ? BossState.Enraged :
            (long)Health.Current * 5 <= (long)Health.Max * 3 ? BossState.Phase2 : BossState.Phase1;

        private void Transition(BossState next, IGameEventBus events)
        {
            State.phase = next;
            GameCue cue = State.kind == EnemyKind.Mother ? GameCue.MotherPhase : GameCue.None;
            if (next == BossState.Enraged) events.Publish(GameEventKind.Phase, "Boss nổi điên", Position, cue);
            if (next == BossState.Phase2) events.Publish(GameEventKind.Phase, "Boss chuyển sang pha 2", Position, cue);
        }
        private abstract class BossStateBase
        {
            public abstract void Tick(Boss boss, float dt, IPlayerTarget target, EmitEnemyShot emit, IGameEventBus events);
        }
        private sealed class EnteringState : BossStateBase
        {
            public override void Tick(Boss boss, float dt, IPlayerTarget target, EmitEnemyShot emit, IGameEventBus events)
            {
                float y = Math.Max(boss.State.origin.y, boss.Position.y - 2.5f * dt);
                boss.State.position = new V2(boss.Position.x, y);
                if (y <= boss.State.origin.y) boss.Transition(BossState.Phase1, events);
            }
        }
        private abstract class FightingState : BossStateBase
        {
            protected abstract float Cadence { get; }
            public override void Tick(Boss boss, float dt, IPlayerTarget target, EmitEnemyShot emit, IGameEventBus events)
            {
                BossState next = boss.PhaseFromHealth();
                if (next != boss.State.phase)
                {
                    boss.Transition(next, events);
                    return;
                }
                boss.Fight(dt, target, emit, events, Cadence);
            }
        }
        private sealed class PhaseOneState : FightingState { protected override float Cadence => 1; }
        private sealed class PhaseTwoState : FightingState { protected override float Cadence => .86f; }
        private sealed class EnragedState : FightingState { protected override float Cadence => .62f; }
        private sealed class StaggeredState : BossStateBase
        {
            public override void Tick(Boss boss, float dt, IPlayerTarget target, EmitEnemyShot emit, IGameEventBus events)
            {
                boss.State.stagger = Math.Max(0, boss.State.stagger - dt);
                if (boss.State.stagger > 0) return;
                BossState next = boss.PhaseFromHealth();
                if (next == boss.State.nextPhase) boss.State.phase = next;
                else boss.Transition(next, events);
            }
        }
        private sealed class DyingState : BossStateBase
        {
            public override void Tick(Boss boss, float dt, IPlayerTarget target, EmitEnemyShot emit, IGameEventBus events) =>
                boss.State.position = boss.State.previous;
        }
    }

    public abstract class EnemyCreator
    {
        public abstract Enemy CreateEnemy(EnemyKind kind, EnemyDefinition definition);
    }
    public sealed class ChickenCreator : EnemyCreator
    {
        private readonly FormationMovement _formation = new FormationMovement();
        private readonly EggAttack _egg = new EggAttack();
        public override Enemy CreateEnemy(EnemyKind kind, EnemyDefinition data)
        {
            switch (kind)
            {
                case EnemyKind.Sine: return new Chicken(data, new SineMovement(), _egg);
                case EnemyKind.Diver: return new Chicken(data, new BezierDiveMovement(), null);
                case EnemyKind.Gunner: return new Chicken(data, new OrbitMovement(), new AimedAttack());
                case EnemyKind.Armored: return new ArmoredChicken(data, _formation, _egg);
                default: return new Chicken(data, _formation, _egg);
            }
        }
    }
    public sealed class BossCreator : EnemyCreator
    {
        public override Enemy CreateEnemy(EnemyKind kind, EnemyDefinition data)
        {
            IAttackStrategy attack = kind == EnemyKind.Mother ? (IAttackStrategy)new MotherAttack() : new RobotAttack();
            return new Boss(data, new BossGlide(), attack);
        }
    }
    public interface IEnemyPool
    {
        Enemy Rent(EnemySnapshot state);
        void Release(Enemy enemy);
    }

    public sealed class EnemyPool : IEnemyPool
    {
        private readonly Stack<Enemy>[] _available = new Stack<Enemy>[7];
        private readonly EnemyCreator _chicken, _boss;
        private readonly Balance _balance;
        public EnemyPool(Balance balance, EnemyCreator chicken, EnemyCreator boss)
        {
            _balance = balance; _chicken = chicken; _boss = boss;
            for (int i = 0; i < _available.Length; i++)
            {
                EnemyKind kind = (EnemyKind)i;
                var pool = _available[i] = new Stack<Enemy>();
                for (int j = 0; j < (IsBoss(kind) ? 1 : 8); j++) pool.Push(Create(kind));
            }
        }
        public static EnemyPool CreateDefault(Balance balance) => new EnemyPool(balance, new ChickenCreator(), new BossCreator());
        public static bool IsBoss(EnemyKind kind) => kind == EnemyKind.Mother || kind == EnemyKind.Robot;
        private Enemy Create(EnemyKind kind) => (IsBoss(kind) ? _boss : _chicken).CreateEnemy(kind, _balance.Enemy(kind));
        public Enemy Rent(EnemySnapshot state)
        {
            Stack<Enemy> pool = _available[(int)state.kind];
            Enemy enemy = pool.Count == 0 ? Create(state.kind) : pool.Pop();
            enemy.Reset(state);
            return enemy;
        }
        public void Release(Enemy enemy) => _available[(int)enemy.State.kind].Push(enemy);
    }
    public sealed class EndlessWaveGenerator : IWaveGenerator
    {
        private readonly Balance _balance;
        private readonly EndlessDefinition _rules;
        public EndlessWaveGenerator(Balance balance, EndlessDefinition rules) { _balance = balance; _rules = rules; }
        public WaveDefinition Generate(int wave, RandomState random)
        {
            if (wave % _rules.bossEvery == 0)
                return new WaveDefinition
                {
                    name = "Boss xuất hiện",
                    groups = new[] { new EnemyGroup { kind = wave / _rules.bossEvery % 2 == 1 ? EnemyKind.Mother : EnemyKind.Robot, count = 1 } }
                };
            long remaining = _rules.initialBudget + ((long)wave - 1) * _rules.increasePerWave;
            int[] counts = new int[5];
            for (int i = 0; remaining > 0 && i < _rules.maxEnemies; i++)
            {
                int affordable = 0;
                for (int kind = 0; kind < counts.Length; kind++)
                    if (_balance.enemies[kind].cost <= remaining) affordable++;
                if (affordable == 0) break;
                int choice = (int)(random.Next() * affordable);
                int selected = 0;
                while (_balance.enemies[selected].cost > remaining || choice-- > 0) selected++;
                counts[selected]++;
                remaining -= _balance.enemies[selected].cost;
            }
            var groups = new List<EnemyGroup>();
            for (int i = 0; i < counts.Length; i++)
                if (counts[i] > 0) groups.Add(new EnemyGroup { kind = (EnemyKind)i, count = counts[i] });
            return new WaveDefinition { name = "Độ khó tăng dần", groups = groups.ToArray() };
        }
    }
}
