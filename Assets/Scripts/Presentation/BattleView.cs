using System;
using CI.Core.Domain;
using CI.Core.Session;
using CI.Core.Shared;
using UnityEngine;
using UnityEngine.UI;
using PlayMode = CI.Core.Shared.PlayMode;

namespace CI.Presentation
{
    internal sealed class BattleView : IDisposable
    {
        private const float ArenaX = 208, ArenaY = 112, ArenaWidth = 1504, ArenaHeight = 846, Scale = 94;
        private const float BossBarWidth = 152, BossBarHeight = 9;
        private readonly ArcadeCanvas _ui;
        private readonly Balance _balance;
        private readonly IGameEventBus _events;
        private readonly BattleSceneArt _visuals;
        private readonly Text _hp, _lives, _score, _combo, _stageTitle, _stage, _wave, _clock, _weapon, _missiles;
        private readonly Text _status, _banner, _points;
        private readonly Text _bossName, _bossPhase, _bossHealth;
        private readonly Image _hpFill, _bossFill;
        private readonly RectTransform _bossHud, _footer;
        private float _bannerTimer, _pointsTimer, _hudTimer;
        private V2 _pointsAt;

        public BattleView(ArcadeCanvas ui, Balance balance, IGameEventBus events, BattleArt art, Action pause)
        {
            _ui = ui; _balance = balance; _events = events;
            var scene = ArcadeCanvas.Rect("Sân chơi", ui.Screen, 0, 0, 1920, 1080);
            ui.DrawBackdrop(scene, .29f);
            var space = ui.Card(scene, "Đấu trường 16 × 9", ArenaX, ArenaY, ArenaWidth, ArenaHeight,
                new Color(.018f, .034f, .08f, .82f));
            space.gameObject.AddComponent<RectMask2D>();
            ui.Texture(space, "Không gian", ui.Space, 0, 0, ArenaWidth, ArenaHeight, new Color(1, 1, 1, .54f));
            _visuals = new BattleSceneArt(ui, balance, art, space, ArenaWidth, ArenaHeight, Scale);
            _points = ui.Text(scene, "", 0, 0, 205, 45, 30, ArcadeCanvas.Success, true, TextAnchor.MiddleCenter, true);
            _bossHud = ui.Card(scene, "Thông tin boss", ArenaX + ArenaWidth + 16, ArenaY, BossBarWidth + 24, 140,
                ArcadeCanvas.Night, ArcadeCanvas.Error);
            _bossName = ui.Text(_bossHud, "", 12, 10, BossBarWidth, 55, 22, ArcadeCanvas.Ink, true, wrap: true);
            _bossPhase = ui.Text(_bossHud, "", 12, 65, BossBarWidth, 23, 18, ArcadeCanvas.Muted);
            _bossHealth = ui.Text(_bossHud, "", 12, 91, BossBarWidth, 23, 19, ArcadeCanvas.Ink, true, numeric: true);
            ui.Box(_bossHud, "Rãnh HP Boss", 12, 119, BossBarWidth, BossBarHeight, ArcadeCanvas.Border);
            _bossFill = ui.Box(_bossHud, "HP Boss", 12, 119, BossBarWidth, BossBarHeight, ArcadeCanvas.Error);
            _bossHud.gameObject.SetActive(false);
            var top = ui.Card(scene, "HUD", 32, 23, 1856, 76, ArcadeCanvas.Night, ArcadeCanvas.Cyan);
            ui.Text(top, "HP TÀU", 22, 2, 140, 24, 18, ArcadeCanvas.Muted);
            _hp = ui.Text(top, "", 22, 27, 165, 28, 25, ArcadeCanvas.Ink, true, numeric: true);
            ui.Box(top, "Rãnh HP", 22, 60, 170, 7, ArcadeCanvas.Border);
            _hpFill = ui.Box(top, "HP", 22, 60, 170, 7, ArcadeCanvas.Success);
            _lives = Label(top, "MẠNG", 218, 104);
            _score = Label(top, "ĐIỂM", 345, 208);
            _score.resizeTextForBestFit = true;
            _score.resizeTextMinSize = 14;
            _score.resizeTextMaxSize = 24;
            _combo = Label(top, "COMBO", 572, 100);
            ui.Box(top, "Phân cách", 682, 13, 1, 49, ArcadeCanvas.Border);
            _stageTitle = ui.Text(top, "MÀN", 705, 3, 153, 24, 18, ArcadeCanvas.Muted);
            _stage = ui.Text(top, "", 705, 28, 153, 35, 24, ArcadeCanvas.Ink, true, numeric: true);
            _wave = Label(top, "ĐỢT", 873, 118);
            _clock = Label(top, "THỜI GIAN", 1010, 161);
            ui.Box(top, "Phân cách", 1181, 13, 1, 49, ArcadeCanvas.Border);
            _weapon = Label(top, "VŨ KHÍ", 1205, 205);
            _missiles = Label(top, "TÊN LỬA", 1448, 146);
            ui.Button(top, "Ⅱ  Tạm dừng", 1655, 10, 180, 54, pause, size: 23);
            _footer = ui.Card(scene, "Thông báo và hiệu ứng", 32, 976, 1856, 74, ArcadeCanvas.Night);
            _banner = ui.Text(_footer, "", 22, 4, 1070, 65, 26, ArcadeCanvas.Amber, true);
            _status = ui.Text(_footer, "", 1120, 4, 710, 65, 22, ArcadeCanvas.Cyan, true, TextAnchor.MiddleRight);
            _footer.gameObject.SetActive(false);
            _events.Published += OnEvent;
        }

