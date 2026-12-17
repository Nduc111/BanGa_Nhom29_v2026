using System;
using System.Collections.Generic;
using CI.Core.Domain;
using CI.Core.Shared;

namespace CI.Core.Combat
{
    public readonly struct InputFrame
    {
        public readonly V2 Move;
        public readonly bool Fire, Missile;
        public InputFrame(V2 move, bool fire, bool missile) { Move = move; Fire = fire; Missile = missile; }
    }

    public interface IInputProvider { InputFrame Poll(); }
    public interface ICommand { void Execute(IGameControls controls); }
    public readonly struct MoveCommand : ICommand
    {
        private readonly V2 _direction;
        public MoveCommand(V2 direction) { _direction = direction; }
        public void Execute(IGameControls controls) => controls.SetDirection(_direction);
    }
    public sealed class FireCommand : ICommand { public void Execute(IGameControls controls) => controls.RequestFire(); }
    public sealed class LaunchMissileCommand : ICommand { public void Execute(IGameControls controls) => controls.RequestMissile(); }
    public sealed class TogglePauseCommand : ICommand { public void Execute(IGameControls controls) => controls.TogglePause(); }
    public sealed class InputHandler
    {
        private readonly IInputProvider _provider;
        private readonly FireCommand _fire = new FireCommand();
        private readonly LaunchMissileCommand _missile = new LaunchMissileCommand();
        public InputHandler(IInputProvider provider) { _provider = provider; }
        public void Poll(IGameControls controls)
        {
            InputFrame input = _provider.Poll();
            new MoveCommand(input.Move).Execute(controls);
            if (input.Fire) _fire.Execute(controls);
            if (input.Missile) _missile.Execute(controls);
        }
    }

    public interface IWeapon { float Cooldown { get; } void Fire(V2 origin, int level, ProjectileEmitter emitter); }
    public abstract class WeaponBase : IWeapon
    {
        protected readonly WeaponDefinition Data;
        protected WeaponBase(WeaponDefinition data) { Data = data; }
        public float Cooldown => Data.cooldown;
        public abstract void Fire(V2 origin, int level, ProjectileEmitter emitter);
    }
    public sealed class IonBlaster : WeaponBase
    {
        public IonBlaster(WeaponDefinition data) : base(data) { }
        public override void Fire(V2 origin, int level, ProjectileEmitter emitter)
        {
            int count = 1 + (level - 1) / 2;
            for (int i = 0; i < count; i++)
                emitter.Spawn(origin + new V2((i - (count - 1) * .5f) * .22f, .26f),
                    new V2(0, Data.speed), Data.damage + (level - 1) / 2, ProjectileKind.Ion);
        }
    }
    public sealed class NeutronGun : WeaponBase
    {
        public NeutronGun(WeaponDefinition data) : base(data) { }
        public override void Fire(V2 origin, int level, ProjectileEmitter emitter)
        {
            for (int i = 0; i < level; i++)
            {
                float angle = (i - (level - 1) * .5f) * Data.spread;
                emitter.Spawn(origin + new V2(0, .27f),
                    new V2((float)Math.Sin(angle), (float)Math.Cos(angle)) * Data.speed, Data.damage, ProjectileKind.Neutron);
            }
        }
    }
    public abstract class WeaponDecorator : IWeapon
    {
        protected IWeapon Inner;
        public virtual float Cooldown => Inner.Cooldown;
        public virtual void Fire(V2 origin, int level, ProjectileEmitter emitter) => Inner.Fire(origin, level, emitter);
        public void Wrap(IWeapon inner) => Inner = inner;
    }
    public sealed class RapidFireDecorator : WeaponDecorator
    {
        private readonly float _multiplier;
        public RapidFireDecorator(float multiplier) { _multiplier = multiplier; }
        public override float Cooldown => Inner.Cooldown / _multiplier;
    }
    public sealed class PiercingDecorator : WeaponDecorator
    {
        public override void Fire(V2 origin, int level, ProjectileEmitter emitter)
        {
            emitter.Piercing = true;
            try { Inner.Fire(origin, level, emitter); }
            finally { emitter.Piercing = false; }
        }
    }

    public sealed class ProjectileEmitter
    {
        private readonly ObjectPool<ProjectileSnapshot> _pool = new ObjectPool<ProjectileSnapshot>(384);
        private readonly List<ProjectileSnapshot> _active;
        public bool Piercing { get; set; }
        public ProjectileEmitter(List<ProjectileSnapshot> active) { _active = active; }
        public bool Spawn(V2 start, V2 velocity, int damage, ProjectileKind kind, float radius = .09f, int sourceEnemyId = 0)
        {
            if (_active.Count >= 720) return false;
            ProjectileSnapshot shot = _pool.Rent();
            shot.position = shot.previous = start;
            shot.velocity = velocity;
            shot.radius = radius;
            shot.damage = damage;
            shot.kind = kind;
            shot.sourceEnemyId = sourceEnemyId;
            shot.hostile = kind != ProjectileKind.Ion && kind != ProjectileKind.Neutron;
            shot.piercing = Piercing && !shot.hostile;
            shot.hitsRemaining = shot.piercing ? 3 : 1;
            shot.lifetime = 7;
            shot.hitEnemies.Clear();
            _active.Add(shot);
            return true;
        }
        public void ReleaseAt(int index)
        {
            _pool.Return(_active[index]);
            _active.RemoveAt(index);
        }
    }

