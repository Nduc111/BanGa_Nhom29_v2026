using System;
using System.Collections.Generic;
using CI.Core.Shared;
using CI.Infrastructure;
using UnityEngine;

namespace CI.Presentation
{
    internal enum ThemeTrack { Christmas, Battle, Defeat, Victory }

    internal sealed class ArcadeAudio : IDisposable
    {
        private readonly AudioSource _christmas, _music, _effects;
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
            _christmas = root.AddComponent<AudioSource>();
            _music = root.AddComponent<AudioSource>();
            _effects = root.AddComponent<AudioSource>();
            _christmas.playOnAwake = false;
            _christmas.loop = true;
            _music.playOnAwake = false;
            _effects.playOnAwake = false;
            Add(GameCue.IonShot, "(defaultweapon)", .42f, .075f);
            Add(GameCue.NeutronShot, "(greenWeaponSound)", .46f, .075f);
            Add(GameCue.PlasmaHit, "(plasmaHit)", .46f, .06f);
            Add(GameCue.MetalHit, "impactMetal1", .48f, .08f);
            Add(GameCue.ChickenCollision, "featherImpact", .70f, .14f);
            Add(GameCue.EggDrop, "(eggdrop)", .48f, .12f);
            Add(GameCue.EggCrack, "eggshellBreak", .78f, .08f);
            Add(GameCue.EggSplat, "eggSplat", .82f, .08f);
            Add(GameCue.ChickenDefeat, "chickDie3", .68f, .10f);
            Add(GameCue.ShipExplosion, "explosionPlayer", .90f);
            Add(GameCue.MissileLaunch, "(missile)", .72f);
            Add(GameCue.MissileExplosion, "(missileexplosion)", .86f);
            Add(GameCue.MotherCry, "(chickbossCry)", .90f);
            Add(GameCue.LaserWarning, "chargeWarning", .82f);
            Add(GameCue.LaserSweep, "(laser)", .76f);
            Add(GameCue.BossDefeat, "(bossexplosion)", .86f);
            Add(GameCue.ItemPickup, "(messagebeep)", .65f);
            Add(GameCue.WeaponPowerup, "(weaponPowerup)", .84f);
            Add(GameCue.PointsAward, "(coin)", .63f);
            Add(GameCue.ShieldOn, "(bubble)", .82f);
            Add(GameCue.ShieldOff, "bubblePop", .70f);
            Add(GameCue.MissilePickup, "(extraMissile)", .76f);
            Add(GameCue.DrumstickPickup, "foodEatHuge", .65f);
            Add(GameCue.MenuConfirm, "(beep)", .53f, .04f);
            Add(GameCue.WaveStart, "(bugleBeep)", .65f);
            Add(GameCue.MissileEmpty, "negativeBeep", .66f, .18f);
            _events.Published += Play;
        }

        public void PlayTheme(ThemeTrack track)
        {
            if (_currentTheme == track) return;

            _currentTheme = track;
            _music.Stop();
            if (track == ThemeTrack.Christmas)
            {
                _music.clip = null;
                ResumeChristmas();
                return;
            }

            if (_christmas.isPlaying) _christmas.Pause();
            _music.loop = track == ThemeTrack.Battle;
            _music.clip = LoadTheme(track);
            if (_music.clip != null) _music.Play();
            else ResumeChristmas();
        }

        private void ResumeChristmas()
        {
            if (_christmas.clip != null)
            {
                _christmas.UnPause();
                return;
            }

            _christmas.clip = LoadTheme(ThemeTrack.Christmas);
            if (_christmas.clip != null) _christmas.Play();
        }

        private static AudioClip LoadTheme(ThemeTrack track)
        {
            AudioClip clip = Resources.Load<AudioClip>("Audio/Theme/" + track);
            if (clip == null) Debug.LogError("Thiếu nhạc nền: " + track);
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
            _christmas.volume = _music.volume = data.muteMusic ? 0 : data.music * .60f;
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
                ResumeChristmas();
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
            _christmas.Stop();
            _music.Stop();
            _effects.Stop();
        }
    }
}