        private Text Label(RectTransform root, string title, int x, int width)
        {
            _ui.Text(root, title, x, 3, width, 24, 18, ArcadeCanvas.Muted);
            return _ui.Text(root, "", x, 28, width, 35, 24, ArcadeCanvas.Ink, true, numeric: true);
        }
        public void Show(GameSession game, float dt)
        {
            EnemySnapshot boss = _visuals.Show(game, dt);
            _bossHud.gameObject.SetActive(boss != null);
            _bannerTimer = Mathf.Max(0, _bannerTimer - dt);
            _pointsTimer = Mathf.Max(0, _pointsTimer - dt);
            _banner.enabled = _bannerTimer > 0;
            _footer.gameObject.SetActive(_banner.enabled || game.Ship.shield > 0 || game.Ship.rapid > 0 || game.Ship.piercing > 0);
            _points.enabled = _pointsTimer > 0;
            _points.rectTransform.anchoredPosition = new Vector2(
                ArenaX + ArenaWidth / 2 + _pointsAt.x * Scale - 102,
                -ArenaY - ArenaHeight / 2 + _pointsAt.y * Scale + (1 - _pointsTimer) * 60);
            _hudTimer -= dt;
            if (_hudTimer > 0) return;
            _hudTimer = .045f;
            _hp.text = $"{game.Ship.hp} / {_balance.maxHp}";
            float ratio = (float)game.Ship.hp / _balance.maxHp;
            _hpFill.rectTransform.sizeDelta = new Vector2(170 * ratio, 7);
            _hpFill.color = ratio > .5f ? ArcadeCanvas.Success : ratio > .25f ? ArcadeCanvas.Amber : ArcadeCanvas.Error;
            _lives.text = $"{game.Ship.lives} / {(game.Mode == PlayMode.BossRush ? 1 : _balance.lives)}";
            _score.text = game.Score.ToString("N0");
            _combo.text = "×" + game.Combo;
            _stageTitle.text = game.Mode == PlayMode.Campaign ? "MÀN" : "CHẾ ĐỘ";
            _stage.text = game.Mode == PlayMode.Campaign ? $"L{game.LevelId}" :
                game.Mode == PlayMode.Endless ? "Endless" : "Boss Rush";
            _wave.text = game.Mode == PlayMode.BossRush ? $"{game.Wave} / 2" : game.Wave.ToString();
            _clock.text = TimeText(game.Elapsed);
            _weapon.text = $"{game.Ship.weapon} {game.Ship.level}/5";
            _missiles.text = $"{game.Ship.missiles} / 5";
            _status.text = (game.Ship.shield > 0 ? $"Khiên {game.Ship.shield:0.0}s   " : "") +
                (game.Ship.rapid > 0 ? $"Bắn nhanh {game.Ship.rapid:0.0}s   " : "") +
                (game.Ship.piercing > 0 ? $"Đạn xuyên {game.Ship.piercing:0.0}s" : "");
            if (boss == null) return;
            EnemyDefinition bossInfo = _balance.Enemy(boss.kind);
            _bossName.text = bossInfo.name;
            _bossPhase.text = boss.phase switch
            {
                BossState.Staggered => $"Choáng · {boss.stagger:0.0}s",
                BossState.Entering => "Đang xuất hiện",
                BossState.Enraged => "Pha 3 · Nổi điên",
                BossState.Phase2 => "Pha 2",
                _ => "Pha 1"
            };
            _bossPhase.color = boss.phase == BossState.Enraged ? ArcadeCanvas.Error : ArcadeCanvas.Muted;
            _bossHealth.text = $"{boss.hp} / {bossInfo.hp}";
            _bossFill.rectTransform.sizeDelta = new Vector2(BossBarWidth * Mathf.Clamp01((float)boss.hp / bossInfo.hp), BossBarHeight);
        }
        public static string TimeText(float seconds)
        {
            int tenths = Mathf.FloorToInt(seconds * 10);
            return $"{tenths / 600:00}:{tenths / 10 % 60:00}.{tenths % 10}";
        }
        private void OnEvent(GameEvent value)
        {
            if (value.Kind == GameEventKind.Damage) _visuals.OnShipDamaged();
            _visuals.OnCue(value.Cue, value.Position);
            if (value.Kind == GameEventKind.EnemyKilled)
            {
                _points.text = value.Text; _pointsAt = value.Position; _pointsTimer = .75f;
                return;
            }
            if (string.IsNullOrEmpty(value.Text)) return;
            if (value.Kind == GameEventKind.Item && _bannerTimer > .7f && _banner.text.StartsWith("Nâng cấp")) return;
            _banner.text = value.Text.ToUpperInvariant();
            _banner.color = value.Kind == GameEventKind.BossWarning ? ArcadeCanvas.Error :
                value.Kind == GameEventKind.Item || value.Kind == GameEventKind.Upgrade ? ArcadeCanvas.Success : ArcadeCanvas.Amber;
            _bannerTimer = 1.65f;
        }
        public void Dispose() => _events.Published -= OnEvent;
    }
}
