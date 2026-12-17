using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CI.Core.Domain;
using CI.Core.Shared;
using CI.Infrastructure;
using UnityEngine;
using UnityEngine.UI;
using PlayMode = CI.Core.Shared.PlayMode;

namespace CI.Presentation
{
    public sealed partial class GameBootstrap
    {
        private void HomePanel()
        {
            _ui.DrawBackdrop(_pageRoot, .94f, Resources.Load<Texture2D>("Art/MenuStarfield"));
            DrawMenuLogo(_pageRoot, 30, 332, 960, 156);

            const int actionsWidth = 1172, buttonHeight = 80;
            const int gap = 24, halfWidth = (actionsWidth - gap) / 2;
            const int rightX = halfWidth + gap;
            RectTransform menu = ArcadeCanvas.Rect("Menu chính", _pageRoot, (1920 - actionsWidth) / 2, 446, actionsWidth, 400);
            Button play = _ui.Button(menu, "Chơi mới", 0, 0, actionsWidth, 94, () => Show(ScreenId.Modes), true, size: 34, playIcon: true);
            _ui.Button(menu, "Tải trận", 0, 116, halfWidth, buttonHeight, () => OpenLoad(ScreenId.Main));
            _ui.Button(menu, "Bảng xếp hạng", rightX, 116, halfWidth, buttonHeight, () => OpenScores(ScreenId.Main, PlayMode.Campaign));
            _ui.Button(menu, "Cài đặt", 0, 218, halfWidth, buttonHeight, () => OpenSettings(ScreenId.Main));
            _ui.Button(menu, "Hướng dẫn", rightX, 218, halfWidth, buttonHeight, () => Show(ScreenId.Help));
            _ui.Button(menu, "Thoát game", 0, 320, actionsWidth, buttonHeight, ConfirmQuit, accent: ArcadeCanvas.HudAlert);
            _ui.Focus(play);
        }

        private void DrawMenuLogo(RectTransform parent, float top, float maxHeight, float maxWidth, int fallbackSize)
        {
            Texture2D logo = Resources.Load<Texture2D>("Art/MenuTitleLogo");
            if (logo == null)
            {
                _ui.Text(parent, "BẮN GÀ", 90, top, 1740, maxHeight, fallbackSize,
                    ArcadeCanvas.Ink, true, TextAnchor.MiddleCenter);
                return;
            }
            const float stretch = 1.10f;
            float aspect = logo.width / (float)logo.height * stretch;
            float width = Mathf.Min(maxWidth, maxHeight * aspect);
            float height = width / aspect;
            _ui.Texture(parent, "Logo Bắn Gà", logo, (1920 - width) / 2,
                top + (maxHeight - height) / 2, width, height, Color.white);
        }

