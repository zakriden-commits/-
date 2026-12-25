using UnityEngine;

/// <summary>Runtime service locator for the code-built game.</summary>
public sealed class Game : MonoBehaviour
{
    public static Game I { get; private set; }

    public float Money = 1200f;
    public float HP = 100f;
    public PlayerController Player { get; private set; }
    public WorldBuilder World { get; private set; }
    public JobSystem Jobs { get; private set; }
    public FsbSystem Fsb { get; private set; }
    public JailSystem Jail { get; private set; }
    public Hud Hud { get; private set; }
    public PhoneUI Phone { get; private set; }
    public Sound Sound { get; private set; }

    private bool initialized;

    private void Awake()
    {
        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }
        I = this;
    }

    private void Start()
    {
        if (!initialized)
        {
            initialized = true;
            Initialize();
        }
    }

    public void Initialize()
    {
        Jobs = gameObject.AddComponent<JobSystem>();
        Fsb = gameObject.AddComponent<FsbSystem>();
        Jail = gameObject.AddComponent<JailSystem>();
        Sound = gameObject.AddComponent<Sound>();

        World = gameObject.AddComponent<WorldBuilder>();
        World.Build(transform);
        Player = World.Player;

        Hud = gameObject.AddComponent<Hud>();
        Phone = gameObject.AddComponent<PhoneUI>();

        Camera camera = Camera.main;
        if (camera != null && camera.GetComponent<PostFx>() == null)
        {
            camera.gameObject.AddComponent<PostFx>();
        }
        Notify.Show("Атагинский вокзал. F12 — телефон, E — действие.");
    }

    public bool Spend(float amount)
    {
        if (amount < 0f || Money < amount)
        {
            Notify.Show("Недостаточно денег.");
            return false;
        }
        Money -= amount;
        return true;
    }

    public void AddMoney(float amount)
    {
        if (amount > 0f)
        {
            Money += amount;
        }
    }

    public void Damage(float amount)
    {
        HP = Mathf.Clamp(HP - Mathf.Max(0f, amount), 0f, 100f);
    }

    public void TogglePhone()
    {
        if (Phone != null)
        {
            Phone.Toggle();
        }
    }

    private void OnDestroy()
    {
        if (I == this)
        {
            I = null;
        }
    }
}