    public sealed class ShipStateMachine
    {
        private readonly ShipSnapshot _state;
        private readonly float _invulnerability;
        public ShipStateMachine(ShipSnapshot state, float invulnerability)
        { _state = state; _invulnerability = invulnerability; }
        public bool CanFight => _state.state == ShipState.Active || _state.state == ShipState.Invulnerable;
        public bool AcceptsDamage => _state.state == ShipState.Active;
        public bool Tick(float dt)
        {
            if (_state.state != ShipState.Invulnerable && _state.state != ShipState.Exploding) return false;
            _state.stateRemaining = Math.Max(0, _state.stateRemaining - dt);
            if (_state.stateRemaining > 0) return false;
            if (_state.state == ShipState.Invulnerable)
            {
                _state.state = ShipState.Active;
                return false;
            }
            if (_state.lives == 0)
            {
                _state.state = ShipState.Destroyed;
                return false;
            }
            _state.state = ShipState.Invulnerable;
            _state.stateRemaining = _invulnerability;
            return true;
        }
        public void LoseLife()
        {
            _state.lives = Math.Max(0, _state.lives - 1);
            _state.state = ShipState.Exploding;
            _state.stateRemaining = .55f;
        }
    }

    public sealed class Spaceship : IDamageable, ICollidable, IPlayerTarget
    {
        private readonly ShipSnapshot _data;
        private readonly Balance _balance;
        private readonly IGameEventBus _events;
        private readonly IWeapon _ion, _neutron;
        private readonly RapidFireDecorator _rapid;
        private readonly PiercingDecorator _piercing = new PiercingDecorator();
        private readonly ShipStateMachine _state;
        public Health Health { get; }
        public V2 Position => _data.position;
        public V2 Velocity => _data.velocity;
        public float Radius => .23f;
        public bool CanFight => _state.CanFight;
        public bool Shielded => _data.shield > 0;

        public Spaceship(ShipSnapshot data, Balance balance, IGameEventBus events)
        {
            _data = data; _balance = balance; _events = events;
            Health = new Health(balance.maxHp, data.hp);
            _ion = new IonBlaster(balance.Weapon(WeaponKind.Ion));
            _neutron = new NeutronGun(balance.Weapon(WeaponKind.Neutron));
            _rapid = new RapidFireDecorator(balance.rapidMultiplier);
            _state = new ShipStateMachine(data, balance.invulnerability);
        }

        public void Tick(float dt, V2 direction)
        {
            _data.cooldown = Math.Max(0, _data.cooldown - dt);
            bool wasShielded = Shielded;
            _data.shield = Math.Max(0, _data.shield - dt);
            if (wasShielded && !Shielded) _events.Publish(GameCue.ShieldOff, Position);
            _data.rapid = Math.Max(0, _data.rapid - dt);
            _data.piercing = Math.Max(0, _data.piercing - dt);
            if (_state.Tick(dt)) Respawn();
            _data.velocity = CanFight
                ? (direction.LengthSquared > 1 ? direction.Unit : direction) * _balance.shipSpeed : default;
            V2 next = _data.position + _data.velocity * dt;
            _data.position = new V2(
                Math.Max(-_balance.arenaWidth / 2 + Radius, Math.Min(_balance.arenaWidth / 2 - Radius, next.x)),
                Math.Max(-_balance.arenaHeight / 2 + Radius, Math.Min(_balance.arenaHeight / 2 - Radius, next.y)));
        }

        private void Respawn()
        {
            Health.Heal(Health.Max);
            _data.hp = Health.Current;
            _data.position = new V2(0, -3.35f);
            _events.Publish(GameEventKind.Upgrade, "Hồi sinh · Bất tử 2 giây", Position);
        }

        public bool TakeDamage(DamageInfo damage)
        {
            if (!_state.AcceptsDamage || _data.shield > 0 || damage.Amount == 0) return false;
            Health.TakeDamage(damage.Amount);
            _data.hp = Health.Current;
            _events.Publish(GameEventKind.Damage, null, Position);
            if (Health.Current != 0) return true;
            _state.LoseLife();
            _data.level = Math.Max(1, _data.level - 1);
            _events.Publish(GameEventKind.Damage, "Mất một mạng", Position, GameCue.ShipExplosion);
            return true;
        }

