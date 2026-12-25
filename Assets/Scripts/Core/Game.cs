using UnityEngine;

namespace Ataginsk
{
    /// <summary>Глобальное состояние игрока и ссылки на системы.</summary>
    public class Game : MonoBehaviour
    {
        public static Game I;

        [Header("Системы")]
        public PlayerController Player;
        public CameraRig Cam;
        public Hud Hud;
        public PhoneUI Phone;
        public Notify Notify;
        public JobSystem Jobs;
        public FsbSystem Fsb;
        public JailSystem Jail;
        public WorldData World;

        [Header("Игрок")]
        public int Money = 8000;
        public float Health = 100f;
        public float MaxHealth = 100f;
        public bool HasPhone;
        public bool HasSim;
        public bool HasMask;
        public bool MaskOn;
        public int Medkits = 1;

        [Header("Розыск")]
        public float Heat;
        public float LastCrimeTime = -999f;
        public bool Chased;

        [Header("Мир")]
        public float ClockHours = 9f;
        public bool Cinematic;
        public bool InJail;
        public CarControl PlayerCar;
        public Transform CutsceneFocus;

        public bool PhoneOpen { get { return Phone != null && Phone.IsOpen; } }
        /// <summary>Игрок не может управлять персонажем (открыт телефон или идёт катсцена).</summary>
        public bool ControlLocked { get { return PhoneOpen || Cinematic; } }
        public int Wanted { get { return Mathf.Clamp(Mathf.FloorToInt(Heat + 0.001f), 0, 4); } }
        public bool InCar { get { return PlayerCar != null; } }

        public string ClockString
        {
            get
            {
                int h = Mathf.FloorToInt(ClockHours) % 24;
                int m = Mathf.FloorToInt((ClockHours - Mathf.Floor(ClockHours)) * 60f);
                return (h < 10 ? "0" : "") + h + ":" + (m < 10 ? "0" : "") + m;
            }
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
        }

        void Update()
        {
            ClockHours += Time.deltaTime * (24f / 1200f); // сутки за 20 минут реального времени
            if (ClockHours >= 24f) ClockHours -= 24f;

            // затухание розыска
            if (Heat > 0f && !Chased && Time.time - LastCrimeTime > 20f)
                Heat = Mathf.Max(0f, Heat - Time.deltaTime * 0.08f);

            if (Input.GetKeyDown(KeyCode.F12) || Input.GetKeyDown(KeyCode.BackQuote))
            {
                if (Phone != null && !Cinematic && !InJail) Phone.Toggle();
            }
            if (Input.GetKeyDown(KeyCode.Escape) && PhoneOpen) Phone.Close();

            bool free = !ControlLocked;
            Cursor.lockState = free ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !free;
        }

        // ───────────────────────────────────────────────────────── деньги и здоровье

        public void Earn(int amount, string reason)
        {
            Money += amount;
            Sound.PlaySfx(Sfx.Money, 0.45f);
            if (Notify != null) Notify.Show("+" + amount + " ₽" + (string.IsNullOrEmpty(reason) ? "" : "  (" + reason + ")"), 3f, new Color(0.55f, 1f, 0.6f));
        }

        public bool Spend(int amount, string item)
        {
            if (Money < amount)
            {
                Sound.PlaySfx(Sfx.Error, 0.4f);
                if (Notify != null) Notify.Show("Недостаточно денег: нужно " + amount + " ₽", 3f, new Color(1f, 0.55f, 0.45f));
                return false;
            }
            Money -= amount;
            Sound.PlaySfx(Sfx.Buy, 0.5f);
            if (Notify != null) Notify.Show("Куплено: " + item + "  (-" + amount + " ₽)", 3f, new Color(1f, 0.9f, 0.5f));
            return true;
        }

        public void Damage(float amount, string cause)
        {
            if (InJail || Health <= 0f) return;
            Health -= amount;
            if (Hud != null) Hud.HitFlash();
            if (Health <= 0f)
            {
                Health = 0f;
                RespawnInHospital();
            }
            else if (Notify != null && !string.IsNullOrEmpty(cause))
            {
                Notify.Show("-" + Mathf.RoundToInt(amount) + " HP  (" + cause + ")", 2f, new Color(1f, 0.45f, 0.4f));
            }
        }

        public void Heal(float amount)
        {
            Health = Mathf.Min(MaxHealth, Health + amount);
        }

        void RespawnInHospital()
        {
            Health = MaxHealth;
            Money = Mathf.Max(0, Money - 500);
            Heat = 0f;
            Chased = false;
            if (Fsb != null) Fsb.StandDown();
            if (PlayerCar != null && Player != null) Player.ExitCar(true);
            if (Player != null && World != null) Player.Teleport(World.Hospital);
            if (Notify != null) Notify.Show("Вас подлатали в больнице. Штраф 500 ₽", 4f, new Color(1f, 0.7f, 0.5f));
        }

        public void Crime(float severity)
        {
            LastCrimeTime = Time.time;
            float k = MaskOn ? 0.55f : 1f;
            Heat = Mathf.Min(4f, Heat + severity * k);
            if (Fsb != null) Fsb.OnCrime(severity * k);
        }

        public void ClearWanted()
        {
            Heat = 0f;
            Chased = false;
            if (Fsb != null) Fsb.StandDown();
        }
    }
}
