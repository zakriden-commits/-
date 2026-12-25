using System.Collections.Generic;
using UnityEngine;

/// <summary>Tiny synthesized audio bank, suitable for Built-in RP without audio assets.</summary>
public sealed class Sound : MonoBehaviour
{
    private const int SampleRate = 22050;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private AudioSource source;
    private AudioSource engineSource;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        engineSource = gameObject.AddComponent<AudioSource>();
        engineSource.playOnAwake = false;
        engineSource.loop = true;
    }

    public void PlayTone(float frequency = 440f, float duration = 0.08f, float volume = 0.18f)
    {
        if (source == null)
        {
            return;
        }
        string key = frequency.ToString("0.##") + "_" + duration.ToString("0.###");
        AudioClip clip;
        if (!clips.TryGetValue(key, out clip))
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float envelope = Mathf.Min(1f, (count - i) / 300f);
                samples[i] = Mathf.Sin(t * frequency * Mathf.PI * 2f) * envelope * 0.35f;
            }
            clip = AudioClip.Create("Ataginsk_tone_" + key, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            clips[key] = clip;
        }
        source.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    public void Engine(float speedKph)
    {
        if (engineSource == null)
        {
            return;
        }
        if (engineSource.clip == null)
        {
            const int count = SampleRate / 2;
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float phase = (float)i / count;
                samples[i] = (phase * 2f - 1f) * 0.16f;
            }
            engineSource.clip = AudioClip.Create("Ataginsk_engine", count, 1, SampleRate, false);
            engineSource.clip.SetData(samples, 0);
        }
        // AudioSource.pitch must remain finite.  Vehicle physics can transiently
        // produce NaN/Infinity on a bad frame; never pass that value to the
        // audio engine, and do not allow reverse speed to lower the pitch.
        float safeSpeed = float.IsNaN(speedKph) || float.IsInfinity(speedKph)
            ? 0f
            : Mathf.Max(0f, speedKph);
        engineSource.pitch = Mathf.Clamp(0.65f + safeSpeed / 180f, 0.65f, 2.2f);
        if (!engineSource.isPlaying)
        {
            engineSource.Play();
        }
    }

    public void StopEngine()
    {
        if (engineSource != null)
        {
            engineSource.Stop();
        }
    }
}
