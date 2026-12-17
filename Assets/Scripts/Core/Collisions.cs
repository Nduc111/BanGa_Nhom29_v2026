using System;
using System.Collections.Generic;
using CI.Core.Domain;
using CI.Core.Shared;

namespace CI.Core.Combat
{
    public static class ContinuousCollision
    {
        public static bool Sweep(V2 a0, V2 a1, V2 b0, V2 b1, float radius, out float time)
        {
            time = 0;
            V2 between = a0 - b0;
            V2 travel = (a1 - a0) - (b1 - b0);
            float c = between.LengthSquared - radius * radius;
            if (c <= 0) return true;
            float a = travel.LengthSquared;
            if (a < .000001f) return false;
            float halfB = V2.Dot(between, travel);
            float determinant = halfB * halfB - a * c;
            if (determinant < 0 || halfB >= 0) return false;
            time = (-halfB - (float)Math.Sqrt(determinant)) / a;
            return time >= 0 && time <= 1;
        }
    }

    public sealed class SpatialHashGrid
    {
        private readonly Dictionary<long, List<ITargetCollider>> _cells = new Dictionary<long, List<ITargetCollider>>();
        private readonly List<List<ITargetCollider>> _used = new List<List<ITargetCollider>>();
        private readonly Stack<List<ITargetCollider>> _free = new Stack<List<ITargetCollider>>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private static int Cell(float value) => (int)Math.Floor(value / 1.15f);
        private static long Key(int x, int y) => ((long)x << 32) | (uint)y;

        public void Rebuild(IReadOnlyList<ITargetCollider> targets)
        {
            foreach (List<ITargetCollider> list in _used) { list.Clear(); _free.Push(list); }
            _used.Clear();
            _cells.Clear();
            foreach (ITargetCollider target in targets)
            {
                if (!target.CanCollide) continue;
                V2 a = target.Previous, b = target.Position;
                for (int x = Cell(Math.Min(a.x, b.x) - target.Radius); x <= Cell(Math.Max(a.x, b.x) + target.Radius); x++)
                for (int y = Cell(Math.Min(a.y, b.y) - target.Radius); y <= Cell(Math.Max(a.y, b.y) + target.Radius); y++)
                {
                    long key = Key(x, y);
                    if (!_cells.TryGetValue(key, out List<ITargetCollider> list))
                    {
                        list = _free.Count == 0 ? new List<ITargetCollider>(4) : _free.Pop();
                        _used.Add(list);
                        _cells.Add(key, list);
                    }
                    list.Add(target);
                }
            }
        }
        public void Query(V2 a, V2 b, float radius, List<ITargetCollider> output)
        {
            output.Clear();
            _seen.Clear();
            for (int x = Cell(Math.Min(a.x, b.x) - radius); x <= Cell(Math.Max(a.x, b.x) + radius); x++)
            for (int y = Cell(Math.Min(a.y, b.y) - radius); y <= Cell(Math.Max(a.y, b.y) + radius); y++)
            {
                if (!_cells.TryGetValue(Key(x, y), out List<ITargetCollider> list)) continue;
                foreach (ITargetCollider target in list)
                    if (_seen.Add(target.Id)) output.Add(target);
            }
        }
    }
    public sealed class CombatResolver
    {
        private readonly struct Contact
        {
            public readonly ITargetCollider Target;
            public readonly float Time;
            public Contact(ITargetCollider target, float time) { Target = target; Time = time; }
        }
        private static readonly Comparison<Contact> ContactOrder = (a, b) =>
        {
            int order = a.Time.CompareTo(b.Time);
            return order == 0 ? a.Target.Id.CompareTo(b.Target.Id) : order;
        };
        private readonly SpatialHashGrid _grid = new SpatialHashGrid();
        private readonly List<ITargetCollider> _candidates = new List<ITargetCollider>(32);
        private readonly List<Contact> _contacts = new List<Contact>(16);
        private readonly IGameEventBus _events;

        public CombatResolver(IGameEventBus events) => _events = events;

