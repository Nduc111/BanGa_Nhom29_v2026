using System;
using System.Collections;
using CI.Core.Combat;
using CI.Core.Shared;
using CI.Infrastructure;
using UnityEngine;
using UnityEngine.UI;

namespace CI.Presentation
{
    public sealed partial class GameBootstrap
    {
        private const float LoadingBarSeconds = 2.4f;

        private IEnumerator StartUp()
        {
            _page = ScreenId.Startup;
            RectTransform splash = ArcadeCanvas.Rect("Màn tải khởi động", _ui.Stage, 0, 0, 1920, 1080);
            var fade = splash.gameObject.AddComponent<CanvasGroup>();
            fade.blocksRaycasts = false;
            Texture2D background = Resources.Load<Texture2D>("Art/StartupLoadingBackground");
            _ui.DrawBackdrop(splash, 1f, background, shadeOpacity: 0);
            Text title = _ui.Text(splash, "BẮN GÀ", 420, 53, 1080, 218, 160,
                ArcadeCanvas.HudGold, true, TextAnchor.MiddleCenter);
            Outline titleEdge = title.gameObject.AddComponent<Outline>();
            titleEdge.effectColor = NeonHudGraphic.Opacity(ArcadeCanvas.HudCyan, .66f);
            titleEdge.effectDistance = new Vector2(2, -3);
            var bar = ArcadeCanvas.Rect("Tiến độ khởi động", splash, 522, 324, 876, 66)
                .gameObject.AddComponent<NeonHudGraphic>();
            bar.Configure(NeonHudShape.LoadingBar, ArcadeCanvas.HudFace, ArcadeCanvas.HudCyan);
            bar.raycastTarget = false;
            _ui.Text(splash, "Đang khởi tạo…", 522, 424, 876, 66, 37,
                Color.Lerp(ArcadeCanvas.HudCyan, Color.white, .6f), true, TextAnchor.MiddleCenter);

            yield return null;
            try { _settings = _preferences.Load(); }
            catch (Exception ex) when (IsFileProblem(ex))
            {
                _settings = new PlayerSettingsData();
                SetNotice("Đã dùng thiết lập mặc định vì tệp cài đặt bị lỗi.", ArcadeCanvas.Amber);
            }
            yield return AnimateStartup(LoadingBarSeconds * .25f, t => bar.SetProgress(Mathf.Lerp(0, .25f, t)));

            _audio = new ArcadeAudio(gameObject, _events);
            _audio.Apply(_settings);
            _ui.MenuSound = () => _events.Publish(GameCue.MenuConfirm);
            _keyboard = new UnityKeyboard(_settings);
            _input = new InputHandler(_keyboard);
            yield return AnimateStartup(LoadingBarSeconds * .45f, t => bar.SetProgress(Mathf.Lerp(.25f, .7f, t)));

            ReloadConfig();
            yield return AnimateStartup(LoadingBarSeconds * .30f, t => bar.SetProgress(Mathf.Lerp(.7f, 1, t)));
            yield return new WaitForSecondsRealtime(.08f);

            Show(ScreenId.Main, keepNotice: true);
            yield return AnimateStartup(.2f, t => fade.alpha = 1 - Mathf.SmoothStep(0, 1, t));
            Destroy(splash.gameObject);
            if (_config != null) Debug.Log("Bắn Gà Vũ Trụ · Menu chính và cấu hình đã sẵn sàng.");
        }

        private static IEnumerator AnimateStartup(float duration, Action<float> draw)
        {
            float start = Time.realtimeSinceStartup;
            while (true)
            {
                float progress = Mathf.Clamp01((Time.realtimeSinceStartup - start) / duration);
                draw(progress);
                if (progress >= 1) yield break;
                yield return null;
            }
        }
    }
}