        private void StandardPage(string title, string description, Action back)
        {
            if (_battle == null) _ui.DrawBackdrop(_pageRoot, .38f);
            var header = _ui.MenuCard(_pageRoot, title, 75, 52, 1770, 152);
            _ui.Text(header, title.ToUpperInvariant(), 32, 19, 1600, 65, 58, ArcadeCanvas.Ink, true);
            _ui.Text(header, description, 35, 91, 1450, 38, 27, ArcadeCanvas.Muted);
            _ui.Button(header, "← Quay lại", 1518, 31, 212, 61, back, enabled: !_busy, size: 23);
        }
        private void ModePanel()
        {
            StandardPage("Chọn chế độ", "Chọn cách bạn muốn tham gia trận đấu.", () => Show(ScreenId.Main));
            string[] info =
            {
                "Chinh phục sáu màn với cơ chế riêng.\nHạ Gà Mẹ Khổng Lồ và Gà Trống Robot.",
                "Sống sót qua những đợt quái tăng dần.\nBoss xuất hiện mỗi 10 đợt.",
                "Đối đầu liên tiếp hai Boss.\nMột mạng duy nhất và tính thời gian."
            };
            string[] type = { "6 MÀN", "SINH TỒN", "2 BOSS" };
            Button selection = null;
            for (int i = 0; i < ModeLabels.Length; i++)
            {
                PlayMode current = (PlayMode)i;
                bool selected = _selectedMode == current;
                Color accent = i == 0 ? ArcadeCanvas.HudCyan : i == 1 ? ArcadeCanvas.HudGold : ArcadeCanvas.HudAlert;
                RectTransform card = _ui.MenuCard(_pageRoot, ModeLabels[i], 75 + 599 * i, 248, 572, 488,
                    selected ? ArcadeCanvas.HudSurface : ArcadeCanvas.HudFace, selected ? ArcadeCanvas.HudCyan : ArcadeCanvas.HudViolet,
                    NeonHudShape.Choice, selected);
                _ui.Text(card, type[i], 34, 45, 503, 53, 27, accent, true);
                _ui.Text(card, ModeLabels[i], 34, 114, 503, 81, 59, ArcadeCanvas.Ink, true);
                _ui.Text(card, info[i], 36, 221, 500, 99, 25, ArcadeCanvas.Muted, wrap: true);
                Button control = _ui.Button(card, selected ? "Đã chọn" : "Chọn " + ModeLabels[i], 35, 370, 502, 71,
                    () => SelectMode(current), selected, !_busy, accent);
                if (selected) selection = control;
            }
            LoadStatus(_pageRoot, 75, 781, 1453);
            bool campaign = _selectedMode == PlayMode.Campaign;
            Button go = _ui.Button(_pageRoot, campaign ? "Chọn màn →" : "Bắt đầu →",
                1553, 781, 292, 78, campaign ? (Action)(() => Show(ScreenId.Levels)) : BeginSelected,
                true, !_busy && _config != null);
            _ui.Focus(go.interactable ? go : selection);
        }
        private void LoadStatus(RectTransform parent, int x, int y, int width)
        {
            if (!_busy && _config != null) return;
            Color color = _busy ? ArcadeCanvas.HudGold : ArcadeCanvas.HudAlert;
            RectTransform bar = _ui.MenuCard(parent, "Nạp cấu hình", x, y, width, 78, accent: color);
            string text = _busy ? "Đang nạp cấu hình…" : "Không tải được cấu hình. " + _configError;
            _ui.Text(bar, text, 20, 0, width - 195, 78, 24, color, wrap: true);
            if (!_busy)
                _ui.Button(bar, "Thử lại", width - 155, 13, 129, 52,
                    () => { ReloadConfig(); Show(_page); }, size: 22);
        }
        private void LevelPanel()
        {
            StandardPage("Chọn màn Chiến dịch", "L1–L6 · Mỗi màn có độ khó và đàn gà riêng.", () => Show(ScreenId.Modes));
            LoadStatus(_pageRoot, 75, 846, 1450);
            if (_config == null) return;
            LevelDefinition detail = _config.Levels[_selectedLevel - 1];
            Button selected = null;
            for (int i = 0; i < _config.Levels.Length; i++)
            {
                LevelDefinition level = _config.Levels[i];
                int x = 75 + (i % 2) * 524, y = 241 + (i / 2) * 190;
                bool active = level.id == _selectedLevel;
                RectTransform card = _ui.MenuCard(_pageRoot, level.name, x, y, 505, 166,
                    active ? ArcadeCanvas.HudSurface : ArcadeCanvas.HudFace, active ? ArcadeCanvas.HudCyan : ArcadeCanvas.HudViolet,
                    NeonHudShape.Choice, active);
                _ui.Text(card, $"L{level.id}   ·   ĐỘ KHÓ {level.difficulty}/9", 22, 12, 452, 34, 21,
                    level.id == 4 || level.id == 6 ? ArcadeCanvas.Amber : ArcadeCanvas.Cyan, true);
                Button button = _ui.Button(card, level.name, 21, 56, 463, 77,
                    () => { _selectedLevel = level.id; Show(ScreenId.Levels); }, active, !_busy, size: 26);
                if (active) selected = button;
            }
            RectTransform info = _ui.MenuCard(_pageRoot, detail.name, 1160, 241, 685, 546);
            _ui.Text(info, "L" + detail.id, 30, 39, 625, 92, 80, ArcadeCanvas.Cyan, true);
            _ui.Text(info, detail.name, 32, 142, 622, 68, 42, ArcadeCanvas.Ink, true);
            _ui.Text(info, detail.description, 34, 224, 615, 99, 27, ArcadeCanvas.Muted, wrap: true);
            _ui.Text(info, $"{detail.waves.Length} đợt  ·  Độ khó {detail.difficulty}/9", 34, 346, 615, 52, 27, ArcadeCanvas.Amber);
            _ui.Button(_pageRoot, "Bắt đầu màn này", 1550, 846, 295, 78, BeginSelected, true, !_busy, size: 25);
            _ui.Focus(selected);
        }
        private void PausePanel()
        {
            RectTransform modal = _ui.MenuCard(_pageRoot, "Tạm dừng", 628, 199, 664, 668);
            _ui.Text(modal, "TẠM DỪNG", 35, 41, 594, 70, 64, ArcadeCanvas.Ink, true, TextAnchor.MiddleCenter);
            _ui.Text(modal, ModeLabels[(int)_session.Mode] + "   ·   Đợt " + _session.Wave, 34, 118, 596, 48, 25,
                ArcadeCanvas.Muted, anchor: TextAnchor.MiddleCenter);
            Button first = _ui.Button(modal, "Tiếp tục  ·  " + KeyName(_settings.keys[6]), 43, 207, 578, 73, Resume, true);
            _ui.Button(modal, "Lưu trận", 43, 298, 578, 69, () => Show(ScreenId.Save));
            _ui.Button(modal, "Tải trận", 43, 383, 578, 69, () => OpenLoad(ScreenId.Pause));
            _ui.Button(modal, "Cài đặt", 43, 468, 578, 69, () => OpenSettings(ScreenId.Pause));
            _ui.Button(modal, "Về menu", 43, 553, 578, 69,
                () => ConfirmLeave("Về menu", ReturnHome), accent: ArcadeCanvas.HudAlert);
            _ui.Focus(first);
        }

