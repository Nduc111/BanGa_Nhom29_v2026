using System;
using System.Collections;
using System.Globalization;
using System.IO;
using CI.Core.Combat;
using CI.Core.Domain;
using CI.Core.Enemies;
using CI.Core.Session;
using CI.Core.Shared;
using CI.Infrastructure;
using UnityEngine;
using UnityEngine.UI;
using PlayMode = CI.Core.Shared.PlayMode;

namespace CI.Presentation
{
    public sealed partial class GameBootstrap : MonoBehaviour
    {
        private enum ScreenId { Main, Modes, Levels, Game, Pause, Save, Load, Settings, Help, Results, Scores, Confirm, Startup }
        private static readonly string[] ModeLabels = { "Chiến dịch", "Endless", "Boss Rush" };
        private ArcadeCanvas _ui;
        private GameEventBus _events;
        private GameConfig _config;
        private FileSaveStorage _saves;
        private PreferencesFile _preferences;
        private HighScoreTable _scores;
        private ArcadeAudio _audio;
        private BattleArt _art;
        private UnityKeyboard _keyboard;
        private InputHandler _input;
        private GameSession _session;
        private BattleView _battle;
        private PlayerSettingsData _settings, _draft;
        private ScreenId _page, _settingsBack, _loadBack, _scoresBack, _confirmBack;
        private PlayMode _selectedMode, _scoreMode;
        private int _selectedLevel = 1;
        private string _notice, _configError, _confirmTitle, _confirmBody, _confirmLabel, _confirmAlternateLabel, _scoreNotice;
        private Color _noticeColor;
        private Action _confirmAction, _confirmAlternate, _afterSave;
        private bool _busy, _allowQuit;
        private bool _finishedSaveArchiveFailed;
        private float _outcomeDelay;
        private RectTransform _pageRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrap()
        {
            if (FindAnyObjectByType<GameBootstrap>() == null)
                new GameObject("Bắn Gà Vũ Trụ").AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("vi-VN");
            Application.targetFrameRate = 60;
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            _ui = new ArcadeCanvas(transform);
            _events = new GameEventBus();
            string path = Application.persistentDataPath;
            _saves = new FileSaveStorage(path);
            _preferences = new PreferencesFile(path);
            _scores = new HighScoreTable(path);
            Application.wantsToQuit += OnQuitRequested;
            StartCoroutine(StartUp());
        }

        private void Update()
        {
            if (_page == ScreenId.Startup) return;
            if (_page != ScreenId.Game)
            {
                bool back = Input.GetKeyDown(KeyCode.Escape) ||
                    (_page == ScreenId.Pause && Input.GetKeyDown(_settings.keys[6]));
                if (back && !_busy) Back();
                return;
            }
            if (_session == null) return;
            if (_session.State == SessionState.Playing)
            {
                if (Input.GetKeyDown(_settings.keys[6]) || Input.GetKeyDown(KeyCode.Pause))
                { Pause(); return; }
                _input.Poll(_session);
                _session.Tick(Time.unscaledDeltaTime);
                if (_session.HasResult) ReleaseFinishedSave();
            }
            if (!_session.HasResult) return;
            _outcomeDelay += Time.unscaledDeltaTime;
            if (_outcomeDelay >= .53f) FinishMatch();
        }

