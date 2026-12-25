using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    public enum Sfx { Click, Hit, Money, Buy, Error, Siren, Door }

    /// <summary>
    /// Весь звук синтезируется кодом (без внешних файлов): двигатель, сирена, удары, касса.
    /// </summary>
    public class Sound : MonoBehaviour
    {
        public static Sound I;

        AudioSource engineSrc;
        AudioSource sirenSrc;
        AudioSource sfxSrc;

        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();

        const int Rate = 22050;

        void Awake()
        {
            I = this;

            engineSrc = gameObject.AddComponent<AudioSource>();
            engineSrc.clip = MakeEngine();
            engineSrc.loop = true;
            engineSrc.volume = 0f;
            engineSrc.playOnAwake = false;
            engineSrc.spatialBlend = 0f;
            engineSrc.Play();

            sirenSrc = gameObject.AddComponent<AudioSource>();
            sirenSrc.clip = MakeSiren();
            sirenSrc.loop = true;
            sirenSrc.volume = 0f;
            sirenSrc.playOnAwake = false;
            sirenSrc.spatialBlend = 0f;
            sirenSrc.Play();

            sfxSrc = gameObject.AddComponent<AudioSource>();
            sfxSrc.playOnAwake = false;
            sfxSrc.spatialBlend = 0f;

            clips[Sfx.Click] = Make("click", 0.06f, t => Mathf.Sin(2f * Mathf.PI * 1400f * t) * Mathf.Exp(-t * 55f) * 0.5f);
            clips[Sfx.Hit] = Make("hit", 0.22f, t => (Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 57f * t) * 0.5f) * Mathf.Exp(-t * 18f));
            clips[Sfx.Money] = Make("money", 0.45f, t =>
            {
                float f = t < 0.12f ? 880f : 1320f;
                return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 9f) * 0.45f;
            });
            clips[Sfx.Buy] = Make("buy", 0.3f, t => Mathf.Sin(2f * Mathf.PI * (520f + 600f * t) * t) * Mathf.Exp(-t * 10f) * 0.4f);
            clips[Sfx.Error] = Make("error", 0.25f, t => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 180f * t)) * Mathf.Exp(-t * 12f) * 0.25f);
            clips[Sfx.Door] = Make("door", 0.35f, t => (Mathf.Sin(2f * Mathf.PI * 70f * t) + Mathf.Sin(2f * Mathf.PI * 130f * t) * 0.5f) * Mathf.Exp(-t * 14f) * 0.5f);
            clips[Sfx.Siren] = MakeSiren();
        }

        static AudioClip Make(string name, float seconds, System.Func<float, float> gen)
        {
            int n = Mathf.Max(16, Mathf.RoundToInt(seconds * Rate));
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                data[i] = Mathf.Clamp(gen(t), -1f, 1f);
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Двигатель: пилообразный тон 45 Гц с гармоникой, ровно 45 периодов на секунду — петля без щелчка.</summary>
        static AudioClip MakeEngine()
        {
            return Make("engine", 1f, t =>
            {
                float ph = t * 45f;
                float saw = 2f * (ph - Mathf.Floor(ph + 0.5f));
                float harm = Mathf.Sin(2f * Mathf.PI * ph * 2f) * 0.35f;
                float harm3 = Mathf.Sin(2f * Mathf.PI * ph * 3f) * 0.18f;
                float noise = Mathf.Sin(2f * Mathf.PI * 310f * t) * 0.05f;
                return saw * 0.32f + harm + harm3 + noise;
            });
        }

        /// <summary>Сирена: непрерывная фаза, чтобы не было щелчков при переключении тона.</summary>
        static AudioClip MakeSiren()
        {
            int n = Rate * 2;
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = (Mathf.Repeat(t, 0.8f) < 0.4f) ? 720f : 960f;
                phase += 2f * Mathf.PI * f / Rate;
                data[i] = Mathf.Sin(phase) * 0.35f;
            }
            var clip = AudioClip.Create("siren", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Play(Sfx s, float volume = 0.7f)
        {
            AudioClip c;
            if (clips.TryGetValue(s, out c) && c != null && sfxSrc != null)
                sfxSrc.PlayOneShot(c, Mathf.Clamp01(volume));
        }

        public static void PlaySfx(Sfx s, float volume = 0.7f)
        {
            if (I != null) I.Play(s, volume);
        }

        void Update()
        {
            var g = Game.I;
            if (g == null) return;

            float targetVol = 0f;
            float targetPitch = 1f;

            if (g.PlayerCar != null)
            {
                float speed = Mathf.Clamp01(g.PlayerCar.SpeedKph / 170f);
                targetVol = 0.18f + speed * 0.34f;
                targetPitch = 0.75f + speed * 1.15f;
            }
            else if (g.Health <= 0f) targetVol = 0f;

            if (engineSrc != null)
            {
                engineSrc.volume = Mathf.Lerp(engineSrc.volume, targetVol, Time.deltaTime * 5f);
                engineSrc.pitch = Mathf.Lerp(engineSrc.pitch, targetPitch, Time.deltaTime * 4f);
            }
            if (sirenSrc != null)
            {
                float sirenTarget = g.Chased ? 0.16f : 0f;
                sirenSrc.volume = Mathf.Lerp(sirenSrc.volume, sirenTarget, Time.deltaTime * 2f);
            }
        }
    }
}
