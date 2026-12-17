using System;
using System.Collections.Generic;

namespace CI.Core.Shared
{
    public enum PlayMode { Campaign, Endless, BossRush }
    public enum SessionState { Playing, Paused, Won, Lost }
    public enum EnemyKind { Scout, Sine, Diver, Gunner, Armored, Mother, Robot }
    public enum ItemKind { Gift, Crystal, Piercing, Rapid, Shield, Missile, Drumstick }
    public enum WeaponKind { Ion, Neutron }
    public enum ProjectileKind { Unknown, Ion, Neutron, Egg, EnemyBolt, RobotBolt, Laser }
    public enum ShipState { Active, Invulnerable, Exploding, Destroyed }
    public enum BossState { Entering, Phase1, Phase2, Enraged, Staggered, Dying }
    public static class BossPhaseRules
    {
        public static bool IsFighting(BossState phase) => phase >= BossState.Phase1 && phase <= BossState.Enraged;

        public static bool IsValid(BossState phase, BossState nextPhase) =>
            phase >= BossState.Entering && phase <= BossState.Dying &&
            nextPhase >= BossState.Entering && nextPhase <= BossState.Dying &&
            (phase != BossState.Staggered || IsFighting(nextPhase));
    }

    public enum GameEventKind { Shot, Damage, EnemyKilled, Item, Upgrade, Missile, NewWave, BossWarning, Phase, Outcome, Cue }

    public enum GameCue
    {
        None, IonShot, NeutronShot, PlasmaHit, MetalHit, ChickenCollision, EggDrop, EggCrack, EggSplat,
        ChickenDefeat, ShipExplosion, MissileLaunch, MissileExplosion, MotherCry, LaserWarning, LaserSweep,
        BossDefeat, ItemPickup, WeaponPowerup, PointsAward, ShieldOn, ShieldOff, MissilePickup, DrumstickPickup,
        MenuConfirm, WaveStart, MissileEmpty, MotherPhase
    }

    [Serializable]
    public struct V2
    {
        public float x, y;
        public V2(float x, float y) { this.x = x; this.y = y; }
        public float LengthSquared => x * x + y * y;
        public V2 Unit => LengthSquared < 0.000001f ? new V2(0, -1) : this * (1f / (float)Math.Sqrt(LengthSquared));
        public static V2 operator +(V2 a, V2 b) => new V2(a.x + b.x, a.y + b.y);
        public static V2 operator -(V2 a, V2 b) => new V2(a.x - b.x, a.y - b.y);
        public static V2 operator *(V2 a, float s) => new V2(a.x * s, a.y * s);
        public static float Dot(V2 a, V2 b) => a.x * b.x + a.y * b.y;
    }

    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly V2 Direction;
        public readonly bool Piercing;
        public DamageInfo(int amount, V2 direction, bool piercing = false)
        { Amount = Math.Max(0, amount); Direction = direction; Piercing = piercing; }
    }

    public interface IDamageable { Health Health { get; } bool TakeDamage(DamageInfo damage); }
    public interface ICollidable { V2 Position { get; } float Radius { get; } }
    public interface IPlayerTarget { V2 Position { get; } V2 Velocity { get; } }
    public interface IStaggerable { void Stagger(float seconds); }
    public interface ITargetCollider : IDamageable, ICollidable
    {
        int Id { get; }
        V2 Previous { get; }
        bool CanCollide { get; }
        int ContactDamage { get; }
        bool IsDiver { get; }
        bool HasActiveLaser { get; }
        GameCue ProjectileHitCue { get; }
    }

    public interface IGameControls
    {
        void SetDirection(V2 direction);
        void RequestFire();
        void RequestMissile();
        void TogglePause();
    }

    [Serializable]
    public sealed class Health
    {
        public int Current { get; private set; }
        public int Max { get; }
        public Health(int max, int current) { Max = Math.Max(max, 1); Current = Math.Min(Max, Math.Max(0, current)); }
        public void TakeDamage(int amount) => Current = Math.Max(0, Current - Math.Max(0, amount));
        public void Heal(int amount) => Current += Math.Min(Math.Max(0, amount), Max - Current);
    }

    public class GameException : Exception
    {
        public GameException(string message, Exception inner = null) : base(message, inner) { }
    }

    public sealed class GameEvent
    {
        public readonly GameEventKind Kind;
        public readonly string Text;
        public readonly V2 Position;
        public readonly GameCue Cue;
        public GameEvent(GameEventKind kind, string text, V2 position, GameCue cue = GameCue.None)
        { Kind = kind; Text = text; Position = position; Cue = cue; }
    }

    public interface IGameEventBus
    {
        event Action<GameEvent> Published;
        void Publish(GameEventKind kind, string text = null, V2 position = default, GameCue cue = GameCue.None);
        void Publish(GameCue cue, V2 position = default);
    }

    public sealed class GameEventBus : IGameEventBus
    {
        public event Action<GameEvent> Published;
        public void Publish(GameEventKind kind, string text = null, V2 position = default, GameCue cue = GameCue.None)
            => Published?.Invoke(new GameEvent(kind, text, position, cue));
        public void Publish(GameCue cue, V2 position = default) => Publish(GameEventKind.Cue, position: position, cue: cue);
    }

    [Serializable]
    public sealed class RandomState
    {
        public int value = 29;
        public float Next()
        {
            uint bits = unchecked((uint)value);
            bits ^= bits << 13;
            bits ^= bits >> 17;
            bits ^= bits << 5;
            value = unchecked((int)bits);
            return (bits >> 8) * (1f / 16777216f);
        }
    }

    public sealed class ObjectPool<T> where T : class, new()
    {
        private readonly Stack<T> _available = new Stack<T>();
        public ObjectPool(int reserve)
        {
            for (int i = 0; i < reserve; i++) _available.Push(new T());
        }
        public T Rent() => _available.Count == 0 ? new T() : _available.Pop();
        public void Return(T value) => _available.Push(value);
    }
}