        private void LateUpdate()
        {
            float dt = _page == ScreenId.Game ? Time.unscaledDeltaTime : 0;
            _audio?.Tick(dt);
            if (_battle != null && _session != null) _battle.Show(_session, dt);
        }
        private void OnApplicationFocus(bool focused)
        {
            if (!focused && _page == ScreenId.Game && _session?.State == SessionState.Playing) Pause();
        }
        private void OnDestroy()
        {
            Application.wantsToQuit -= OnQuitRequested;
            _session?.Dispose();
            _battle?.Dispose();
            _audio?.Dispose();
        }
        private static bool IsFileProblem(Exception ex) =>
            ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is GameException;
        private void ReloadConfig()
        {
            try
            {
                _config = GameConfig.Read(Path.Combine(Application.streamingAssetsPath, "Configs"));
                _configError = null;
            }
            catch (Exception ex) when (IsFileProblem(ex))
            {
                _config = null;
                _configError = ex.Message;
            }
        }
        private void Show(ScreenId id, bool keepNotice = false)
        {
            _page = id;
            ThemeTrack theme = ThemeTrack.Menu;
            if (_session?.HasResult == false)
                theme = ThemeTrack.Battle;
            else if (id == ScreenId.Results || (id == ScreenId.Scores && _scoresBack == ScreenId.Results))
                theme = _session.State == SessionState.Won ? ThemeTrack.Victory : ThemeTrack.Defeat;
            _audio.PlayTheme(theme);
            if (!keepNotice) _notice = null;
            _ui.Focus(null);
            ArcadeCanvas.Clear(_ui.Overlay);
            if (_battle == null) ArcadeCanvas.Clear(_ui.Screen);
            if (id == ScreenId.Game) return;
            if (_battle != null)
            {
                Image scrim = _ui.Box(_ui.Overlay, "Nền hộp thoại", 0, 0, 1920, 1080, new Color(0, 0, 0, .72f));
                scrim.raycastTarget = true;
            }
            _pageRoot = ArcadeCanvas.Rect(id.ToString(), _battle == null ? _ui.Screen : _ui.Overlay, 0, 0, 1920, 1080);
            switch (id)
            {
                case ScreenId.Main: HomePanel(); break;
                case ScreenId.Modes: ModePanel(); break;
                case ScreenId.Levels: LevelPanel(); break;
                case ScreenId.Pause: PausePanel(); break;
                case ScreenId.Save: SlotPanel(true); break;
                case ScreenId.Load: SlotPanel(false); break;
                case ScreenId.Settings: SettingsPanel(); break;
                case ScreenId.Help: HelpPanel(); break;
                case ScreenId.Results: ResultPanel(); break;
                case ScreenId.Scores: ScorePanel(); break;
                case ScreenId.Confirm: ConfirmPanel(); break;
            }
            if (!string.IsNullOrEmpty(_notice))
            {
                RectTransform message = _ui.MenuCard(_pageRoot, "Phản hồi", 385, 1000, 1150, 56, accent: _noticeColor);
                _ui.Text(message, _notice, 16, 1, 1118, 54, 23, _noticeColor, true, TextAnchor.MiddleCenter);
            }
        }
        private void Back()
        {
            switch (_page)
            {
                case ScreenId.Main: ConfirmQuit(); break;
                case ScreenId.Modes:
                case ScreenId.Help: Show(ScreenId.Main); break;
                case ScreenId.Levels: Show(ScreenId.Modes); break;
                case ScreenId.Pause: Resume(); break;
                case ScreenId.Save: CloseSave(); break;
                case ScreenId.Load: Show(_loadBack); break;
                case ScreenId.Settings: CloseSettings(false); break;
                case ScreenId.Results: ReturnHome(); break;
                case ScreenId.Scores: Show(_scoresBack); break;
                case ScreenId.Confirm: Show(_confirmBack); break;
            }
        }
        private void ReturnHome()
        {
            _afterSave = null;
            _session?.Dispose();
            _battle?.Dispose();
            _audio.ClearBattle();
            _session = null;
            _battle = null;
            Show(ScreenId.Main);
        }
        private void SelectMode(PlayMode mode)
        {
            _selectedMode = mode;
            Show(ScreenId.Modes);
        }
        private void BeginSelected() => StartCoroutine(StartSelectedMatch());
        private IEnumerator StartSelectedMatch()
        {
            if (_busy) yield break;
            _busy = true;
            ScreenId returnPage = _page;
            SetNotice("Đang nạp cấu hình…", ArcadeCanvas.Amber);
            Show(returnPage, true);
            yield return null;
            ReloadConfig();
            _busy = false;
            if (_config == null)
            {
                SetNotice(_configError, ArcadeCanvas.Error);
                Show(returnPage, true);
                yield break;
            }
            GameSnapshot snapshot = GameSession.NewGame(_selectedMode,
                _selectedMode == PlayMode.Campaign ? _selectedLevel : 1,
                _config.Balance, unchecked((int)DateTime.UtcNow.Ticks));
            OpenSession(snapshot);
        }
        private static ICombatLoop BuildCombat(GameSnapshot state, Balance balance, IGameEventBus events)
            => new CombatLoop(state, balance, events, EnemyPool.CreateDefault(balance));

        private void OpenSession(GameSnapshot snapshot)
        {
            IModeRules rules = _config.RulesFor(snapshot,
                () => new EndlessWaveGenerator(_config.Balance, _config.Endless));
            _session?.Dispose();
            _battle?.Dispose();
            ArcadeCanvas.Clear(_ui.Screen);
            ArcadeCanvas.Clear(_ui.Overlay);
            _audio.ClearBattle();
            _selectedMode = snapshot.mode;
            _selectedLevel = snapshot.levelId;
            _afterSave = null;
            _outcomeDelay = 0;
            _finishedSaveArchiveFailed = false;
            _art ??= new BattleArt();
            _battle = new BattleView(_ui, _config.Balance, _events, _art, Pause);
            _session = new GameSession(snapshot, _config.Balance, rules, _events, BuildCombat);
            if (snapshot.wave > 0 && !string.IsNullOrEmpty(snapshot.savedAt))
                _events.Publish(GameEventKind.NewWave, "Đã tải trận · Đợt " + snapshot.wave);
            Show(ScreenId.Game);
        }
        private void Pause()
        {
            if (_session?.State != SessionState.Playing) return;
            new TogglePauseCommand().Execute(_session);
            Show(ScreenId.Pause);
        }
        private void Resume()
        {
            if (_session?.State != SessionState.Paused) return;
            new TogglePauseCommand().Execute(_session);
            Show(ScreenId.Game);
        }
        private void ReleaseFinishedSave()
        {
            _finishedSaveArchiveFailed = false;
            try
            {
                _saves.ArchiveCompletedMatch(_session.MatchId);
            }
            catch (Exception ex) when (IsFileProblem(ex))
            {
                _finishedSaveArchiveFailed = true;
            }
        }

