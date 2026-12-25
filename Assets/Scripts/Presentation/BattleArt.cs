using System.Collections.Generic;
using CI.Core.Domain;
using CI.Core.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace CI.Presentation
{
    internal sealed class BattleArt
    {
        public const float MissileFlightTime = .18f;

        public readonly struct Frame
        {
            public readonly Texture2D Texture;
            public readonly Rect Uv;
            public readonly float Aspect;

            public Frame(Texture2D texture, int x, int y, int width, int height)
            {
                Texture = texture;
                Aspect = (float)width / height;
                Uv = texture == null ? new Rect(0, 0, 1, 1) : new Rect(
                    (x + .5f) / texture.width, 1 - (y + height - .5f) / texture.height,
                    (width - 1f) / texture.width, (height - 1f) / texture.height);
            }

            public void Draw(RawImage image)
            {
                image.texture = Texture;
                image.uvRect = Uv;
                image.enabled = Texture != null;
            }
        }

        public readonly struct Part
        {
            public readonly Frame Image;
            public readonly Rect Box;

            public Part(Frame image, float x, float y, float width, float height)
            { Image = image; Box = new Rect(x, y, width, height); }
        }

        private readonly Frame[] _ship, _robotProjectiles;
        private readonly Part[][] _chick, _hustChicken, _gunner, _armored, _mother, _robot;
        private readonly Frame _ion, _neutron, _enemyBolt, _egg;
        private readonly Dictionary<ItemKind, Frame> _pickups;
        public Frame Missile { get; }
        public Frame ShieldRing { get; }
        public Frame Laser { get; }
        public Frame[] Explosion { get; }
        public Frame[] EggBreak { get; }

        public BattleArt()
        {
            Texture2D ship = Load("spaceship");
            const int shipFrameWidth = 125;
            const int shipFrameHeight = 128;
            // The first five cells progress from a full left bank to a full right bank.
            _ship = new Frame[5];
            for (int i = 0; i < _ship.Length; i++)
                _ship[i] = new Frame(ship, i * shipFrameWidth, 0, shipFrameWidth, shipFrameHeight);

            _chick = ChickenSheet(Load("chick"), 96, 88, 1, .025f);
            _hustChicken = ChickenSheet(Load("sine-chicken"), 208, 144, 1.38f, .02f);
            _gunner = ChickenSheet(Load("gunner-chicken"), 182, 126, 1.15f, .10f);
            _armored = ChickenSheet(Load("armored-chicken"), 182, 126, 1.15f, .10f);

            _mother = ChickenSheet(Load("night-mother"), 416, 288, 1.38f, .02f);
            _robot = ChickenSheet(Load("eclipse-robot"), 416, 288, 1.38f, .02f);

            Texture2D robotProjectiles = Load("eclipse-projectiles");
            _robotProjectiles = new[]
            {
                new Frame(robotProjectiles, 0, 0, 70, 71),
                new Frame(robotProjectiles, 70, 0, 68, 122),
                new Frame(robotProjectiles, 138, 0, 89, 92),
                new Frame(robotProjectiles, 227, 0, 62, 92),
                new Frame(robotProjectiles, 290, 0, 62, 92)
            };
            _ion = Slice("bulletIon", 0, 0, 106, 32);
            _neutron = Slice("bulletNeutron", 0, 24, 182, 35);
            _enemyBolt = Slice("bullet-bolt1", 0, 0, 177, 87);
            _egg = Slice("egg", 0, 0, 48, 38);
            Missile = Slice("missile", 0, 0, 84, 68);
            ShieldRing = LoadFullFrame("shield-ring");
            _pickups = new Dictionary<ItemKind, Frame>
            {
                [ItemKind.Gift] = LoadPickup("hop-qua"),
                [ItemKind.Crystal] = LoadPickup("tinh-the"),
                [ItemKind.Piercing] = LoadPickup("dan-xuyen"),
                [ItemKind.Rapid] = LoadPickup("ban-nhanh"),
                [ItemKind.Shield] = LoadPickup("khien"),
                [ItemKind.Missile] = Missile,
                [ItemKind.Drumstick] = LoadPickup("dui-ga")
            };
            Laser = LoadFullFrame("laser");

            Texture2D explosion = Load("explosion4");
            Explosion = new[] { new Frame(explosion, 0, 0, 24, 24), new Frame(explosion, 57, 0, 40, 42),
                new Frame(explosion, 145, 0, 53, 54), new Frame(explosion, 260, 0, 59, 64),
                new Frame(explosion, 392, 0, 66, 72), new Frame(explosion, 533, 0, 80, 81),
                new Frame(explosion, 0, 90, 98, 96), new Frame(explosion, 0, 211, 120, 124),
                new Frame(explosion, 0, 467, 130, 132), new Frame(explosion, 0, 598, 129, 127) };
            Texture2D splat = Load("eggbreak");
            EggBreak = new[] { new Frame(splat, 0, 0, 32, 28), new Frame(splat, 0, 66, 61, 40),
                new Frame(splat, 0, 147, 73, 44), new Frame(splat, 0, 192, 74, 45) };
        }

        public Frame Ship(float bank) => bank switch
        {
            < -.62f => _ship[0],
            < -.12f => _ship[1],
            <= .12f => _ship[2],
            <= .62f => _ship[3],
            _ => _ship[4]
        };

        public Part[] Enemy(EnemySnapshot enemy)
        {
            int frame = Mathf.FloorToInt(enemy.age * 12 + enemy.id);
            int pose = frame % 6;
            int flap = pose <= 3 ? pose : 6 - pose;
            return enemy.kind switch
            {
                EnemyKind.Sine or EnemyKind.Diver => _hustChicken[flap],
                EnemyKind.Gunner => _gunner[flap],
                EnemyKind.Armored => _armored[flap],
                EnemyKind.Mother => MotherPose(enemy),
                EnemyKind.Robot => RobotPose(enemy),
                _ => _chick[flap]
            };
        }

        private Part[] MotherPose(EnemySnapshot enemy)
        {
            if (enemy.phase == BossState.Enraged) return _mother[2];
            if (!BossPhaseRules.IsFighting(enemy.phase)) return _mother[0];

            int pose = (Mathf.FloorToInt(enemy.age * 6f) % 4) switch
            {
                1 => 1,
                3 => 3,
                _ => 0
            };
            return _mother[pose];
        }

        private Part[] RobotPose(EnemySnapshot enemy)
        {
            if (enemy.HasActiveLaser) return _robot[2];
            if (enemy.warning > 0) return _robot[1];

            // Every third attack is a laser. Its pattern step is retained through the cooldown.
            bool cooling = enemy.patternStep > 0 && enemy.patternStep % 3 == 0 && enemy.fireTimer > 0;
            return _robot[cooling || enemy.phase == BossState.Staggered ? 3 : 0];
        }

        public Frame Projectile(ProjectileSnapshot shot)
        {
            switch (shot.kind)
            {
                case ProjectileKind.Ion: return _ion;
                case ProjectileKind.Neutron: return _neutron;
                case ProjectileKind.Egg: return _egg;
                case ProjectileKind.Laser: return Laser;
                case ProjectileKind.RobotBolt:
                    float angle = Mathf.Atan2(shot.velocity.y, shot.velocity.x) + Mathf.PI;
                    int index = Mathf.FloorToInt(angle * _robotProjectiles.Length / (Mathf.PI * 2));
                    return _robotProjectiles[Mathf.Clamp(index, 0, _robotProjectiles.Length - 1)];
                default: return _enemyBolt;
            }
        }

        public Frame Pickup(ItemKind kind) => _pickups.TryGetValue(kind, out Frame image) ? image : default;

        private static Part[][] ChickenSheet(Texture2D texture, int cellWidth, int cellHeight,
            float width, float top)
        {
            var parts = new Part[4][];
            float left = (1 - width) / 2;
            float height = width * cellHeight / cellWidth;
            for (int i = 0; i < parts.Length; i++)
            {
                var frame = new Frame(texture, (i % 2) * cellWidth, (i / 2) * cellHeight, cellWidth, cellHeight);
                parts[i] = new[] { new Part(frame, left, top, width, height) };
            }
            return parts;
        }

        private static Frame Slice(string name, int x, int y, int width, int height) => new Frame(Load(name), x, y, width, height);

        private static Frame LoadPickup(string name) => LoadFullFrame("Pickups/" + name);

        private static Frame LoadFullFrame(string name)
        {
            Texture2D texture = Load(name);
            return texture == null ? default : new Frame(texture, 0, 0, texture.width, texture.height);
        }

        private static Texture2D Load(string name)
        {
            Texture2D texture = Resources.Load<Texture2D>("Art/Battle/" + name);
            if (texture == null) Debug.LogError("Thiếu hình vật thể: " + name);
            return texture;
        }
    }
}
