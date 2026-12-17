using System;
using System.Collections.Generic;
using CI.Core.Shared;

namespace CI.Core.Domain
{
    [Serializable] public sealed class Balance
    {
        public int maxHp = 100, lives = 3, missileDamage = 100, pityLimit = 12;
        public float arenaWidth = 16, arenaHeight = 9, shipSpeed = 6.2f, invulnerability = 2, comboWindow = 1.5f;
        public float shieldDuration = 8, piercingDuration = 10, rapidDuration = 10, rapidMultiplier = 1.6f;
        public float missileBossRatio = .30f, missileStagger = 1.5f;
        public WeaponDefinition[] weapons;
        public EnemyDefinition[] enemies;
        public ItemDefinition[] items;
        public WeaponDefinition Weapon(WeaponKind kind) => weapons[(int)kind];
        public EnemyDefinition Enemy(EnemyKind kind) => enemies[(int)kind];
        public ItemDefinition Item(ItemKind kind) => items[(int)kind];
    }

    [Serializable] public sealed class WeaponDefinition
    {
        public string name;
        public float cooldown, speed, spread;
        public int damage;
    }

    [Serializable] public sealed class EnemyDefinition
    {
        public string name;
        public int hp, damage, score, cost;
        public float speed, radius, fireInterval;
    }

    [Serializable] public sealed class ItemDefinition
    {
        public string name;
        public int weight;
        public bool rare;
    }

    [Serializable] public sealed class LevelDefinition
    {
        public int id, difficulty;
        public string name, description;
        public WaveDefinition[] waves;
    }

    [Serializable] public sealed class WaveDefinition
    {
        public string name;
        public EnemyGroup[] groups;
    }

    [Serializable] public sealed class EnemyGroup
    {
        public EnemyKind kind;
        public int count;
    }

    [Serializable] public sealed class EndlessDefinition
    {
        public int initialBudget = 3, increasePerWave = 2, maxEnemies = 24, bossEvery = 10;
    }

    [Serializable] public sealed class ShipSnapshot
    {
        public V2 position, velocity;
        public int hp, lives, level = 1, missiles = 2;
        public WeaponKind weapon;
        public ShipState state;
        public float stateRemaining, cooldown, rapid, piercing, shield;

        internal ShipSnapshot Copy() => (ShipSnapshot)MemberwiseClone();
    }

    [Serializable] public sealed class EnemySnapshot
    {
        public int id, hp, patternStep;
        public EnemyKind kind;
        public BossState phase, nextPhase;
        public V2 position, previous, origin;
        public float age, fireTimer, stagger, pathDistance, warning, laserRemaining, laserAngle;
        public bool summoned;
        public bool HasActiveLaser => kind == EnemyKind.Robot && hp > 0 &&
            BossPhaseRules.IsFighting(phase) && laserRemaining > 0;

        internal EnemySnapshot Copy() => (EnemySnapshot)MemberwiseClone();
    }

    [Serializable] public sealed class ProjectileSnapshot
    {
        public V2 position, previous, velocity;
        public ProjectileKind kind;
        public float radius, lifetime;
        public int damage, hitsRemaining, sourceEnemyId;
        public bool hostile, piercing;
        public List<int> hitEnemies = new List<int>(3);

        internal ProjectileSnapshot Copy()
        {
            var copy = (ProjectileSnapshot)MemberwiseClone();
            copy.hitEnemies = new List<int>(hitEnemies);
            return copy;
        }
    }

    [Serializable] public sealed class LootSnapshot
    {
        public ItemKind kind;
        public V2 position;
    }

    [Serializable] public sealed class GameSnapshot
    {
        public int version = 1, levelId, wave, nextEnemyId, combo = 1, pity, kills, wavesCompleted;
        public PlayMode mode;
        public long score;
        public float elapsed, sinceKill, waveDelay, accumulator;
        public string matchId, savedAt;
        public ShipSnapshot ship;
        public RandomState random = new RandomState();
        public List<EnemySnapshot> enemies = new List<EnemySnapshot>();
        public List<ProjectileSnapshot> projectiles = new List<ProjectileSnapshot>();
        public List<LootSnapshot> loot = new List<LootSnapshot>();

        public GameSnapshot CopyForSave(string timestamp)
        {
            var copy = (GameSnapshot)MemberwiseClone();
            copy.savedAt = timestamp;
            copy.ship = ship.Copy();
            copy.random = new RandomState { value = random.value };
            copy.enemies = enemies.ConvertAll(enemy => enemy.Copy());
            copy.projectiles = projectiles.ConvertAll(shot => shot.Copy());
            copy.loot = loot.ConvertAll(item => new LootSnapshot { kind = item.kind, position = item.position });
            return copy;
        }
    }

    public interface ISaveStorage
    {
        void Write(int slot, GameSnapshot snapshot);
        GameSnapshot Read(int slot);
    }

    [Serializable] public sealed class ScoreRecord
    {
        public PlayMode mode;
        public int level, waves;
        public long points;
        public float time;
    }
}
