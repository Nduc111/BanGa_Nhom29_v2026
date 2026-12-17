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

            private Frame(Texture2D texture, Rect uv, float aspect)
            { Texture = texture; Uv = uv; Aspect = aspect; }

            public Frame Mirrored() => new Frame(Texture, new Rect(Uv.xMax, Uv.y, -Uv.width, Uv.height), Aspect);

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
        private readonly Part[][] _chick, _sine, _diver, _armored;
        private readonly Part[] _gunner, _mother, _motherEnraged, _robot;
        private readonly Frame _ion, _neutron, _enemyBolt, _egg;
        private readonly Dictionary<ItemKind, Frame> _pickups;
        public Frame Missile { get; }
        public Frame ShieldRing { get; }
        public Frame Laser { get; }
        public Frame LaserWarning { get; }
        public Frame EnergyRings { get; }
        public Frame[] Explosion { get; }
        public Frame[] EggBreak { get; }
        public Frame[] Shell { get; }

        public BattleArt()
        {
            Texture2D ship = Load("spaceship");
            _ship = new[]
            {
                new Frame(ship, 232, 0, 115, 107),
                new Frame(ship, 444, 114, 107, 119),
                new Frame(ship, 660, 114, 106, 119), // Center pose in the bank sequence.
                new Frame(ship, 876, 114, 107, 119),
                new Frame(ship, 911, 234, 114, 108)
            };

            Texture2D chick = Load("chick");
            _chick = new[]
            {
                new[] { new Part(new Frame(chick, 0, 0, 77, 82), .08f, .03f, .84f, .91f) },
                new[] { new Part(new Frame(chick, 0, 82, 79, 82), .07f, .03f, .86f, .91f) },
                new[] { new Part(new Frame(chick, 0, 164, 87, 79), .03f, .04f, .94f, .88f) },
                new[] { new Part(new Frame(chick, 0, 244, 93, 77), 0, .05f, 1, .86f) }
            };

            Texture2D wingSheet = Load("chicken-wings");
            var wingsUp = new Frame(wingSheet, 0, 0, 128, 113);
            var wingsDown = new Frame(wingSheet, 0, 222, 148, 83);
            var face = Slice("chicken-face", 194, 142, 32, 49);
            _sine = ChickenPoses(wingsUp, wingsDown, Slice("chicken-body-leotard2", 128, 210, 64, 70), face);
            _diver = ChickenPoses(wingsUp, wingsDown, Slice("chicken-body-stripes", 0, 0, 72, 56), face);
            _armored = ChickenPoses(wingsUp, wingsDown, Slice("chicken-body-metal", 0, 240, 68, 60), face);

            Texture2D astronaut = Load("astronaut-chicken");
            _gunner = new[]
            {
                new Part(new Frame(astronaut, 146, 168, 209, 75), 0, .4f, 1, .36f),
                new Part(new Frame(astronaut, 305, 0, 160, 75), .26f, .70f, .48f, .23f),
                new Part(new Frame(astronaut, 0, 0, 102, 166), .22f, .02f, .56f, .84f)
            };

            Texture2D motherLimbs = Load("superchick-limbs");
            Texture2D motherHeads = Load("superchick-head");
            var motherWing = new Frame(motherLimbs, 0, 194, 285, 188);
            var motherLegs = new Frame(motherLimbs, 0, 0, 412, 194);
            var motherBody = Slice("superchick-body", 0, 0, 338, 258);
            _mother = SuperChicken(motherWing, motherLegs, motherBody, new Frame(motherHeads, 536, 0, 134, 212));
            _motherEnraged = SuperChicken(motherWing, motherLegs, motherBody, new Frame(motherHeads, 0, 0, 134, 212));

            Texture2D arm = Load("ironchef-arm");
            var armSegment = new Frame(arm, 0, 0, 338, 68);
            var claw = new Frame(arm, 338, 67, 168, 112);
            _robot = new[]
            {
                new Part(armSegment.Mirrored(), .04f, .49f, .36f, .10f),
                new Part(armSegment, .60f, .49f, .36f, .10f),
                new Part(claw.Mirrored(), 0, .46f, .25f, .17f),
                new Part(claw, .75f, .46f, .25f, .17f),
                new Part(Slice("ironchef-body", 0, 0, 328, 471), .20f, 0, .63f, .90f),
                new Part(Slice("ironchef-apron", 0, 0, 347, 171), .20f, .70f, .60f, .28f)
            };

            Texture2D robotProjectiles = Load("ironchef-projectiles");
            _robotProjectiles = new[] { new Frame(robotProjectiles, 0, 0, 70, 71),
                new Frame(robotProjectiles, 228, 0, 60, 92), new Frame(robotProjectiles, 288, 0, 66, 92) };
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
            Laser = Slice("laser", 0, 115, 512, 113);
            LaserWarning = Slice("warningBeam", 0, 0, 512, 23);
            EnergyRings = Slice("taperBeam-rings", 0, 0, 512, 287);

            Texture2D explosion = Load("explosion4");
            Explosion = new[] { new Frame(explosion, 0, 0, 24, 24), new Frame(explosion, 57, 0, 40, 42),
                new Frame(explosion, 145, 0, 53, 54), new Frame(explosion, 260, 0, 59, 64),
                new Frame(explosion, 392, 0, 66, 72), new Frame(explosion, 533, 0, 80, 81),
                new Frame(explosion, 0, 90, 98, 96), new Frame(explosion, 0, 211, 120, 124),
                new Frame(explosion, 0, 467, 130, 132), new Frame(explosion, 0, 598, 129, 127) };
            Texture2D splat = Load("eggbreak");
            EggBreak = new[] { new Frame(splat, 0, 0, 32, 28), new Frame(splat, 0, 66, 61, 40),
                new Frame(splat, 0, 147, 73, 44), new Frame(splat, 0, 192, 74, 45) };
            Texture2D shell = Load("debris-eggshell");
            Shell = new[] { new Frame(shell, 0, 0, 50, 46), new Frame(shell, 50, 0, 51, 49),
                new Frame(shell, 101, 0, 49, 51) };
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
            int wings = pose < 2 || pose == 5 ? 0 : 1;
            return enemy.kind switch
            {
                EnemyKind.Sine => _sine[wings],
                EnemyKind.Diver => _diver[wings],
                EnemyKind.Gunner => _gunner,
                EnemyKind.Armored => _armored[wings],
                EnemyKind.Mother => enemy.phase == BossState.Enraged ? _motherEnraged : _mother,
                EnemyKind.Robot => _robot,
                _ => _chick[pose <= 3 ? pose : 6 - pose]
            };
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

        private static Part[][] ChickenPoses(Frame wingsUp, Frame wingsDown, Frame body, Frame face)
        {
            var torso = new Part(body, .23f, .38f, .54f, .50f);
            var head = new Part(face, .34f, 0, .32f, .53f);
            return new[] { new[] { new Part(wingsUp, 0, .18f, 1, .79f), torso, head },
                new[] { new Part(wingsDown, 0, .41f, 1, .56f), torso, head } };
        }

        private static Part[] SuperChicken(Frame wing, Frame legs, Frame body, Frame head) => new[]
        {
            new Part(wing.Mirrored(), 0, .42f, .39f, .29f),
            new Part(wing, .61f, .42f, .39f, .29f),
            new Part(legs, .19f, .69f, .62f, .30f),
            new Part(body, .18f, .31f, .64f, .49f),
            new Part(head, .34f, 0, .32f, .49f)
        };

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
