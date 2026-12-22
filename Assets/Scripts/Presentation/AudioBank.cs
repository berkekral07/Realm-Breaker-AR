using System.Collections.Generic;
using UnityEngine;

namespace RealmBreaker
{
    /// <summary>
    /// Prosedürel (kodla üretilmiş) sesler. Harici ses dosyası gerektirmez.
    /// Sesler Resources/RealmBreaker altına yüklenir; yoksa sentezlenir.
    /// </summary>
    public static class AudioBank
    {
        static AudioSource _source;
        static readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();

        static AudioSource Source
        {
            get
            {
                if (_source == null)
                {
                    var go = new GameObject("AudioBankSource");
                    _source = go.AddComponent<AudioSource>();
                    _source.playOnAwake = false;
                    _source.spatialBlend = 0f;
                    _source.volume = 0.7f;
                }
                return _source;
            }
        }

        public static void Play(string key, float volumeScale = 1f)
        {
            if (string.IsNullOrEmpty(key)) return;
            var clip = GetClip(key);
            if (clip == null) return;
            try { Source.PlayOneShot(clip, volumeScale); } catch { }
        }

        public static AudioClip GetClip(string key)
        {
            if (_cache.TryGetValue(key, out var c) && c != null) return c;
            var loaded = Resources.Load<AudioClip>("RealmBreaker/" + key);
            if (loaded != null) { _cache[key] = loaded; return loaded; }
            var synth = Synthesize(key);
            if (synth != null) _cache[key] = synth;
            return synth;
        }

        static AudioClip Synthesize(string key)
        {
            const int sr = 44100;
            switch (key)
            {
                case "portal_open": return Tone(sr, 0.9f, t => 180f + 420f * t, 0.5f, 0.25f);
                case "portal_close": return Tone(sr, 0.7f, t => 600f - 420f * t, 0.5f, 0.22f);
                case "purple_shot": return Tone(sr, 0.22f, t => 900f - 500f * t, 0.45f, 0.18f);
                case "freeze_shot": return Tone(sr, 0.35f, t => 1400f + 300f * Mathf.Sin(t * 18f), 0.35f, 0.15f);
                case "blast": return Noise(sr, 0.55f, 0.65f);
                case "monster_hit": return Tone(sr, 0.12f, t => 300f - 120f * t, 0.4f, 0.25f);
                case "monster_die": return Tone(sr, 0.4f, t => 450f - 380f * t, 0.5f, 0.3f);
                case "crystal_break": return Tone(sr, 0.35f, t => 1800f - 900f * t, 0.4f, 0.35f);
                case "boss_roar": return Tone(sr, 1.1f, t => 130f + 90f * Mathf.Sin(t * 9f), 0.7f, 0.45f);
                case "boss_hit": return Tone(sr, 0.18f, t => 220f - 90f * t, 0.5f, 0.3f);
                case "player_hurt": return Tone(sr, 0.25f, t => 260f - 140f * t, 0.5f, 0.3f);
                case "score": return Tone(sr, 0.15f, t => 880f + 220f * t, 0.3f, 0.12f);
                case "victory": return Tone(sr, 1.2f, t => 440f + 440f * Mathf.Clamp01(t * 1.4f) + 120f * Mathf.Sin(t * 6.28f), 0.45f, 0.2f);
                case "defeat": return Tone(sr, 1.0f, t => 340f - 180f * t, 0.45f, 0.25f);
                case "click": return Tone(sr, 0.07f, t => 1200f, 0.3f, 0.12f);
                default: return Tone(sr, 0.15f, t => 600f, 0.3f, 0.15f);
            }
        }

        static AudioClip Tone(int sr, float duration, System.Func<float, float> freqAt, float amp, float decay)
        {
            int n = Mathf.Max(1, (int)(sr * duration));
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = freqAt(t);
                phase += 2f * Mathf.PI * f / sr;
                float env = Mathf.Exp(-decay * 6f * t) * Mathf.Min(1f, t * 40f);
                data[i] = Mathf.Sin(phase) * amp * env;
            }
            var clip = AudioClip.Create("synth_" + duration, n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Noise(int sr, float duration, float amp)
        {
            int n = Mathf.Max(1, (int)(sr * duration));
            var data = new float[n];
            float last = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float white = Random.Range(-1f, 1f);
                last = last * 0.72f + white * 0.28f;
                float env = Mathf.Exp(-3.2f * t);
                data[i] = last * amp * env * 2.2f;
            }
            var clip = AudioClip.Create("synth_noise", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