        private void ConfirmLeave(string exitLabel, Action leave)
        {
            _afterSave = null;
            if (!_session.HasUnsavedProgress)
            {
                Confirm("Thoát trận?", "Bạn có muốn rời trận đang chơi?", exitLabel, ScreenId.Pause, leave);
                return;
            }

            var current = FindMatchSlot(_saves.ReadSlots());
            string body = current == null
                ? "Trận có tiến độ chưa lưu. Bạn có muốn chọn ô lưu trước khi thoát?"
                : $"Trận có tiến độ chưa lưu. Bạn có muốn cập nhật vào ô {current.Number:00} trước khi thoát?";
            Confirm("Lưu trước khi thoát?", body, current == null ? "Chọn ô lưu" : "Có, lưu rồi thoát",
                ScreenId.Pause, () =>
                {
                    _afterSave = leave;
                    if (current == null) Show(ScreenId.Save);
                    else StartCoroutine(SaveSlot(current.Number, updateExisting: true));
                }, "Không lưu", leave);
        }

        private FileSaveStorage.SlotInfo FindMatchSlot(IReadOnlyList<FileSaveStorage.SlotInfo> slots)
        {
            string matchId = _session?.MatchId;
            return string.IsNullOrEmpty(matchId) ? null : slots.FirstOrDefault(item => item.Snapshot?.matchId == matchId);
        }

        private void CloseSave()
        {
            _afterSave = null;
            Show(ScreenId.Pause);
        }

