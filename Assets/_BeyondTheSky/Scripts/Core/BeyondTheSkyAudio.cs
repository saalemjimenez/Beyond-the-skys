using System.Collections.Generic;
using UnityEngine;
using BeyondTheSky.UI;

namespace BeyondTheSky.Core
{
    public enum SfxType
    {
        SwordSwing,
        HeavySwing,
        HitEnemy,
        HeavyImpact,
        BlockClang,
        PlayerHit,
        DodgeWhoosh,
        HealChime,
        VisionPulse,
        InteractBell,
        GlitchBuzz,
        LevelUpChord,
        BossAlert
    }

    /// <summary>
    /// Sistema de audio procedural ligero para Beyond the Sky (GDD Sección 23 y 30).
    /// Genera efectos de combate, interfaz, anomalías de sistema y ambiente sin depender de archivos externos.
    /// </summary>
    public class BeyondTheSkyAudio : MonoBehaviour
    {
        public static BeyondTheSkyAudio Instance { get; private set; }

        private AudioSource _sfxSource;
        private AudioSource _ambientSource;
        private readonly Dictionary<SfxType, AudioClip> _clips = new Dictionary<SfxType, AudioClip>();
        private AudioClip _meadowAmbience;
        private int _lastArea = -1;

        public static void Play(SfxType type, float pitchJitter = 0.08f)
        {
            if (Instance == null) EnsureExists();
            Instance?.PlayInternal(type, pitchJitter);
        }

        public static void EnsureExists()
        {
            if (Instance != null) return;
            var player = PlayerStatsAndSaveSystem.Instance;
            var host = player != null ? player.gameObject : Camera.main != null ? Camera.main.gameObject : null;
            if (host == null)
            {
                var go = new GameObject("[BTS_AudioSystem]");
                go.AddComponent<BeyondTheSkyAudio>();
            }
            else if (host.GetComponent<BeyondTheSkyAudio>() == null)
            {
                host.AddComponent<BeyondTheSkyAudio>();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false;
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;
            _ambientSource.volume = 0.14f;

            BuildAllClips();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            var hud = BeyondTheSkyHUD.Instance;
            float master = hud != null ? hud.masterVolume : 1f;
            float sfx = hud != null ? hud.sfxVolume : 1f;
            AudioListener.volume = master;

            var stats = PlayerStatsAndSaveSystem.Instance;
            int area = stats != null ? stats.campaign.area : 1;
            if (area != _lastArea && _meadowAmbience != null)
            {
                _lastArea = area;
                if (!_ambientSource.isPlaying)
                {
                    _ambientSource.clip = _meadowAmbience;
                    _ambientSource.Play();
                }
                _ambientSource.pitch = area == 1 ? 1.0f : (area == 2 ? 0.78f : 0.62f);
            }

            bool mutedByMenu = hud != null && hud.isPauseMenuOpen;
            _ambientSource.volume = (mutedByMenu ? 0.04f : 0.13f) * sfx;
        }

        private void PlayInternal(SfxType type, float pitchJitter)
        {
            if (_sfxSource == null || !_clips.TryGetValue(type, out var clip) || clip == null) return;
            float sfxVol = BeyondTheSkyHUD.Instance != null ? BeyondTheSkyHUD.Instance.sfxVolume : 1f;
            _sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(sfxVol) * 0.65f);
        }

