using UnityEngine;

/// <summary>WheelCollider vehicle physics, player entry and AI driving contract.</summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class CarControl : MonoBehaviour
{
    public CarProfile Profile;
    public CarVisual Visual;
    public bool PlayerDriven;
    public bool DisplayOnly;
    public bool CanEnter = true;
    public float SpeedKph;
    public float AIThrottle;
    public float AISteer;

    private Rigidbody body;
    private GameObject physicsWheels;
    private readonly WheelCollider[] wheelColliders = new WheelCollider[4];
    private bool initialized;
    private bool stopped;
    private float wheelSpin;
    private float smoothedSteer;
    private float lastCollisionDamage;
    private bool interactionAdded;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (body == null)
        {
            body = gameObject.AddComponent<Rigidbody>();
        }
    }

    private void Start()
    {
        if (!initialized)
        {
            Initialize();
        }
    }

    public void Initialize(CarProfile profile = null)
    {
        if (profile != null)
        {
            Profile = profile;
        }
        if (Profile == null)
        {
            Profile = new CarProfile();
        }
        if (Visual == null)
        {
            Visual = GetComponent<CarVisual>();
            if (Visual == null)
            {
                Visual = gameObject.AddComponent<CarVisual>();
            }
        }
        Visual.Profile = Profile;
        if (Visual.paint == null)
        {
            Visual.paint = Art.Solid(Profile.Paint);
        }
        Visual.Build();
        SetupPhysics();
        initialized = true;
        if (!interactionAdded)
        {
            interactionAdded = true;
            AddInteraction();
        }
    }

    public static CarControl Create(CarProfile profile, Transform parent, Vector3 position)
    {
        if (profile == null)
        {
            profile = new CarProfile();
        }
        var obj = new GameObject("Car_" + profile.Style);
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        CarControl control = obj.AddComponent<CarControl>();
        control.Profile = profile;
        CarVisual visual = obj.AddComponent<CarVisual>();
        visual.Profile = profile;
        visual.paint = Art.Solid(profile.Paint);
        control.Visual = visual;
        control.Initialize();
        return control;
    }

    public void SetPlayerDriven(bool value)
    {
        PlayerDriven = value;
        if (value)
        {
            stopped = false;
            AIThrottle = 0f;
            AISteer = 0f;
        }
        if (Visual != null)
        {
            // Do not show the lightweight capsule placeholder as a driver.
            Visual.SetDriverVisible(false);
        }
    }

    public void Stop()
    {
        stopped = true;
        AIThrottle = 0f;
        AISteer = 0f;
        if (body != null)
        {
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        for (int i = 0; i < wheelColliders.Length; i++)
        {
            if (wheelColliders[i] != null)
            {
                wheelColliders[i].brakeTorque = 10000f;
                wheelColliders[i].motorTorque = 0f;
            }
        }
    }

    public void Resume()
    {
        stopped = false;
    }

    public void SetDisplayOnly(bool value)
    {
        DisplayOnly = value;
        CanEnter = !value;
        Interact interact = GetComponent<Interact>();
        if (interact != null)
        {
            interact.Prompt = value ? "E — осмотреть машину" : "E — сесть в машину";
        }
    }

    private void AddInteraction()
    {
        Interact interact = GetComponent<Interact>();
        if (interact == null)
        {
            interact = gameObject.AddComponent<Interact>();
        }
        interact.Prompt = DisplayOnly ? "E — осмотреть машину" : "E — сесть в машину";
        interact.Radius = Mathf.Max(3.2f, Profile.Length * 0.62f);
        interact.Interacted += delegate(PlayerController player)
        {
            if (player == null)
            {
                return;
            }
            if (player.CurrentVehicle == this)
            {
                player.ExitVehicle();
            }
            else if (player.CurrentVehicle == null && CanEnter)
            {
                player.EnterVehicle(this);
            }
            else if (!CanEnter)
            {
                Notify.Show(DisplayOnly
                    ? "Выставочная машина доступна для осмотра; покупка — через каталог."
                    : "Эта машина недоступна для вождения.");
            }
        };
    }

    private void SetupPhysics()
    {
        if (Profile == null)
        {
            Profile = new CarProfile();
        }
        if (body == null)
        {
            body = GetComponent<Rigidbody>();
        }
        if (body == null)
        {
            body = gameObject.AddComponent<Rigidbody>();
        }
        body.mass = Profile.Style == CarStyle.Bus ? 9000f : Profile.Style == CarStyle.Suv || Profile.Style == CarStyle.Pickup ? 1900f : 1300f;
        body.drag = 0.08f;
        body.angularDrag = 0.45f;
        body.centerOfMass = new Vector3(0f, Profile.WheelRadius * 0.65f, 0f);
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null)
        {
            box = gameObject.AddComponent<BoxCollider>();
        }
        box.size = new Vector3(Profile.Width, Profile.Height, Profile.Length);
        box.center = new Vector3(0f, Profile.WheelRadius + Profile.Height * 0.5f, 0f);

        float x = Profile.Width * 0.5f - Profile.WheelWidth * 0.5f;
        float z = Profile.Length * (Profile.Style == CarStyle.Bus ? 0.36f : 0.32f);
        Vector3[] positions =
        {
            new Vector3(-x, Profile.WheelRadius, z),
            new Vector3(x, Profile.WheelRadius, z),
            new Vector3(-x, Profile.WheelRadius, -z),
            new Vector3(x, Profile.WheelRadius, -z)
        };
        // Unity's car tutorial uses separate child objects for the four wheel
        // colliders under one car Rigidbody.  Reuse them after domain reload.
        foreach (WheelCollider oldWheel in GetComponents<WheelCollider>())
        {
            oldWheel.enabled = false;
        }
        if (physicsWheels == null)
        {
            Transform existing = transform.Find("Physics_Wheels");
            physicsWheels = existing != null ? existing.gameObject : null;
        }
        if (physicsWheels == null)
        {
            physicsWheels = new GameObject("Physics_Wheels");
            physicsWheels.transform.SetParent(transform, false);
            physicsWheels.transform.localPosition = Vector3.zero;
            physicsWheels.transform.localRotation = Quaternion.identity;
        }
        for (int i = 0; i < 4; i++)
        {
            string wheelName = "WheelCollider_" + i;
            Transform wheelTransform = physicsWheels.transform.Find(wheelName);
            GameObject wheelObject = wheelTransform != null
                ? wheelTransform.gameObject
                : new GameObject(wheelName);
            if (wheelTransform == null)
            {
                wheelObject.transform.SetParent(physicsWheels.transform, false);
            }
            wheelObject.transform.localPosition = positions[i];
            wheelObject.transform.localRotation = Quaternion.identity;
            WheelCollider wheel = wheelObject.GetComponent<WheelCollider>();
            if (wheel == null)
            {
                wheel = wheelObject.AddComponent<WheelCollider>();
            }
            if (wheel == null)
            {
                wheelColliders[i] = null;
                Debug.LogError("CarControl: could not create WheelCollider_" + i + " on " + name + ".", this);
                continue;
            }
            wheel.enabled = true;
            wheelColliders[i] = wheel;
            wheel.center = Vector3.zero;
            wheel.radius = Profile.WheelRadius;
            wheel.suspensionDistance = Profile.WheelRadius * 0.65f;
            wheel.suspensionSpring = new JointSpring
            {
                spring = Profile.Style == CarStyle.Bus ? 55000f : 32000f,
                damper = Profile.Style == CarStyle.Bus ? 4500f : 3000f,
                targetPosition = 0f
            };
            wheel.mass = Profile.Style == CarStyle.Bus ? 80f : 25f;
            SetFriction(wheel, true, 2.4f, 1.0f);
            SetFriction(wheel, false, 2.8f, 1.2f);
        }
    }

    private void Update()
    {
        if (!initialized || body == null)
        {
            return;
        }
        float forwardSpeed = Vector3.Dot(body.velocity, transform.forward);
        SpeedKph = Mathf.Abs(forwardSpeed) * 3.6f;
        float targetSteer = PlayerDriven ? Input.GetAxisRaw("Horizontal") : AISteer;
        smoothedSteer = Mathf.Lerp(smoothedSteer, targetSteer, 1f - Mathf.Exp(-10f * Time.deltaTime));
        wheelSpin += forwardSpeed / Mathf.Max(0.1f, Profile.WheelRadius) * Time.deltaTime * Mathf.Rad2Deg;
        if (Visual != null)
        {
            float speedSteer = smoothedSteer * Profile.SteeringAngle * Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(SpeedKph / 120f));
            for (int i = 0; i < 4; i++)
            {
                Visual.SetWheelPose(i, wheelSpin, speedSteer);
            }
        }
        if (PlayerDriven && SpeedKph > 1f && Sound != null)
        {
            Sound.Engine(SpeedKph);
        }
    }

    private Sound Sound
    {
        get { return Game.I == null ? null : Game.I.Sound; }
    }

    private void FixedUpdate()
    {
        if (!initialized || body == null)
        {
            return;
        }
        if (stopped)
        {
            for (int i = 0; i < wheelColliders.Length; i++)
            {
                if (wheelColliders[i] != null)
                {
                    wheelColliders[i].motorTorque = 0f;
                    wheelColliders[i].brakeTorque = 10000f;
                }
            }
            return;
        }
        bool phoneOpen = Game.I != null && Game.I.Phone != null && Game.I.Phone.Visible;
        float throttle = PlayerDriven && !phoneOpen ? Input.GetAxisRaw("Vertical") : PlayerDriven ? 0f : AIThrottle;
        float steer = PlayerDriven && !phoneOpen ? Input.GetAxisRaw("Horizontal") : PlayerDriven ? 0f : AISteer;
        bool brake = PlayerDriven && !phoneOpen && Input.GetKey(KeyCode.Space);
        bool drift = PlayerDriven && !phoneOpen && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        float forwardSpeed = Vector3.Dot(body.velocity, transform.forward);
        float maxSpeed = Profile.MaxSpeedKph / 3.6f;

        for (int i = 0; i < wheelColliders.Length; i++)
        {
            WheelCollider wheel = wheelColliders[i];
            if (wheel == null)
            {
                continue;
            }
            float speedSteer = steer * Profile.SteeringAngle * Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(SpeedKph / 120f));
            wheel.steerAngle = i < 2 ? speedSteer : 0f;
            float motor = 0f;
            if (throttle > 0f && forwardSpeed < maxSpeed)
            {
                motor = throttle * Profile.Acceleration * body.mass * (i < 2 ? 0.35f : 0.65f);
            }
            else if (throttle < 0f && forwardSpeed > -12f)
            {
                // Reverse only after the car has nearly stopped; while moving
                // forward the same input acts as a gentle engine brake.
                float reverseFactor = forwardSpeed > 1f ? 0.35f : 0.55f;
                motor = throttle * Profile.Acceleration * body.mass * reverseFactor;
            }
            wheel.motorTorque = motor;
            wheel.brakeTorque = brake ? Profile.BrakeForce * body.mass : drift && i >= 2 ? body.mass * 1.5f : 0f;
            SetFriction(wheel, true, drift ? 1.2f : 2.4f, 1.0f);
            SetFriction(wheel, false, drift ? 0.45f : 2.8f, drift ? 0.35f : 1.2f);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!PlayerDriven || body == null || Time.time - lastCollisionDamage < 0.5f)
        {
            return;
        }
        float impact = collision.relativeVelocity.magnitude;
        if (impact > 8f && Game.I != null && Game.I.Player != null)
        {
            lastCollisionDamage = Time.time;
            Game.I.Player.TakeDamage(Mathf.Clamp((impact - 8f) * 2.5f, 1f, 35f));
        }
    }

    private static void SetFriction(WheelCollider wheel, bool forward, float extremum, float asymptote)
    {
        WheelFrictionCurve curve = forward ? wheel.forwardFriction : wheel.sidewaysFriction;
        curve.extremumSlip = 1.0f;
        curve.extremumValue = extremum;
        curve.asymptoteSlip = 2.0f;
        curve.asymptoteValue = asymptote;
        if (forward)
        {
            wheel.forwardFriction = curve;
        }
        else
        {
            wheel.sidewaysFriction = curve;
        }
    }
}
