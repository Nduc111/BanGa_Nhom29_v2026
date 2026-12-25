using System;
using System.Collections.Generic;
using CI.Core.Shared;
using CI.Infrastructure;
using UnityEngine;

namespace CI.Presentation
{
    internal enum ThemeTrack { Menu, Battle, Defeat, Victory }

    internal sealed class ArcadeAudio : IDisposable
    {
        private readonly AudioSource _menuMusic, _music, _effects;
        private readonly Dictionary<GameCue, Sound> _sounds = new Dictionary<GameCue, Sound>();
        private readonly List<float> _missileBlasts = new List<float>(5);
        private readonly IGameEventBus _events;
        private ThemeTrack? _currentTheme;

        private sealed class Sound
        {
            public AudioClip Clip;
            public float Volume, Interval, NextPlay;
        }

        public ArcadeAudio(GameObject root, IGameEventBus events)
        {
            _events = events;
            _menuMusic = root.AddComponent<AudioSource>();
            _music = root.AddComponent<AudioSource>();
            _effects = root.AddComponent<AudioSource>();
            _menuMusic.playOnAwake = false;
            _menuMusic.loop = true;
            _music.playOnAwake = false;
            _effects.playOnAwake = false;
            Add(GameCue.IonShot, "Ion_Ban", .42f, .075f);
            Add(GameCue.NeutronShot, "Neutron_Ban", .46f, .075f);
            Add(GameCue.PlasmaHit, "Dan_Nang_Luong_Trung", .46f, .06f);
            Add(GameCue.MetalHit, "Dan_Trung_Giap", .48f, .08f);
            Add(GameCue.EggCrack, "Trung_Dap_Vao_Khien", .78f, .08f);
            Add(GameCue.ChickenDefeat, "chickDie3", .68f, .10f);
            Add(GameCue.ShipExplosion, "Tau_Mat_Mang", .90f);
            Add(GameCue.MissileLaunch, "Ten_Lua_Phong", .72f);
            Add(GameCue.MissileExplosion, "Ten_Lua_No", .86f);
            Add(GameCue.MotherCry, "(chickbossCry)", .90f);
            Add(GameCue.LaserWarning, "Nhat_Thuc_Nap_Laser", .82f);
            Add(GameCue.LaserSweep, "Nhat_Thuc_Quet_Laser", .76f);
            Add(GameCue.BossDefeat, "Boss_Bi_Ha", .86f);
            Add(GameCue.ItemPickup, "Nhat_Vat_Pham", .65f);
            Add(GameCue.WeaponPowerup, "Sung_Len_Cap", .84f);
            Add(GameCue.ShieldOn, "Khien_Bat", .82f);
            Add(GameCue.ShieldOff, "Khien_Het", .70f);
            Add(GameCue.MissilePickup, "Nhat_Ten_Lua", .76f);
            Add(GameCue.MenuConfirm, "Menu_Xac_Nhan", .53f, .04f);
            Add(GameCue.WaveStart, "(bugleBeep)", .65f);
            Add(GameCue.MissileEmpty, "Het_Ten_Lua", .66f, .18f);
            _events.Published += Play;
        }

        public void PlayTheme(ThemeTrack track)
        {
            if (_currentTheme == track) return;

            _currentTheme = track;
            _music.Stop();
            if (track == ThemeTrack.Menu)
            {
                _music.clip = null;
                ResumeMenuMusic();
                return;
            }

            if (_menuMusic.isPlaying) _menuMusic.Pause();
            _music.loop = track == ThemeTrack.Battle;
            _music.clip = LoadTheme(track);
            if (_music.clip != null) _music.Play();
            else ResumeMenuMusic();
        }

        private void ResumeMenuMusic()
        {
            if (_menuMusic.clip != null)
            {
                _menuMusic.UnPause();
                return;
            }

            _menuMusic.clip = LoadTheme(ThemeTrack.Menu);
            if (_menuMusic.clip != null) _menuMusic.Play();
        }

        private static AudioClip LoadTheme(ThemeTrack track)
        {
            string file = track switch
            {
                ThemeTrack.Menu => "theme1",
                ThemeTrack.Battle => "battle1",
                ThemeTrack.Defeat => "fail1",
                ThemeTrack.Victory => "victory1",
                _ => throw new ArgumentOutOfRangeException(nameof(track), track, null)
            };
            AudioClip clip = Resources.Load<AudioClip>("Audio/Theme/" + file);
            if (clip == null) Debug.LogError("Thiếu nhạc nền: " + file);
            return clip;
        }

        private void Add(GameCue cue, string file, float volume, float interval = 0)
        {
            AudioClip clip = Resources.Load<AudioClip>("Audio/Effects/" + file);
            if (clip == null)
            {
                Debug.LogError("Thiếu hiệu ứng âm thanh: " + file);
                return;
            }
            _sounds.Add(cue, new Sound { Clip = clip, Volume = volume, Interval = interval });
        }

        public void Apply(PlayerSettingsData data)
        {
            _menuMusic.volume = _music.volume = data.muteMusic ? 0 : data.music * .60f;
            _effects.volume = data.muteEffects ? 0 : data.effects * .7f;
        }
        private void Play(GameEvent item)
        {
            if (item.Cue == GameCue.MissileExplosion)
            {
                _missileBlasts.Add(BattleArt.MissileFlightTime);
                return;
            }
            Play(item.Cue);
        }

        public void Tick(float dt)
        {
            if (_music.clip != null && !_music.loop && !_music.isPlaying)
            {
                _music.clip = null;
                ResumeMenuMusic();
            }

            for (int i = _missileBlasts.Count - 1; i >= 0; i--)
            {
                _missileBlasts[i] -= dt;
                if (_missileBlasts[i] > 0) continue;
                _missileBlasts.RemoveAt(i);
                Play(GameCue.MissileExplosion);
            }
        }

        public void ClearBattle() => _missileBlasts.Clear();

        private void Play(GameCue cue)
        {
            if (!_sounds.TryGetValue(cue, out Sound sound) || Time.unscaledTime < sound.NextPlay) return;
            sound.NextPlay = Time.unscaledTime + sound.Interval;
            _effects.PlayOneShot(sound.Clip, sound.Volume);
        }

        public void Dispose()
        {
            _events.Published -= Play;
            _menuMusic.Stop();
            _music.Stop();
            _effects.Stop();
        }
    }
}