        public void Fire(ProjectileEmitter emitter)
        {
            if (!CanFight || _data.cooldown > 0) return;
            IWeapon current = _data.weapon == WeaponKind.Ion ? _ion : _neutron;
            if (_data.rapid > 0) { _rapid.Wrap(current); current = _rapid; }
            if (_data.piercing > 0) { _piercing.Wrap(current); current = _piercing; }
            current.Fire(Position, _data.level, emitter);
            _data.cooldown = current.Cooldown;
            _events.Publish(GameEventKind.Shot, cue: _data.weapon == WeaponKind.Ion ? GameCue.IonShot : GameCue.NeutronShot);
        }

        public bool UseMissile()
        {
            if (!CanFight) return false;
            if (_data.missiles <= 0)
            {
                _events.Publish(GameCue.MissileEmpty, Position);
                return false;
            }
            _data.missiles--;
            return true;
        }

        public void Collect(ItemKind kind, ScoreSystem score)
        {
            GameCue cue = GameCue.ItemPickup;
            switch (kind)
            {
                case ItemKind.Gift:
                    _data.weapon = _data.weapon == WeaponKind.Ion ? WeaponKind.Neutron : WeaponKind.Ion;
                    break;
                case ItemKind.Crystal:
                    if (_data.level == 5)
                    {
                        score.AddScore(500);
                        cue = GameCue.PointsAward;
                    }
                    else
                    {
                        _data.level++;
                        _events.Publish(GameEventKind.Upgrade, "Nâng cấp súng · Cấp " + _data.level, Position);
                        cue = GameCue.WeaponPowerup;
                    }
                    break;
                case ItemKind.Piercing: _data.piercing = _balance.piercingDuration; break;
                case ItemKind.Rapid: _data.rapid = _balance.rapidDuration; break;
                case ItemKind.Shield:
                    _data.shield = _balance.shieldDuration;
                    cue = GameCue.ShieldOn;
                    break;
                case ItemKind.Missile:
                    _data.missiles = Math.Min(5, _data.missiles + 1);
                    cue = GameCue.MissilePickup;
                    break;
                case ItemKind.Drumstick:
                    score.ExtendCombo();
                    score.AddScore(50);
                    cue = GameCue.DrumstickPickup;
                    break;
            }
            _events.Publish(GameEventKind.Item, _balance.Item(kind).name, Position, cue);
        }
    }

    public sealed class ScoreSystem
    {
        private readonly GameSnapshot _state;
        private readonly Balance _balance;
        public ScoreSystem(GameSnapshot state, Balance balance) { _state = state; _balance = balance; }
        public void Tick(float dt)
        {
            _state.sinceKill += dt;
            if (_state.sinceKill > _balance.comboWindow) _state.combo = 1;
        }
        public long EnemyKilled(int points, int difficulty)
        {
            _state.combo = _state.sinceKill <= _balance.comboWindow ? Math.Min(5, _state.combo + 1) : 1;
            _state.sinceKill = 0;
            _state.kills++;
            long comboPoints = (long)points * _state.combo;
            long added = (long)Math.Round(comboPoints * (1 + .1 * (difficulty - 1)), MidpointRounding.AwayFromZero);
            AddScore(added);
            return added;
        }
        public void ExtendCombo() => _state.sinceKill = 0;
        public void ResetCombo() { _state.combo = 1; _state.sinceKill = _balance.comboWindow + 1; }
        public void AddScore(long amount)
        {
            if (amount > 0) _state.score += Math.Min(long.MaxValue - _state.score, amount);
        }
    }

    public sealed class LootTable
    {
        private readonly ItemDefinition[] _items;
        private readonly int[] _allCumulative, _rareCumulative;
        private readonly int _pityLimit;
        public LootTable(Balance balance)
        {
            _items = balance.items;
            _pityLimit = balance.pityLimit;
            _allCumulative = new int[_items.Length];
            _rareCumulative = new int[_items.Length];
            int all = 0, rare = 0;
            for (int i = 0; i < _items.Length; i++)
            {
                all += _items[i].weight;
                if (_items[i].rare) rare += _items[i].weight;
                _allCumulative[i] = all;
                _rareCumulative[i] = rare;
            }
        }
        public void EnemyKilled(GameSnapshot state, V2 position, bool boss)
        {
            bool forceRare = state.pity >= _pityLimit;
            if (!forceRare && !boss && state.random.Next() >= .32f) return;
            int[] cumulative = forceRare ? _rareCumulative : _allCumulative;
            int total = cumulative[cumulative.Length - 1];
            if (total == 0) return;
            int roll = 1 + (int)(state.random.Next() * total);
            int low = 0, high = cumulative.Length - 1;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (cumulative[middle] >= roll) high = middle;
                else low = middle + 1;
            }
            state.pity = _items[low].rare ? 0 : state.pity + 1;
            state.loot.Add(new LootSnapshot { kind = (ItemKind)low, position = position });
        }
    }
}