        public void Tick(float dt, V2 previousShip, Spaceship ship, IReadOnlyList<ITargetCollider> enemies,
            List<ProjectileSnapshot> shots, ProjectileEmitter emitter, Balance balance)
        {
            _grid.Rebuild(enemies);
            for (int i = 0; i < shots.Count;)
            {
                ProjectileSnapshot shot = shots[i];
                if (shot.kind == ProjectileKind.Laser && !LaserSourceIsActive(shot.sourceEnemyId, enemies))
                {
                    emitter.ReleaseAt(i);
                    continue;
                }

                shot.previous = shot.position;
                shot.position += shot.velocity * dt;
                shot.lifetime -= dt;
                if (shot.hostile)
                {
                    if (ContinuousCollision.Sweep(shot.previous, shot.position, previousShip, ship.Position,
                        shot.radius + ship.Radius, out _))
                    {
                        bool damaged = ship.TakeDamage(new DamageInfo(shot.damage, shot.velocity));
                        if (shot.kind == ProjectileKind.Egg && (damaged || ship.Shielded))
                            _events.Publish(damaged ? GameCue.EggSplat : GameCue.EggCrack, ship.Position);
                        if (damaged && (shot.kind == ProjectileKind.EnemyBolt || shot.kind == ProjectileKind.RobotBolt))
                            _events.Publish(shot.kind == ProjectileKind.RobotBolt ? GameCue.MetalHit : GameCue.PlasmaHit, ship.Position);
                        shot.hitsRemaining = 0;
                    }
                }
                else HitEnemies(shot);
                bool outside = Math.Abs(shot.position.x) > balance.arenaWidth / 2 + 1 ||
                    Math.Abs(shot.position.y) > balance.arenaHeight / 2 + 1;
                if (shot.hitsRemaining <= 0 || shot.lifetime <= 0 || outside) emitter.ReleaseAt(i);
                else i++;
            }

            _grid.Query(previousShip, ship.Position, ship.Radius, _candidates);
            foreach (ITargetCollider target in _candidates)
            {
                if (!target.CanCollide || !ContinuousCollision.Sweep(previousShip, ship.Position,
                    target.Previous, target.Position, ship.Radius + target.Radius, out _)) continue;
                bool damaged = ship.TakeDamage(new DamageInfo(target.ContactDamage, target.Position - target.Previous));
                if (damaged || (ship.CanFight && ship.Shielded))
                    _events.Publish(GameCue.ChickenCollision, ship.Position);
                if (target.IsDiver && (damaged || (ship.CanFight && ship.Shielded)))
                    target.TakeDamage(new DamageInfo(target.Health.Max, default, true));
            }
        }

        private static bool LaserSourceIsActive(int sourceEnemyId, IReadOnlyList<ITargetCollider> enemies)
        {
            // Old saves used zero for an unspecified owner and still require a live sweep.
            for (int i = 0; i < enemies.Count; i++)
                if ((sourceEnemyId == 0 || enemies[i].Id == sourceEnemyId) && enemies[i].HasActiveLaser) return true;
            return false;
        }

        private void HitEnemies(ProjectileSnapshot shot)
        {
            _grid.Query(shot.previous, shot.position, shot.radius, _candidates);
            _contacts.Clear();
            foreach (ITargetCollider target in _candidates)
                if (target.CanCollide && !shot.hitEnemies.Contains(target.Id) &&
                    ContinuousCollision.Sweep(shot.previous, shot.position, target.Previous, target.Position,
                    shot.radius + target.Radius, out float time)) _contacts.Add(new Contact(target, time));
            _contacts.Sort(ContactOrder);
            foreach (Contact contact in _contacts)
            {
                if (!contact.Target.TakeDamage(new DamageInfo(shot.damage, shot.velocity, shot.piercing))) continue;
                _events.Publish(contact.Target.ProjectileHitCue, contact.Target.Position);
                shot.hitEnemies.Add(contact.Target.Id);
                if (--shot.hitsRemaining <= 0) break;
            }
        }
    }
}
