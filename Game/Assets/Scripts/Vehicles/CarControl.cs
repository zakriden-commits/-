using UnityEngine;

/// <summary>WheelCollider based vehicle physics and old Input Manager controls.</summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class CarControl : MonoBehaviour
{
    public CarProfile Profile;
    public CarVisual Visual;
    public bool PlayerDriven;
    public float SpeedKph;
    public float AIThrottle;
    public float AISteer;

    private Rigidbody body;
    private GameObject physicsWheels;
    private readonly WheelCollider[] wheelColliders = new WheelCollider[4];
    private bool initialized;
    private bool stopped;
    private float wheelSpin;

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
        }
        if (Visual != null)
        {
            Visual.SetDriverVisible(!value);
        }
    }

    public void Stop()
    {
        stopped = true;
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
        // A WheelCollider cannot be duplicated on the car root. Use one child
        // object per wheel, all under the same Rigidbody as the car.
        foreach (WheelCollider oldWheel in GetComponents<WheelCollider>())
        {
            oldWheel.enabled = false;
        }
        if (physicsWheels == null)
        {
            // Initialize can run again after a domain reload.  Reuse the
            // existing child instead of creating a second set of wheels.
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
            GameObject wheelObject;
            if (wheelTransform == null)
            {
                wheelObject = new GameObject(wheelName);
                wheelObject.transform.SetParent(physicsWheels.transform, false);
            }
            else
            {
                wheelObject = wheelTransform.gameObject;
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
                // AddComponent can fail if a custom/prefab wheel hierarchy
                // already occupies this object.  Never dereference it: the
                // fixed-update loops already handle a missing wheel.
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
            // WheelCollider has no targetCamber/camber API in Unity 2022.3.
            // Visual camber, when needed, belongs on the wheel Transform.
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
        float steer = PlayerDriven ? Input.GetAxisRaw("Horizontal") : AISteer;
        wheelSpin += forwardSpeed / Mathf.Max(0.1f, Profile.WheelRadius) * Time.deltaTime * Mathf.Rad2Deg;
        if (Visual != null)
        {
            for (int i = 0; i < 4; i++)
            {
                Visual.SetWheelPose(i, wheelSpin, steer * Profile.SteeringAngle);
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
        float throttle = PlayerDriven ? Input.GetAxisRaw("Vertical") : AIThrottle;
        float steer = PlayerDriven ? Input.GetAxisRaw("Horizontal") : AISteer;
        bool brake = PlayerDriven && Input.GetKey(KeyCode.Space);
        bool drift = PlayerDriven && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        float forwardSpeed = Vector3.Dot(body.velocity, transform.forward);
        float maxSpeed = Profile.MaxSpeedKph / 3.6f;

        for (int i = 0; i < wheelColliders.Length; i++)
        {
            WheelCollider wheel = wheelColliders[i];
            if (wheel == null)
            {
                continue;
            }
            wheel.steerAngle = i < 2 ? steer * Profile.SteeringAngle : 0f;
            float motor = 0f;
            if ((throttle > 0f && forwardSpeed < maxSpeed) || (throttle < 0f && forwardSpeed > -12f))
            {
                motor = throttle * Profile.Acceleration * body.mass * (i < 2 ? 0.35f : 0.65f);
            }
            wheel.motorTorque = motor;
            wheel.brakeTorque = brake ? Profile.BrakeForce * body.mass : drift && i >= 2 ? body.mass * 1.5f : 0f;
            SetFriction(wheel, true, drift ? 1.2f : 2.4f, 1.0f);
            SetFriction(wheel, false, drift ? 0.45f : 2.8f, drift ? 0.35f : 1.2f);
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
