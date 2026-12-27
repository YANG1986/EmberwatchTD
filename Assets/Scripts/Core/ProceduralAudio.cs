using System;
using System.Collections.Generic;
using UnityEngine;

namespace Emberwatch
{
    public enum AudioCue
    {
        Click,
        Build,
        Upgrade,
        Deny,
        Bow,
        Magic,
        Hit,
        Coin,
        Horn,
        PortalHit,
        Victory,
        Defeat
    }

    /// <summary>
    /// Tiny synthesised effects so the game has audible feedback without shipping any
    /// external audio asset. One AudioSource and pre-rendered mono clips.
    /// </summary>
    public sealed class ProceduralAudio : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private readonly Dictionary<AudioCue, AudioClip> _clips = new Dictionary<AudioCue, AudioClip>();
        private AudioSource _source;
        private System.Random _random;
        public bool IsMuted { get; private set; }

        public void Initialize()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.8f;
            _random = new System.Random(90125);

            _clips[AudioCue.Click] = MakeTone("click", 0.045f, t => Mathf.Sin(t * 950f * Mathf.PI * 2f) * Exp(t, 0.045f, 0.045f) * 0.3f);
            _clips[AudioCue.Build] = MakeTone("build", 0.22f, t => Sum(t,
                (0.00f, 0.09f, 330f, 0.36f), (0.08f, 0.13f, 495f, 0.34f)));
            _clips[AudioCue.Upgrade] = MakeTone("upgrade", 0.36f, t => Sum(t,
                (0.00f, 0.10f, 523f, 0.30f), (0.09f, 0.11f, 659f, 0.32f), (0.19f, 0.16f, 784f, 0.34f)));
            _clips[AudioCue.Deny] = MakeTone("deny", 0.18f, t => Sum(t,
                (0.00f, 0.12f, 155f, 0.32f), (0.05f, 0.10f, 130f, 0.25f)));
            _clips[AudioCue.Bow] = MakeNoiseTone("bow", 0.11f, (t, noise) =>
                (Mathf.Sin(t * (480f - 210f * t / 0.11f) * Mathf.PI * 2f) * 0.26f + noise * 0.24f) * Exp(t, 0.09f, 0.1f));
            _clips[AudioCue.Magic] = MakeTone("magic", 0.30f, t =>
                (Mathf.Sin(t * (760f - 560f * t / 0.3f) * Mathf.PI * 2f) * 0.30f
                 + Mathf.Sin(t * (1520f - 1100f * t / 0.3f) * Mathf.PI * 2f) * 0.13f) * Exp(t, 0.22f, 0.25f));
            _clips[AudioCue.Hit] = MakeNoiseTone("hit", 0.085f,
                (t, noise) => noise * 0.30f * Exp(t, 0.04f, 0.09f) + Mathf.Sin(t * 140f * Mathf.PI * 2f) * 0.18f * Exp(t, 0.05f, 0.08f));
            _clips[AudioCue.Coin] = MakeTone("coin", 0.20f, t => Sum(t,
                (0.00f, 0.07f, 1320f, 0.27f), (0.07f, 0.12f, 1760f, 0.27f)));
            _clips[AudioCue.Horn] = MakeTone("horn", 0.62f, t =>
                (Mathf.Sin(t * (174f + 4f * Mathf.Sin(t * 22f)) * Mathf.PI * 2f) * 0.34f
                 + Mathf.Sin(t * 349f * Mathf.PI * 2f) * 0.15f) * Exp(t, 0.52f, 0.22f) * Mathf.Min(1f, t / 0.04f));
            _clips[AudioCue.PortalHit] = MakeNoiseTone("portal_hit", 0.30f, (t, noise) =>
                (Mathf.Sin(t * (120f - 34f * t / 0.3f) * Mathf.PI * 2f) * 0.42f + noise * 0.20f) * Exp(t, 0.18f, 0.32f));
            _clips[AudioCue.Victory] = MakeTone("victory", 0.95f, t => Sum(t,
                (0.00f, 0.30f, 392f, 0.28f), (0.15f, 0.30f, 523f, 0.29f), (0.30f, 0.32f, 659f, 0.30f), (0.45f, 0.48f, 784f, 0.32f)));
            _clips[AudioCue.Defeat] = MakeTone("defeat", 1.0f, t => Sum(t,
                (0.00f, 0.34f, 330f, 0.28f), (0.20f, 0.34f, 247f, 0.28f), (0.42f, 0.56f, 165f, 0.32f)));
        }

        public void Play(AudioCue cue, float volume = 1f)
        {
            if (IsMuted || _source == null)
            {
                return;
            }

            if (_clips.TryGetValue(cue, out AudioClip clip) && clip != null)
            {
                _source.PlayOneShot(clip, Mathf.Clamp(volume, 0f, 1.5f));
            }
        }

        public bool ToggleMuted()
        {
            IsMuted = !IsMuted;
            if (IsMuted && _source != null)
            {
                _source.Stop();
            }

            return IsMuted;
        }

        private delegate float SampleFunction(float time);

        private AudioClip MakeTone(string name, float duration, SampleFunction function)
        {
            return MakeClip(name, duration, (t, noise) => function(t));
        }

        private AudioClip MakeNoiseTone(string name, float duration, Func<float, float, float> function)
        {
            return MakeClip(name, duration, function);
        }

        private AudioClip MakeClip(string name, float duration, Func<float, float, float> function)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(duration * SampleRate));
            float[] samples = new float[count];
            float lowNoise = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(_random.NextDouble() * 2.0 - 1.0);
                lowNoise = Mathf.Lerp(lowNoise, white, 0.35f);
                float value = function(t, lowNoise);
                // Short fade-in/out prevents click artifacts at the buffer edges.
                float fade = Mathf.Min(1f, t / 0.006f) * Mathf.Clamp01((duration - t) / 0.012f);
                samples[i] = Mathf.Clamp(value * fade, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Exp(float t, float tau, float total)
        {
            return Mathf.Clamp01(1f - t / Mathf.Max(0.001f, total)) * Mathf.Exp(-t / Mathf.Max(0.001f, tau));
        }

        private static float Sum(float t, params (float start, float length, float frequency, float amplitude)[] voices)
        {
            float sum = 0f;
            for (int i = 0; i < voices.Length; i++)
            {
                var v = voices[i];
                float local = t - v.start;
                if (local < 0f || local > v.length)
                {
                    continue;
                }

                float envelope = Mathf.Sin(Mathf.Clamp01(local / v.length) * Mathf.PI);
                sum += Mathf.Sin(t * v.frequency * Mathf.PI * 2f) * v.amplitude * envelope;
            }

            return sum;
        }
    }
}
