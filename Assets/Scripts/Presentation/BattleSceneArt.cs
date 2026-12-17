using System.Collections.Generic;
using CI.Core.Domain;
using CI.Core.Session;
using CI.Core.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace CI.Presentation
{
    internal sealed class BattleSceneArt
    {
        private const float ShipNoseUp = 90f;
        private const float ShipBankRate = 11f;
        private const float ShipSize = 78f;
        private const float ShieldDiameter = 132f;
        private const float DamageBlinkStep = .17f;
        private const float DamageBlinkDuration = DamageBlinkStep * 4;
        private readonly ArcadeCanvas _ui;
        private readonly Balance _balance;
        private readonly BattleArt _art;
        private readonly float _width, _height, _scale;
        private readonly RectTransform _actors, _projectiles, _items, _effects;
        private readonly RawImage _ship, _shipShield, _laserRings, _laser;
        private readonly Image _flash;
        private readonly List<EnemyFigure> _enemies = new List<EnemyFigure>();
        private readonly List<RawImage> _shots = new List<RawImage>();
        private readonly List<RawImage> _loot = new List<RawImage>();
        private readonly BattleArt.Frame[] _missile, _motherRings;
        private readonly List<Transient> _activeEffects = new List<Transient>();
        private readonly Stack<RawImage> _effectPool = new Stack<RawImage>();
        private float _flashRemaining, _shipBank, _damageBlink;

        private sealed class EnemyFigure
        {
            public RectTransform Root;
            public readonly List<RawImage> Parts = new List<RawImage>(6);
        }

        private struct Transient
        {
            public RawImage Image;
            public BattleArt.Frame[] Frames;
            public V2 Position, Travel;
            public float Age, Duration, Size, Angle;
            public bool Flash, Grows;
        }

        public BattleSceneArt(ArcadeCanvas ui, Balance balance, BattleArt art, RectTransform arena,
            float width, float height, float scale)
        {
            _ui = ui; _balance = balance; _art = art;
            _width = width; _height = height; _scale = scale;
            _items = ArcadeCanvas.Rect("Vật phẩm", arena, 0, 0, width, height);
            _actors = ArcadeCanvas.Rect("Chiến cơ và gà", arena, 0, 0, width, height);
            _projectiles = ArcadeCanvas.Rect("Đạn và laser", arena, 0, 0, width, height);
            _effects = ArcadeCanvas.Rect("Hiệu ứng va chạm", arena, 0, 0, width, height);
            _flash = ui.Box(arena, "Ánh chớp tên lửa", 0, 0, width, height, Color.clear);
            _shipShield = MakeImage(_actors, "Vòng khiên tàu");
            _shipShield.gameObject.SetActive(false);
            _ship = MakeImage(_actors, "Chiến cơ");
            _laserRings = MakeImage(_projectiles, "Vòng năng lượng laser");
            art.EnergyRings.Draw(_laserRings);
            _laserRings.gameObject.SetActive(false);
            _laser = MakeImage(_projectiles, "Laser quét");
            _missile = new[] { art.Missile };
            _motherRings = new[] { art.EnergyRings };
        }

        public EnemySnapshot Show(GameSession game, float dt)
        {
            DrawShip(game.Ship, game.Elapsed, dt);
            EnemySnapshot boss = null;
            EnemySnapshot laserSource = null;
            for (int i = 0; i < game.Enemies.Count; i++)
            {
                EnemySnapshot enemy = game.Enemies[i];
                bool large = enemy.kind == EnemyKind.Mother || enemy.kind == EnemyKind.Robot;
                float size = _balance.Enemy(enemy.kind).radius * _scale * 2 * (large ? 1.23f : 1.38f);
                DrawEnemy(i, enemy, size);
                if (large) boss = enemy;
                if (enemy.HasActiveLaser || (laserSource == null && enemy.kind == EnemyKind.Robot && enemy.warning > 0))
                    laserSource = enemy;
            }
            for (int i = game.Enemies.Count; i < _enemies.Count; i++) _enemies[i].Root.gameObject.SetActive(false);
            DrawProjectiles(game.Projectiles);
            DrawLoot(game.Items);
            DrawLaser(laserSource);
            _flashRemaining = Mathf.Max(0, _flashRemaining - dt);
            DrawEffects(dt);
            _flash.color = new Color(.7f, .94f, 1, _flashRemaining * .84f);
            return boss;
        }

        public void OnShipDamaged()
        {
            if (_damageBlink <= 0) _damageBlink = DamageBlinkDuration;
        }

        private void DrawShip(ShipSnapshot ship, float elapsed, float dt)
        {
            bool present = ship.state == ShipState.Active || ship.state == ShipState.Invulnerable;
            _ship.gameObject.SetActive(present);
            bool shielded = present && ship.shield > 0;
            _shipShield.gameObject.SetActive(shielded);
            if (!present)
            {
                _damageBlink = 0;
                _shipBank = 0;
                return;
            }

            if (shielded) Draw(_shipShield, _art.ShieldRing, ship.position, ShieldDiameter, 0);

            float lateral = Mathf.Clamp(ship.velocity.x / (_balance.shipSpeed * .7f), -1f, 1f);
            _shipBank = Mathf.MoveTowards(_shipBank, lateral, dt * ShipBankRate);
            Draw(_ship, _art.Ship(_shipBank), ship.position, ShipSize, ShipNoseUp);

            float alpha = ship.state == ShipState.Invulnerable ? .50f + .50f * Mathf.Abs(Mathf.Sin(elapsed * 13)) : 1;
            if (_damageBlink > 0)
            {
                int phase = Mathf.FloorToInt((DamageBlinkDuration - _damageBlink) / DamageBlinkStep);
                if (phase % 2 == 0) alpha *= .24f;
                _damageBlink = Mathf.Max(0, _damageBlink - dt);
            }
            _ship.color = new Color(1, 1, 1, alpha);
        }

        private void DrawEnemy(int index, EnemySnapshot enemy, float size)
        {
            if (index == _enemies.Count)
            {
                RectTransform root = ArcadeCanvas.Rect("Gà", _actors, 0, 0, 1, 1);
                root.pivot = new Vector2(.5f, .5f);
                _enemies.Add(new EnemyFigure { Root = root });
            }
            EnemyFigure figure = _enemies[index];
            figure.Root.gameObject.SetActive(true);
            Place(figure.Root, enemy.position, size, size);
            float tilt = enemy.kind == EnemyKind.Diver ? Mathf.Clamp((enemy.position.x - enemy.previous.x) * -160, -26, 26) : 0;
            figure.Root.localRotation = Quaternion.Euler(0, 0, tilt);
            BattleArt.Part[] pose = _art.Enemy(enemy);
            Color color = enemy.phase == BossState.Staggered ? Color.Lerp(Color.white, ArcadeCanvas.Cyan, .38f) : Color.white;
            for (int i = 0; i < pose.Length; i++)
            {
                if (i == figure.Parts.Count)
                    figure.Parts.Add(_ui.Texture(figure.Root, "Lớp sprite", null, 0, 0, 1, 1, Color.white));
                RawImage child = figure.Parts[i];
                pose[i].Image.Draw(child);
                child.color = color;
                Rect box = pose[i].Box;
                child.rectTransform.anchoredPosition = new Vector2(box.x * size, -box.y * size);
                child.rectTransform.sizeDelta = box.size * size;
            }
            for (int i = pose.Length; i < figure.Parts.Count; i++) figure.Parts[i].enabled = false;
        }

        private void DrawProjectiles(IReadOnlyList<ProjectileSnapshot> projectiles)
        {
            int visible = 0;
            foreach (ProjectileSnapshot shot in projectiles)
            {
                RawImage image = Slot(_shots, visible++, _projectiles, "Đạn");
                float angle = shot.kind == ProjectileKind.RobotBolt ? 0 : Mathf.Atan2(shot.velocity.y, shot.velocity.x) * Mathf.Rad2Deg;
                float size = shot.hostile ? shot.radius * 2.35f * _scale : 35;
                image.color = shot.piercing ? new Color(.84f, .77f, 1) : Color.white;
                Draw(image, _art.Projectile(shot), shot.position, size, angle);
                if (shot.kind == ProjectileKind.Laser)
                    image.rectTransform.sizeDelta = new Vector2(size * 1.3f, size * .65f);
            }
            HideAfter(_shots, visible);
        }

        private void DrawLoot(IReadOnlyList<LootSnapshot> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                LootSnapshot item = items[i];
                RawImage image = Slot(_loot, i, _items, "Vật phẩm");
                bool missile = item.kind == ItemKind.Missile;
                Draw(image, _art.Pickup(item.kind), item.position, missile ? 46 : 50, missile ? 35 : 0);
            }
            HideAfter(_loot, items.Count);
        }

        private void DrawLaser(EnemySnapshot boss)
        {
            bool beam = boss?.HasActiveLaser == true;
            bool warning = boss != null && boss.warning > 0;
            _laser.gameObject.SetActive(beam || warning);
            _laserRings.gameObject.SetActive(beam);
            if (!beam && !warning) return;

            const float length = 720;
            float angle = beam ? boss.laserAngle : -.64f;
            V2 center = boss.position + new V2(Mathf.Sin(angle), -Mathf.Cos(angle)) * 4.45f;
            Quaternion rotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg - 90);
            (beam ? _art.Laser : _art.LaserWarning).Draw(_laser);
            Place(_laser.rectTransform, center, length, beam ? 39 : 22);
            _laser.rectTransform.localRotation = rotation;
            _laser.color = beam ? Color.white : new Color(1, .23f, .20f, .3f + .22f * Mathf.Abs(Mathf.Sin(boss.warning * 22)));
            if (!beam) return;

            Place(_laserRings.rectTransform, center, length, 68);
            _laserRings.rectTransform.localRotation = rotation;
            _laserRings.color = new Color(1, 1, 1, .52f + .14f * Mathf.Abs(Mathf.Sin(boss.laserRemaining * 16)));
        }

        public void OnCue(GameCue cue, V2 position)
        {
            switch (cue)
            {
                case GameCue.ShipExplosion: Effect(_art.Explosion, position, 108, .52f, grows: true); break;
                case GameCue.BossDefeat: Effect(_art.Explosion, position, 220, .58f, grows: true); break;
                case GameCue.MissileLaunch:
                    Effect(_missile, position, 55, BattleArt.MissileFlightTime, new V2(0, 3.1f), angle: 90);
                    break;
                case GameCue.MissileExplosion:
                    Effect(_art.Explosion, position, 290, .44f, delay: BattleArt.MissileFlightTime, flash: true, grows: true);
                    break;
                case GameCue.EggCrack: Effect(_art.Shell, position, 25, .26f, new V2(.22f, -.26f), angle: 24); break;
                case GameCue.EggSplat:
                    Effect(_art.EggBreak, position, 50, .29f, grows: true);
                    Effect(_art.Shell, position, 20, .22f, new V2(-.24f, -.20f), angle: -20);
                    break;
                case GameCue.MotherPhase: Effect(_motherRings, position, 234, .45f, grows: true); break;
            }
        }

        private void Effect(BattleArt.Frame[] frames, V2 position, float size, float duration, V2 travel = default,
            float angle = 0, float delay = 0, bool flash = false, bool grows = false)
        {
            if (_activeEffects.Count >= 64) return;
            RawImage image = _effectPool.Count == 0 ? MakeImage(_effects, "Sprite hiệu ứng") : _effectPool.Pop();
            image.gameObject.SetActive(false);
            image.rectTransform.SetAsLastSibling();
            _activeEffects.Add(new Transient { Image = image, Frames = frames, Position = position, Travel = travel,
                Age = -delay, Size = size, Duration = duration, Angle = angle, Flash = flash, Grows = grows });
        }

        private void DrawEffects(float dt)
        {
            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                Transient effect = _activeEffects[i];
                effect.Age += dt;
                if (effect.Age >= effect.Duration)
                {
                    effect.Image.gameObject.SetActive(false);
                    _effectPool.Push(effect.Image);
                    _activeEffects.RemoveAt(i);
                    continue;
                }
                _activeEffects[i] = effect;
                if (effect.Age < 0) continue;
                if (!effect.Image.gameObject.activeSelf)
                {
                    effect.Image.gameObject.SetActive(true);
                    if (effect.Flash) _flashRemaining = .27f;
                }
                float progress = effect.Age / effect.Duration;
                BattleArt.Frame frame = effect.Frames[Mathf.Min(effect.Frames.Length - 1, (int)(progress * effect.Frames.Length))];
                effect.Image.color = new Color(1, 1, 1, Mathf.Clamp01((1 - progress) * 2.6f));
                float scale = effect.Grows ? Mathf.Lerp(.42f, 1, Mathf.Clamp01(progress * 1.75f)) : 1;
                Draw(effect.Image, frame, effect.Position + effect.Travel * progress, effect.Size * scale, effect.Angle);
            }
        }

        private RawImage MakeImage(RectTransform layer, string name)
        {
            RawImage image = _ui.Texture(layer, name, null, 0, 0, 1, 1, Color.white);
            image.rectTransform.pivot = new Vector2(.5f, .5f);
            return image;
        }

        private RawImage Slot(List<RawImage> images, int index, RectTransform layer, string name)
        {
            if (index == images.Count) images.Add(MakeImage(layer, name));
            RawImage image = images[index];
            image.gameObject.SetActive(true);
            return image;
        }

        private static void HideAfter(List<RawImage> images, int count)
        {
            for (int i = count; i < images.Count; i++) images[i].gameObject.SetActive(false);
        }

        private void Draw(RawImage image, BattleArt.Frame frame, V2 position, float size, float angle)
        {
            frame.Draw(image);
            float width = frame.Aspect >= 1 ? size : size * frame.Aspect;
            float height = frame.Aspect >= 1 ? size / frame.Aspect : size;
            Place(image.rectTransform, position, width, height);
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        private void Place(RectTransform rect, V2 position, float width, float height)
        {
            rect.anchoredPosition = new Vector2(_width / 2 + position.x * _scale, -_height / 2 + position.y * _scale);
            rect.sizeDelta = new Vector2(width, height);
        }

    }
}