        private void BuildAllClips()
        {
            _clips[SfxType.SwordSwing]   = SynthNoiseSweep("SFX_Swing", 0.16f, 900f, 240f, 0.45f);
            _clips[SfxType.HeavySwing]   = SynthNoiseSweep("SFX_HeavySwing", 0.28f, 650f, 130f, 0.65f);
            _clips[SfxType.HitEnemy]     = SynthTone("SFX_Hit", 0.14f, 180f, 70f, 0.7f, true);
            _clips[SfxType.HeavyImpact]  = SynthTone("SFX_HeavyHit", 0.28f, 140f, 42f, 0.9f, true);
            _clips[SfxType.BlockClang]   = SynthMetallic("SFX_Block", 0.25f, 880f, 1320f, 0.6f);
            _clips[SfxType.PlayerHit]    = SynthTone("SFX_PlayerHit", 0.22f, 120f, 52f, 0.8f, true);
            _clips[SfxType.DodgeWhoosh]  = SynthNoiseSweep("SFX_Dodge", 0.20f, 420f, 160f, 0.35f);
            _clips[SfxType.HealChime]    = SynthChord("SFX_Heal", 0.55f, new[] { 523.25f, 659.25f, 783.99f }, 0.45f);
            _clips[SfxType.VisionPulse]  = SynthChord("SFX_Vision", 0.65f, new[] { 293.66f, 440f, 587.33f, 880f }, 0.40f);
            _clips[SfxType.InteractBell] = SynthChord("SFX_Interact", 0.35f, new[] { 440f, 659.25f }, 0.40f);
            _clips[SfxType.GlitchBuzz]   = SynthGlitch("SFX_Glitch", 0.30f, 0.45f);
            _clips[SfxType.LevelUpChord] = SynthChord("SFX_LevelUp", 0.85f, new[] { 392f, 493.88f, 587.33f, 783.99f }, 0.50f);
            _clips[SfxType.BossAlert]    = SynthChord("SFX_BossAlert", 0.75f, new[] { 110f, 155.56f, 220f }, 0.65f);
            _meadowAmbience              = SynthAmbience("AMB_WindDrone", 4.0f);
        }

        private static AudioClip SynthTone(string name, float dur, float fStart, float fEnd, float amp, bool addNoise)
        {
            const int sr = 22050;
            int len = Mathf.Max(256, Mathf.RoundToInt(dur * sr));
            var data = new float[len];
            float phase = 0f;
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Pow(1f - t, 1.8f);
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += 2f * Mathf.PI * freq / sr;
                float s = Mathf.Sin(phase);
                if (addNoise) s = s * 0.7f + ((float)rng.NextDouble() * 2f - 1f) * 0.3f * (1f - t);
                data[i] = Mathf.Clamp(s * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthNoiseSweep(string name, float dur, float fStart, float fEnd, float amp)
        {
            const int sr = 22050;
            int len = Mathf.Max(256, Mathf.RoundToInt(dur * sr));
            var data = new float[len];
            var rng = new System.Random(name.GetHashCode());
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Sin(t * Mathf.PI);
                float n = (float)rng.NextDouble() * 2f - 1f;
                float cutoff = Mathf.Clamp01(Mathf.Lerp(fStart, fEnd, t) / (sr * 0.5f));
                lp += (n - lp) * cutoff;
                data[i] = Mathf.Clamp(lp * env * amp * 1.8f, -1f, 1f);
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthMetallic(string name, float dur, float f1, float f2, float amp)
        {
            const int sr = 22050;
            int len = Mathf.Max(256, Mathf.RoundToInt(dur * sr));
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 14f);
                float s = Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.5f
                        + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.35f
                        + Mathf.Sin(2f * Mathf.PI * (f2 * 1.47f) * t) * 0.15f;
                data[i] = Mathf.Clamp(s * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthChord(string name, float dur, float[] freqs, float amp)
        {
            const int sr = 22050;
            int len = Mathf.Max(256, Mathf.RoundToInt(dur * sr));
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                float t = i / (float)sr;
                float env = Mathf.Min(1f, u * 12f) * Mathf.Pow(1f - u, 1.4f);
                float s = 0f;
                for (int k = 0; k < freqs.Length; k++)
                    s += Mathf.Sin(2f * Mathf.PI * freqs[k] * t);
                data[i] = Mathf.Clamp((s / freqs.Length) * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthGlitch(string name, float dur, float amp)
        {
            const int sr = 22050;
            int len = Mathf.Max(256, Mathf.RoundToInt(dur * sr));
            var data = new float[len];
            var rng = new System.Random(409);
            float freq = 220f;
            for (int i = 0; i < len; i++)
            {
                if (i % 450 == 0) freq = 140f + (float)rng.NextDouble() * 880f;
                float u = (float)i / len;
                float t = i / (float)sr;
                float sq = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t));
                data[i] = sq * (1f - u) * amp * 0.5f;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthAmbience(string name, float dur)
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(dur * sr);
            var data = new float[len];
            var rng = new System.Random(777);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                float loopMod = 0.6f + 0.4f * Mathf.Sin(u * 2f * Mathf.PI);
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp += (n - lp) * 0.015f;
                float drone = Mathf.Sin(u * 2f * Mathf.PI * 110f * dur) * 0.15f;
                data[i] = Mathf.Clamp((lp * 1.4f * loopMod + drone) * 0.45f, -1f, 1f);
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