        private void SlotPanel(bool saving)
        {
            ScreenId back = saving ? ScreenId.Pause : _loadBack;
            var slots = _saves.ReadSlots();
            var current = saving ? FindMatchSlot(slots) : null;
            StandardPage(saving ? "Lưu trận" : "Tải trận",
                !saving ? "Khôi phục tàu, màn, đợt quái và toàn bộ trạng thái trận." :
                current != null ? $"Trận này đã lưu ở ô {current.Number:00}. Lưu tiếp sẽ cập nhật ô đó." :
                    "Chọn một ô cho trận này. Những lần lưu tiếp sẽ cập nhật cùng ô.",
                saving ? (Action)CloseSave : () => Show(back));
            Button first = null;
            foreach (var item in slots)
            {
                int slot = item.Number;
                GameSnapshot snapshot = item.Snapshot;
                string broken = item.Problem;
                bool exists = snapshot != null || broken != null;
                bool sameMatch = current?.Number == slot;
                Color accent = broken != null ? ArcadeCanvas.HudAlert : snapshot != null ? ArcadeCanvas.HudCyan : ArcadeCanvas.HudMuted;
                RectTransform card = _ui.MenuCard(_pageRoot, "Ô lưu " + slot, 75 + (slot - 1) * 600, 267, 570, 520,
                    sameMatch ? ArcadeCanvas.HudSurface : ArcadeCanvas.HudFace, accent, NeonHudShape.Choice, sameMatch);
                _ui.Text(card, $"Ô LƯU {slot:00}", 29, 25, 512, 74, 45, ArcadeCanvas.Ink, true);
                _ui.Text(card, sameMatch ? "✓  Trận đang chơi" : snapshot != null ? "✓  Có dữ liệu" :
                    broken != null ? "Tệp hỏng hoặc thiếu" : "Ô trống",
                    29, 109, 512, 43, 26, accent, true);
                string info = snapshot != null ? DescribeSnapshot(snapshot) :
                    broken != null ? broken : "Chưa có trận nào trong ô lưu này.";
                _ui.Text(card, info, 29, 178, 512, 190, 25, ArcadeCanvas.Muted, wrap: true);
                Action select = saving ? (Action)(() =>
                {
                    if (exists && !sameMatch) Confirm("Ghi đè ô lưu?", $"Dữ liệu cũ ở ô {slot:00} sẽ được thay bằng trận hiện tại.",
                        "Ghi đè", ScreenId.Save, () => StartCoroutine(SaveSlot(slot)));
                    else StartCoroutine(SaveSlot(slot, updateExisting: sameMatch));
                }) : () =>
                {
                    if (_loadBack == ScreenId.Pause)
                        Confirm("Tải trận khác?", "Trận đang tạm dừng sẽ được thay bằng trận đã lưu.",
                            "Tải trận", ScreenId.Load, () => StartCoroutine(LoadSlot(slot)));
                    else StartCoroutine(LoadSlot(slot));
                };
                bool enabled = !_busy && (saving ? current == null || sameMatch : snapshot != null);
                string action = !saving ? "Tải trận này" : sameMatch ? "Cập nhật ô này" :
                    current != null ? "Trận đã có ô lưu" : exists ? "Lưu và ghi đè" : "Lưu vào ô này";
                Button button = _ui.Button(card, action, 29, 408, 512, 72, select,
                    saving ? current == null || sameMatch : snapshot != null, enabled, size: 26);
                if (first == null && enabled) first = button;
            }
            _ui.Focus(first);
        }
        private static string DescribeSnapshot(GameSnapshot value)
        {
            string time = DateTimeOffset.TryParse(value.savedAt, out DateTimeOffset timestamp)
                ? timestamp.LocalDateTime.ToString("dd/MM/yyyy HH:mm") : "Không có giờ lưu";
            return ModeLabels[(int)value.mode] + (value.mode == PlayMode.Campaign ? $" · L{value.levelId}" : "") +
                $" · Đợt {value.wave}\nHP {value.ship.hp}/100   ·   {value.ship.lives} mạng" +
                $"\n{value.score:N0} điểm   ·   {value.ship.weapon} cấp {value.ship.level}\n{time}";
        }
        private IEnumerator SaveSlot(int slot, bool updateExisting = false)
        {
            if (_busy) yield break;
            _busy = true;
            SetNotice("Đang lưu trận…", ArcadeCanvas.Amber);
            Show(ScreenId.Save, true);
            yield return null;
            bool saved = false;
            try
            {
                GameSnapshot snapshot = _session.Capture(DateTimeOffset.Now.ToString("o"));
                if (updateExisting) _saves.Update(slot, snapshot);
                else _saves.Write(slot, snapshot);
                _session.MarkSaved();
                saved = true;
                SetNotice($"Đã lưu trận vào ô {slot:00}.", ArcadeCanvas.Success);
            }
            catch (GameException ex)
            { SetNotice(ex.Message, ArcadeCanvas.Error); }
            catch (Exception ex) when (IsFileProblem(ex))
            { SetNotice("Không lưu được. Kiểm tra dung lượng và quyền ghi trên máy.", ArcadeCanvas.Error); }
            _busy = false;
            if (saved && _afterSave != null)
            {
                Action finish = _afterSave;
                _afterSave = null;
                finish();
                yield break;
            }
            Show(ScreenId.Save, true);
        }
        private IEnumerator LoadSlot(int slot)
        {
            if (_busy) yield break;
            _busy = true;
            SetNotice("Đang tải trận…", ArcadeCanvas.Amber);
            Show(ScreenId.Load, true);
            yield return null;
            try
            {
                if (_config == null) ReloadConfig();
                GameSnapshot state = _saves.Read(slot);
                if (state == null) throw new SaveCorruptedException("Ô lưu này hiện đang trống.");
                if (_config == null) throw new InvalidLevelDataException(_configError);
                OpenSession(state);
            }
            catch (Exception ex) when (IsFileProblem(ex))
            {
                SetNotice(ex.Message, ArcadeCanvas.Error);
                Show(ScreenId.Load, true);
            }
            _busy = false;
            if (_page == ScreenId.Load) Show(ScreenId.Load, true);
        }

