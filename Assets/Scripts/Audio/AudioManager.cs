using System.Collections.Generic;
using UnityEngine;

namespace Nurmadog
{
    /// <summary>
    /// Звуковой менеджер сцены боя.
    /// Автоматически загружает клипы из Assets/Resources/Audio/*.ogg.
    /// Отсутствие клипа → один Debug.LogWarning в Console, игра продолжается.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Clips (assign or auto-load from Resources/Audio/)")]
        [SerializeField] private AudioClip whooshClip;
        [SerializeField] private AudioClip hitLightClip;
        [SerializeField] private AudioClip hitHeavyClip;
        [SerializeField] private AudioClip breatheLoopClip;
        [SerializeField] private AudioClip knockdownThudClip;
        [SerializeField] private AudioClip gongStartClip;
        [SerializeField] private AudioClip gongEndClip;

        [Header("Volumes")]
        [SerializeField] private float whooshVolume = 0.6f;
        [SerializeField] private float hitVolume = 0.9f;
        [SerializeField] private float breatheVolume = 0.35f;
        [SerializeField] private float knockdownVolume = 0.9f;
        [SerializeField] private float gongVolume = 1.0f;

        private AudioSource _master;
        private AudioSource _breathingSource;
        private readonly HashSet<int> _breathingOwners = new HashSet<int>();
        private bool _warningLogged;

        private void Awake()
        {
            Instance = this;
            EnsureSources();
        }

        private void Start()
        {
            AutoAssignFromResources();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            StopBreathingLoop();
        }

        private void EnsureSources()
        {
            if (_master == null)
            {
                _master = gameObject.AddComponent<AudioSource>();
                _master.playOnAwake = false;
                _master.spatialBlend = 0f;
            }
            if (_breathingSource == null)
            {
                _breathingSource = gameObject.AddComponent<AudioSource>();
                _breathingSource.playOnAwake = false;
                _breathingSource.loop = true;
                _breathingSource.spatialBlend = 0f;
            }
        }

        private void AutoAssignFromResources()
        {
            if (_warningLogged) return;

            whooshClip = whooshClip != null ? whooshClip : Resources.Load<AudioClip>("Audio/whoosh");
            hitLightClip = hitLightClip != null ? hitLightClip : Resources.Load<AudioClip>("Audio/hit_light");
            hitHeavyClip = hitHeavyClip != null ? hitHeavyClip : Resources.Load<AudioClip>("Audio/hit_heavy");
            breatheLoopClip = breatheLoopClip != null ? breatheLoopClip : Resources.Load<AudioClip>("Audio/breathe_loop");
            knockdownThudClip = knockdownThudClip != null ? knockdownThudClip : Resources.Load<AudioClip>("Audio/knockdown_thud");
            gongStartClip = gongStartClip != null ? gongStartClip : Resources.Load<AudioClip>("Audio/gong_start");
            gongEndClip = gongEndClip != null ? gongEndClip : Resources.Load<AudioClip>("Audio/gong_end");

            int loaded = 0;
            if (whooshClip != null) loaded++;
            if (hitLightClip != null) loaded++;
            if (hitHeavyClip != null) loaded++;
            if (breatheLoopClip != null) loaded++;
            if (knockdownThudClip != null) loaded++;
            if (gongStartClip != null) loaded++;
            if (gongEndClip != null) loaded++;

            if (loaded == 0)
            {
                _warningLogged = true;
                Debug.LogWarning("[AudioManager] Ни один звуковой файл не найден. Добавьте .ogg файлы в Assets/Resources/Audio/ " +
                                 "(whoosh, hit_light, hit_heavy, breathe_loop, knockdown_thud, gong_start, gong_end) " +
                                 "или назначьте клипы в Inspector. Игра продолжится без звуков.");
            }
            else if (loaded < 7)
            {
                Debug.Log($"[AudioManager] Загружено звуков: {loaded}/7. Остальные молчат — проверьте Assets/Resources/Audio/.");
            }
        }

        // ---------- instance API ----------

        public void PlayOneShot(AudioClip clip, float volume)
        {
            if (clip == null) return;
            EnsureSources();
            _master.PlayOneShot(clip, volume);
        }

        public void SetBreathing(int fighterInstanceId, bool active)
        {
            if (active) _breathingOwners.Add(fighterInstanceId);
            else _breathingOwners.Remove(fighterInstanceId);

            EnsureSources();
            if (_breathingOwners.Count > 0)
            {
                if (breatheLoopClip == null)
                {
                    if (!_warningLogged)
                    {
                        _warningLogged = true;
                        Debug.LogWarning("[AudioManager] breathe_loop отсутствует — дыхание без звука.");
                    }
                    return;
                }
                if (_breathingSource.clip != breatheLoopClip)
                {
                    _breathingSource.clip = breatheLoopClip;
                    _breathingSource.volume = breatheVolume;
                    _breathingSource.loop = true;
                }
                if (!_breathingSource.isPlaying) _breathingSource.Play();
            }
            else
            {
                StopBreathingLoop();
            }
        }

        private void StopBreathingLoop()
        {
            if (_breathingSource == null) return;
            if (_breathingSource.isPlaying) _breathingSource.Stop();
        }

        // ---------- static API ----------

        public static void PlayWhoosh()
        {
            var i = Instance; if (i == null) return;
            i.PlayOneShot(i.whooshClip, i.whooshVolume);
        }

        public static void PlayHitLight()
        {
            var i = Instance; if (i == null) return;
            i.PlayOneShot(i.hitLightClip, i.hitVolume);
            if (i.hitHeavyClip != null && Random.value < 0.4f)
            {
                // лёгкая вариативность: иногда тяжелый тон
                i.PlayOneShot(i.hitHeavyClip, i.hitVolume * 0.7f);
            }
        }

        public static void PlayHitHeavy()
        {
            var i = Instance; if (i == null) return;
            i.PlayOneShot(i.hitHeavyClip != null ? i.hitHeavyClip : i.hitLightClip, i.hitVolume);
        }

        public static void PlayKnockdownThud()
        {
            var i = Instance; if (i == null) return;
            if (i.knockdownThudClip != null)
            {
                i.PlayOneShot(i.knockdownThudClip, i.knockdownVolume);
            }
            else if (i.hitLightClip != null)
            {
                i.PlayOneShot(i.hitLightClip, i.knockdownVolume * 1.1f);
            }
        }

        public static void PlayGongStart()
        {
            var i = Instance; if (i == null) return;
            i.PlayOneShot(i.gongStartClip != null ? i.gongStartClip : i.gongEndClip, i.gongVolume);
        }

        public static void PlayGongEnd()
        {
            var i = Instance; if (i == null) return;
            i.PlayOneShot(i.gongEndClip != null ? i.gongEndClip : i.gongStartClip, i.gongVolume);
        }

        public static void SetBreathing(int fighterInstanceId, bool active)
        {
            Instance?.SetBreathing(fighterInstanceId, active);
        }
    }
}
