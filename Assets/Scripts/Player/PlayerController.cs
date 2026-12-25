using UnityEngine;

/// <summary>Old-input third-person player and vehicle enter/exit contract.</summary>
public sealed class PlayerController : MonoBehaviour
{
    public float Speed = 3.2f;
    public float RunSpeed = 6.2f;
    public float JumpHeight = 1.15f;
    public Humanoid Humanoid;
    public CharacterController Controller;
    public CameraRig CameraRig;
    public PlayerCombat Combat;
    public CarControl CurrentVehicle { get; private set; }
    public Interact FocusedInteract { get; private set; }

    private float verticalVelocity;

    private void Awake()
    {
        Controller = GetComponent<CharacterController>();
        if (Controller == null)
        {
            Controller = gameObject.AddComponent<CharacterController>();
        }
        Controller.height = 1.8f;
        Controller.radius = 0.35f;
        Controller.center = new Vector3(0f, 0.9f, 0f);
        if (Humanoid == null)
        {
            Humanoid = GetComponent<Humanoid>();
        }
        if (Combat == null)
        {
            Combat = gameObject.AddComponent<PlayerCombat>();
        }
    }

    private void Start()
    {
        if (Humanoid == null)
        {
            Humanoid = gameObject.AddComponent<Humanoid>();
        }
        Humanoid.Build();
        if (CameraRig == null)
        {
            CameraRig = gameObject.AddComponent<CameraRig>();
        }
        CameraRig.Target = transform;
    }

    public static PlayerController Create(Transform parent, Vector3 position)
    {
        var obj = new GameObject("Player");
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        obj.AddComponent<CharacterController>();
        Humanoid humanoid = obj.AddComponent<Humanoid>();
        humanoid.Variant = HumanoidVariant.Civilian;
        humanoid.Build();
        PlayerController player = obj.AddComponent<PlayerController>();
        player.Humanoid = humanoid;
        CameraRig rig = obj.AddComponent<CameraRig>();
        rig.Target = obj.transform;
        player.CameraRig = rig;
        CreateCameraIfNeeded();
        return player;
    }

    private static void CreateCameraIfNeeded()
    {
        Camera camera = Camera.main;
        if (camera != null)
        {
            return;
        }
        var cameraObject = new GameObject("ThirdPersonCamera");
        cameraObject.tag = "MainCamera";
        cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
    }

    private void Update()
    {
        UpdateFocus();
        if (Input.GetKeyDown(KeyCode.F12) && Game.I != null)
        {
            Game.I.TogglePhone();
        }
        if (Game.I != null && Game.I.Jail != null && Game.I.Jail.IsJailed)
        {
            if (Humanoid != null)
            {
                Humanoid.Speed = 0f;
                Humanoid.Running = false;
            }
            return;
        }
        if (CurrentVehicle != null)
        {
            // Keep the player anchor with the vehicle for jobs, FSB distance
            // checks and the camera while the CharacterController is disabled.
            transform.position = CurrentVehicle.transform.position + Vector3.up * 0.2f;
            if (Input.GetKeyDown(KeyCode.Q))
            {
                ExitVehicle();
                return;
            }
            if (Input.GetKeyDown(KeyCode.E))
            {
                // E is context-sensitive while driving: use a nearby stop,
                // door or counter first; Q always exits the vehicle.
                if (!TryInteract())
                {
                    ExitVehicle();
                }
            }
            return;
        }

        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        input = Vector2.ClampMagnitude(input, 1f);
        float yaw = CameraRig == null ? 0f : CameraRig.Yaw;
        Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);
        if (direction.sqrMagnitude > 1f)
        {
            direction.Normalize();
        }
        bool running = Input.GetKey(KeyCode.LeftShift) && input.y > 0.1f;
        float speed = running ? RunSpeed : Speed;
        if (direction.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 12f);
        }

        verticalVelocity -= 9.81f * Time.deltaTime;
        if (Controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
        if (Controller.isGrounded && Input.GetKeyDown(KeyCode.Space))
        {
            verticalVelocity = Mathf.Sqrt(2f * JumpHeight * 9.81f);
        }
        Controller.Move((direction * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        if (Humanoid != null)
        {
            Humanoid.Speed = direction.magnitude * speed;
            Humanoid.Running = running;
        }
        if (Input.GetKeyDown(KeyCode.E))
        {
            TryInteract();
        }
    }

    private void UpdateFocus()
    {
        FocusedInteract = FindBestInteraction();
    }

    private Interact FindBestInteraction()
    {
        Interact best = null;
        float bestDistance = float.MaxValue;
        foreach (Interact item in FindObjectsOfType<Interact>())
        {
            if (item == null || !item.enabled || !item.gameObject.activeInHierarchy || !item.HasHandler)
            {
                continue;
            }
            // The car's own enter/exit point must not swallow E when the
            // player is driving up to a job stop or a showroom counter.
            if (CurrentVehicle != null && item.transform == CurrentVehicle.transform)
            {
                continue;
            }
            float distance = Vector3.Distance(transform.position, item.transform.position);
            if (distance <= item.Radius && distance < bestDistance)
            {
                best = item;
                bestDistance = distance;
            }
        }
        return best;
    }

    public bool TryInteract()
    {
        Interact best = FindBestInteraction();
        if (best != null)
        {
            best.InteractWith(this);
            FocusedInteract = null;
            return true;
        }
        return false;
    }

    public void EnterVehicle(CarControl car)
    {
        if (car == null || CurrentVehicle != null)
        {
            return;
        }
        CurrentVehicle = car;
        car.SetPlayerDriven(true);
        Controller.enabled = false;
        if (Humanoid != null)
        {
            Humanoid.SetPose("");
            Humanoid.Speed = 0f;
            Humanoid.Running = false;
            Humanoid.SetVisible(false);
        }
        if (CameraRig != null)
        {
            CameraRig.Target = car.transform;
        }
        Notify.Show("Q — выйти из машины. E — действие рядом. Space — тормоз, Shift — дрифт.");
    }

    public void ExitVehicle()
    {
        if (CurrentVehicle == null)
        {
            return;
        }
        CarControl car = CurrentVehicle;
        Vector3 exit = car.transform.position + car.transform.right * (car.Profile.Width * 0.5f + 0.65f) + Vector3.up * 0.15f;
        transform.position = exit;
        CurrentVehicle = null;
        car.SetPlayerDriven(false);
        Controller.enabled = true;
        if (Humanoid != null)
        {
            Humanoid.SetPose("");
            Humanoid.SetVisible(true);
        }
        if (CameraRig != null)
        {
            CameraRig.Target = transform;
        }
    }

    public void TakeDamage(float amount)
    {
        if (Game.I != null)
        {
            Game.I.Damage(amount);
        }
    }
}