        private void OpenSettings(ScreenId back)
        {
            _settingsBack = back;
            _draft = new PlayerSettingsData
            {
                music = _settings.music, effects = _settings.effects, muteMusic = _settings.muteMusic,
                muteEffects = _settings.muteEffects, keys = (KeyCode[])_settings.keys.Clone()
            };
            Show(ScreenId.Settings);
        }
        private void SettingsPanel()
        {
            StandardPage("Cài đặt", "Âm lượng và bật/tắt âm thanh.", () => CloseSettings(false));
            RectTransform audio = _ui.MenuCard(_pageRoot, "Âm thanh", 595, 246, 730, 515);
            _ui.Text(audio, "ÂM THANH", 36, 26, 646, 76, 42, ArcadeCanvas.Ink, true);
            Button musicToggle = AudioRow(audio, "Nhạc nền (BGM)", 142, true);
            AudioRow(audio, "Hiệu ứng (SFX)", 319, false);
            _ui.Button(_pageRoot, "Mặc định âm thanh", 595, 801, 340, 74, () =>
            {
                _draft = new PlayerSettingsData { keys = _draft.keys };
                _audio.Apply(_draft);
                Show(ScreenId.Settings);
            });
            _ui.Button(_pageRoot, "Lưu thay đổi", 985, 801, 340, 74, () => CloseSettings(true), true);
            _ui.Focus(musicToggle);
        }
        private Button AudioRow(RectTransform parent, string label, int y, bool music)
        {
            _ui.Text(parent, label, 37, y, 430, 49, 30, ArcadeCanvas.Ink, true);
            float initial = music ? _draft.music : _draft.effects;
            bool muted = music ? _draft.muteMusic : _draft.muteEffects;
            Text readout = _ui.Text(parent, $"{initial:P0}", 520, y + 66, 145, 44, 28,
                ArcadeCanvas.Cyan, true, TextAnchor.MiddleRight, true);
            _ui.Slider(parent, initial, 35, y + 66, 480, value =>
            {
                if (music) _draft.music = value; else _draft.effects = value;
                readout.text = $"{value:P0}";
                _audio.Apply(_draft);
            });
            return _ui.Button(parent, muted ? "Đang tắt" : "Đang bật", 500, y, 164, 49, () =>
            {
                if (music) _draft.muteMusic = !_draft.muteMusic; else _draft.muteEffects = !_draft.muteEffects;
                _audio.Apply(_draft);
                Show(ScreenId.Settings);
            }, size: 22);
        }
        private void CloseSettings(bool save)
        {
            if (save)
            {
                try
                {
                    _preferences.Store(_draft);
                    _settings = _draft;
                    _keyboard.Settings = _settings;
                }
                catch (Exception ex) when (IsFileProblem(ex))
                {
                    SetNotice("Không ghi được thiết lập. Thử lưu lại hoặc quay về.", ArcadeCanvas.Error);
                    Show(ScreenId.Settings, true);
                    return;
                }
            }
            _audio.Apply(_settings);
            if (save) SetNotice("Đã lưu cài đặt.", ArcadeCanvas.Success);
            Show(_settingsBack, save);
        }
        private void HelpPanel()
        {
            StandardPage("Hướng dẫn", "Cách điều khiển, mục tiêu và vật phẩm.", () => Show(ScreenId.Main));
            RectTransform left = _ui.MenuCard(_pageRoot, "Điều khiển", 75, 246, 750, 669);
            _ui.Text(left, "CÁCH ĐIỀU KHIỂN", 33, 28, 681, 66, 40, ArcadeCanvas.Ink, true);
            _ui.Text(left, "Di chuyển", 37, 106, 340, 39, 29, ArcadeCanvas.Ink, true);
            _ui.Text(left, "Giữ phím theo hướng muốn bay. Giữ hai hướng để bay chéo.", 37, 151, 318, 77, 22,
                ArcadeCanvas.Muted, wrap: true);
            HelpKey(left, _settings.keys[0], 493, 104, 98);
            HelpKey(left, _settings.keys[2], 383, 159, 98);
            HelpKey(left, _settings.keys[1], 493, 159, 98);
            HelpKey(left, _settings.keys[3], 603, 159, 98);
            var alternateKeys = new List<string>(4);
            for (int i = 0; i < 4; i++)
            {
                KeyCode alternate = UnityKeyboard.AlternateDirection(_settings.keys, i);
                if (alternate != KeyCode.None) alternateKeys.Add(KeyName(alternate));
            }
            if (alternateKeys.Count > 0)
                _ui.Text(left, "Phím mũi tên dùng thêm · " + string.Join("   ", alternateKeys),
                    37, 229, 666, 36, 21, ArcadeCanvas.Muted);
            _ui.Box(left, "Phân cách", 37, 279, 664, 1, ArcadeCanvas.Border);
            HelpAction(left, "Bắn", "Giữ phím để bắn liên tục.", _settings.keys[4], 305);
            HelpAction(left, "Tên lửa", "Nhấn một lần để phóng khi còn tên lửa.", _settings.keys[5], 408);
            HelpAction(left, "Tạm dừng", "Mở menu để lưu trận hoặc tiếp tục.", _settings.keys[6], 511);
            RectTransform right = _ui.MenuCard(_pageRoot, "Luật và vật phẩm", 848, 246, 997, 669, accent: ArcadeCanvas.HudGold);
            _ui.Text(right, "MỤC TIÊU", 34, 21, 918, 54, 37, ArcadeCanvas.Amber, true);
            _ui.Text(right, "Chiến dịch · Hạ tất cả đợt quái, kể cả Boss.\nEndless · Sống sót lâu nhất; Boss xuất hiện mỗi 10 đợt.\nBoss Rush · Hạ hai Boss liên tiếp nhanh nhất với một mạng.",
                38, 79, 916, 106, 24, ArcadeCanvas.Muted, wrap: true);
            _ui.Box(right, "Phân cách", 38, 192, 921, 1, ArcadeCanvas.Border);
            _ui.Text(right, "VẬT PHẨM RƠI", 34, 201, 918, 53, 37, ArcadeCanvas.Cyan, true);
            _ui.Text(right, "Bay qua vật phẩm để nhặt.", 38, 251, 916, 33, 23, ArcadeCanvas.Muted);
            Balance balance = _config?.Balance ?? new Balance();
            HelpItem(right, ItemKind.Gift, "Hộp quà", "Đổi súng Ion ↔ Neutron, giữ nguyên cấp.", 286);
            HelpItem(right, ItemKind.Crystal, "Tinh thể", "+1 cấp súng. Ở cấp 5, nhận +500 điểm.", 330);
            HelpItem(right, ItemKind.Piercing, "Đạn xuyên",
                $"Xuyên tối đa 3 mục tiêu và bỏ qua giáp trước trong {balance.piercingDuration:0.#} giây.", 374);
            HelpItem(right, ItemKind.Rapid, "Bắn nhanh",
                $"Tốc độ bắn ×{balance.rapidMultiplier:0.##} trong {balance.rapidDuration:0.#} giây.", 418);
            HelpItem(right, ItemKind.Shield, "Khiên", $"Chặn sát thương trong {balance.shieldDuration:0.#} giây.", 462);
            HelpItem(right, ItemKind.Missile, "Tên lửa", "+1 tên lửa, tối đa 5. Khi phóng, đánh toàn màn và làm choáng Boss.", 506);
            HelpItem(right, ItemKind.Drumstick, "Đùi gà", "+50 điểm và giữ combo.", 550);
            _ui.Box(right, "Phân cách", 38, 604, 921, 1, ArcadeCanvas.Border);
            _ui.Text(right,
                $"Hạ quái liên tiếp trong {balance.comboWindow:0.#} giây để tăng combo đến ×5. Trúng đạn đưa combo về ×1.",
                38, 612, 921, 42, 22, ArcadeCanvas.Muted, wrap: true);
        }