        private void FinishMatch()
        {
            if (_finishedSaveArchiveFailed) ReleaseFinishedSave();
            bool qualified = _session.Mode != PlayMode.BossRush || _session.State == SessionState.Won;
            _scoreNotice = "Thành tích Boss Rush được ghi khi hạ đủ hai Boss.";
            if (qualified)
            {
                try
                {
                    int ranking = _scores.Add(new ScoreRecord
                    {
                        mode = _session.Mode, level = _session.LevelId, points = _session.Score,
                        waves = _session.WavesCompleted, time = _session.Elapsed
                    });
                    _scoreNotice = ranking > 0 ? $"Đã ghi bảng xếp hạng · Hạng {ranking}" : null;
                }
                catch (Exception ex) when (IsFileProblem(ex))
                { _scoreNotice = "Không ghi được bảng xếp hạng."; }
            }
            Show(ScreenId.Results);
        }
        private void OpenLoad(ScreenId back) { _loadBack = back; Show(ScreenId.Load); }
        private void OpenScores(ScreenId back, PlayMode mode)
        { _scoresBack = back; _scoreMode = mode; Show(ScreenId.Scores); }
        private void SetNotice(string value, Color color) { _notice = value; _noticeColor = color; }
        private void Confirm(string title, string body, string label, ScreenId back, Action proceed,
            string alternateLabel = null, Action alternate = null)
        {
            _confirmTitle = title; _confirmBody = body; _confirmLabel = label; _confirmBack = back; _confirmAction = proceed;
            _confirmAlternateLabel = alternateLabel; _confirmAlternate = alternate;
            Show(ScreenId.Confirm);
        }
        private void ConfirmQuit() => Confirm("Thoát game?", "Bạn sẽ trở về màn hình máy tính.", "Thoát game", ScreenId.Main, QuitGame);
        private bool OnQuitRequested()
        {
            if (_allowQuit) return true;
            if (_busy) return false;
            if (_session?.HasUnsavedProgress != true || _session.HasResult) return true;
            if (_session.State == SessionState.Playing) Pause();
            ConfirmLeave("Thoát game", QuitGame);
            return false;
        }

        private void QuitGame()
        {
            _allowQuit = true;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        private static string KeyName(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Escape: return "Esc";
                case KeyCode.Space: return "Space";
                case KeyCode.UpArrow: return "↑";
                case KeyCode.DownArrow: return "↓";
                case KeyCode.LeftArrow: return "←";
                case KeyCode.RightArrow: return "→";
                default: return key.ToString();
            }
        }
        private sealed class UnityKeyboard : IInputProvider
        {
            private static readonly (KeyCode Main, KeyCode Alternate)[] MovementKeys =
            {
                (KeyCode.W, KeyCode.UpArrow), (KeyCode.S, KeyCode.DownArrow),
                (KeyCode.A, KeyCode.LeftArrow), (KeyCode.D, KeyCode.RightArrow)
            };

            public PlayerSettingsData Settings { get; set; }
            public UnityKeyboard(PlayerSettingsData settings) { Settings = settings; }
            public InputFrame Poll()
            {
                KeyCode[] keys = Settings.keys;
                int x = (Direction(keys, 3) ? 1 : 0) - (Direction(keys, 2) ? 1 : 0);
                int y = (Direction(keys, 0) ? 1 : 0) - (Direction(keys, 1) ? 1 : 0);
                return new InputFrame(new V2(x, y), Input.GetKey(keys[4]), Input.GetKeyDown(keys[5]));
            }

            public static KeyCode AlternateDirection(KeyCode[] keys, int index)
            {
                var (standard, alternate) = MovementKeys[index];
                return keys[index] == standard && Array.IndexOf(keys, alternate) < 0 ? alternate : KeyCode.None;
            }

            private static bool Direction(KeyCode[] keys, int index)
            {
                if (Input.GetKey(keys[index])) return true;
                KeyCode alternate = AlternateDirection(keys, index);
                return alternate != KeyCode.None && Input.GetKey(alternate);
            }
        }
    }
}