        private void HelpItem(RectTransform panel, ItemKind kind, string name, string description, int y)
        {
            _art ??= new BattleArt();
            _art.Pickup(kind).Draw(_ui.Texture(panel, name, null, 39, y + 4, 34, 34, Color.white));
            _ui.Text(panel, name, 85, y, 176, 43, 24, ArcadeCanvas.Ink, true);
            _ui.Text(panel, description, 265, y, 695, 43, 22, ArcadeCanvas.Muted, wrap: true);
        }

        private void HelpAction(RectTransform panel, string title, string description, KeyCode key, int y)
        {
            _ui.Text(panel, title, 37, y, 454, 38, 28, ArcadeCanvas.Ink, true);
            _ui.Text(panel, description, 37, y + 43, 454, 36, 22, ArcadeCanvas.Muted);
            HelpKey(panel, key, 526, y + 11, 175);
        }

        private void HelpKey(RectTransform panel, KeyCode key, int x, int y, int width)
        {
            RectTransform cap = _ui.MenuCard(panel, "Phím", x, y, width, 46, ArcadeCanvas.HudSurface, ArcadeCanvas.HudViolet);
            Text label = _ui.Text(cap, KeyName(key), 8, 1, width - 16, 44, 24, ArcadeCanvas.Cyan, true, TextAnchor.MiddleCenter);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = 24;
        }
        private void ResultPanel()
        {
            bool won = _session.State == SessionState.Won;
            Color accent = won ? ArcadeCanvas.HudGold : ArcadeCanvas.HudAlert;
            RectTransform card = _ui.MenuCard(_pageRoot, "Kết quả", 487, 100, 946, 865,
                accent: accent, shape: won ? NeonHudShape.Victory : NeonHudShape.Defeat);
            _ui.Text(card, won ? "CHIẾN THẮNG" : "THẤT BẠI", 34, 48, 878, 102, 84, accent, true, TextAnchor.MiddleCenter);
            _ui.Text(card, won ? "Đã hạ hết các đợt quái." : "Phi thuyền đã hết mạng.", 36, 162, 874, 47,
                29, ArcadeCanvas.Muted, anchor: TextAnchor.MiddleCenter);
            string mode = ModeLabels[(int)_session.Mode] + (_session.Mode == PlayMode.Campaign ? " · L" + _session.LevelId : "");
            _ui.Text(card, $"{mode}   ·   {_session.WavesCompleted} đợt", 46, 243, 854, 57, 34, ArcadeCanvas.Ink, true, TextAnchor.MiddleCenter);
            _ui.Text(card, $"{_session.Score:N0} điểm", 46, 308, 854, 84, 72, ArcadeCanvas.HudInk, true, TextAnchor.MiddleCenter, true);
            _ui.Text(card, BattleView.TimeText(_session.Elapsed), 46, 406, 854, 52, 38, ArcadeCanvas.Amber, true, TextAnchor.MiddleCenter, true);
            if (!string.IsNullOrEmpty(_scoreNotice))
                _ui.Text(card, _scoreNotice, 46, 489, 854, 58, 23, ArcadeCanvas.Muted, anchor: TextAnchor.MiddleCenter);
            if (_finishedSaveArchiveFailed)
                _ui.Text(card, "Chưa thể dọn ô lưu. Bản lưu cũ có thể vẫn còn.", 46, 544, 854, 36, 22,
                    ArcadeCanvas.Error, anchor: TextAnchor.MiddleCenter);
            Button replay = _ui.Button(card, "Chơi lại", 98, 592, 750, 72, BeginSelected, true, !_busy, accent);
            _ui.Button(card, "Bảng xếp hạng", 98, 681, 365, 69, () => OpenScores(ScreenId.Results, _session.Mode), enabled: !_busy);
            _ui.Button(card, "Về menu", 483, 681, 365, 69, ReturnHome, enabled: !_busy);
            _ui.Focus(replay);
        }
        private void ScorePanel()
        {
            StandardPage("Bảng xếp hạng", "Top 10 thành tích theo từng chế độ.", () => Show(_scoresBack));
            RectTransform table = _ui.MenuCard(_pageRoot, "Top 10", 75, 241, 1770, 711);
            Button selected = null;
            for (int i = 0; i < ModeLabels.Length; i++)
            {
                PlayMode mode = (PlayMode)i;
                Button current = _ui.Button(table, ModeLabels[i], 29 + i * 312, 22, 286, 57,
                    () => { _scoreMode = mode; Show(ScreenId.Scores); }, mode == _scoreMode, size: 24, tab: true);
                if (mode == _scoreMode) selected = current;
            }
            _ui.Text(table, "HẠNG", 34, 94, 223, 43, 22, ArcadeCanvas.Muted, true);
            _ui.Text(table, "MÀN / ĐỢT", 306, 94, 450, 43, 22, ArcadeCanvas.Muted, true);
            _ui.Text(table, "ĐIỂM", 1160, 94, 280, 43, 22, ArcadeCanvas.Muted, true);
            _ui.Text(table, "THỜI GIAN", 1460, 94, 280, 43, 22, ArcadeCanvas.Muted, true);
            IReadOnlyList<ScoreRecord> entries;
            try { entries = _scores.Top(_scoreMode); }
            catch (Exception ex) when (IsFileProblem(ex))
            {
                _ui.Text(table, "Không đọc được tệp bảng xếp hạng.", 32, 211, 1675, 76, 30, ArcadeCanvas.Error);
                _ui.Focus(selected);
                return;
            }
            if (entries.Count == 0) _ui.Text(table, "Chưa có thành tích ở chế độ này.", 32, 211, 1675, 76, 30, ArcadeCanvas.Muted);
            for (int i = 0; i < entries.Count; i++)
            {
                ScoreRecord entry = entries[i];
                Color fill = i == 0 ? Color.Lerp(ArcadeCanvas.HudFace, ArcadeCanvas.HudGold, .18f) :
                    i % 2 == 0 ? ArcadeCanvas.HudSurface : ArcadeCanvas.HudFace;
                RectTransform row = _ui.Box(table, "Thành tích " + (i + 1), 22, 145 + i * 54, 1726, 49, fill).rectTransform;
                _ui.Box(row, "Phân cách", 0, 48, 1726, 1, NeonHudGraphic.Opacity(ArcadeCanvas.HudViolet, .31f));
                if (i == 0) _ui.Box(row, "Dẫn đầu", 0, 0, 7, 49, ArcadeCanvas.HudGold);
                Color rank = i == 0 ? ArcadeCanvas.HudGold : i < 3 ? ArcadeCanvas.HudCyan : ArcadeCanvas.Ink;
                _ui.Text(row, "#" + (i + 1), 13, 0, 212, 49, i == 0 ? 30 : 25, rank, numeric: true);
                _ui.Text(row, entry.mode == PlayMode.Campaign ? $"L{entry.level}   ·   {entry.waves} đợt" :
                    $"{entry.waves} đợt", 285, 0, 552, 49, 25, ArcadeCanvas.Ink);
                _ui.Text(row, $"{entry.points:N0}", 1137, 0, 294, 49, 25, ArcadeCanvas.Cyan, numeric: true);
                _ui.Text(row, BattleView.TimeText(entry.time), 1437, 0, 279, 49, 25, ArcadeCanvas.Ink, numeric: true);
            }
            _ui.Focus(selected);
        }
        private void ConfirmPanel()
        {
            if (_battle == null) _ui.DrawBackdrop(_pageRoot, .36f);
            RectTransform prompt = _ui.MenuCard(_pageRoot, "Xác nhận", 553, 304, 814, 433, accent: ArcadeCanvas.HudGold);
            _ui.Text(prompt, _confirmTitle, 34, 40, 746, 90, 51, ArcadeCanvas.Amber, true, TextAnchor.MiddleCenter);
            _ui.Text(prompt, _confirmBody, 58, 161, 698, 86, 27, ArcadeCanvas.Muted, false, TextAnchor.MiddleCenter, wrap: true);
            bool hasAlternate = _confirmAlternate != null;
            Button stay = _ui.Button(prompt, "Quay lại", 50, 293, hasAlternate ? 199 : 342, 70, () => Show(_confirmBack));
            if (hasAlternate)
                _ui.Button(prompt, _confirmAlternateLabel, 263, 293, 202, 70, _confirmAlternate, accent: ArcadeCanvas.HudAlert, size: 24);
            _ui.Button(prompt, _confirmLabel, hasAlternate ? 479 : 422, 293, hasAlternate ? 285 : 342,
                70, _confirmAction, true, accent: ArcadeCanvas.HudGold, size: hasAlternate ? 25 : 28);
            _ui.Focus(stay);
        }
    }
}
