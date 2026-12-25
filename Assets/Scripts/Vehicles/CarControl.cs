using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    /// <summary>
    /// Физика машины: Rigidbody + 4 WheelCollider, двигатель по мощности, тормоз на Space,
    /// дрифт на Shift (падает боковое сцепление задней оси), ручное торможение, авто-переворот.
    /// Управляется игроком либо CarAI.
    /// </summary>
    public class CarControl : MonoBehaviour
    {
        /// <summary>Все машины в мире (для поиска ближайшей и для ИИ).</summary>
        public static readonly List<CarControl> All = new List<CarControl>();

        public CarProfile Profile;
        public Rigidbody Rb;
        public WheelCollider[] Wc = new WheelCollider[4];
        public CarVisual Visual;
        public CarAI Ai;

        public bool PlayerDriven;
        public float InThrottle, InSteer, InBrake;
        public bool InHandbrake, InDrift;

        public float SpeedKph;
        public float Steering;
        public float EngineHealth = 100f;

        float rollAngle;
        float flipTimer;
        bool ready;

        public bool IsFree { get { return !PlayerDriven && (Ai == null || Ai.Mode == AiMode.Parked); } }
        public Vector3 ExitPosition { get { return Visual != null && Visual.DoorPoint != null ? Visual.DoorPoint.position : transform.position + transform.right * 2f; } }
        public Vector3 SeatPosition { get { return Visual != null && Visual.Seat != null ? Visual.Seat.position : transform.position; } }

        // ─────────────────────────────────────────────────────────── создание

        public static CarControl Spawn(CarProfile profile, Vector3 pos, Quaternion rot, Transform parent = null)
        {
            var go = new GameObject("Car_" + profile.Name);
            if (parent != null) go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.rotation = rot;
            var car = go.AddComponent<CarControl>();
            car.Init(profile);
            return car;
        }

        public void Init(CarProfile profile)
        {
            Profile = profile;
            name = "Car_" + profile.Name;

            Rb = gameObject.AddComponent<Rigidbody>();
            Rb.mass = Profile.Mass;
            Rb.drag = 0.03f;
            Rb.angularDrag = 0.8f;
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Rb.centerOfMass = new Vector3(0f, Profile.Height * 0.22f, 0f);

            var box = gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(Profile.Width, Profile.Height * 0.55f, Profile.Length * 0.95f);
            box.center = new Vector3(0f, Profile.Height * 0.36f, 0f);

            float x = Profile.Track * 0.5f - 0.05f;
            float z = Profile.WheelBase * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                var wgo = new GameObject("WheelCollider" + i);
                wgo.transform.SetParent(transform, false);
                wgo.transform.localPosition = new Vector3((i % 2 == 0) ? -x : x, Profile.WheelRadius, (i < 2) ? z : -z);
                var wc = wgo.AddComponent<WheelCollider>();
                wc.radius = Profile.WheelRadius;
                wc.wheelDampingRate = 1.4f;
                wc.suspensionDistance = 0.20f;
                wc.forceAppPointDistance = 0.05f;
                wc.mass = Profile.Mass * 0.04f;

                var spring = wc.suspensionSpring;
                spring.spring = Profile.Mass * 32f;
                spring.damper = Profile.Mass * 4.2f;
                spring.targetPosition = 0.5f;
                wc.suspensionSpring = spring;

                var fwd = wc.forwardFriction;
                fwd.stiffness = 1.5f;
                fwd.asymptoteValue = 0.55f;
                fwd.extremumValue = 1f;
                fwd.extremumSlip = 0.35f;
                wc.forwardFriction = fwd;

                var side = wc.sidewaysFriction;
                side.stiffness = 1.7f * Profile.Grip;
                side.asymptoteValue = 0.6f;
                side.extremumSlip = 0.25f;
                wc.sidewaysFriction = side;

                Wc[i] = wc;
            }

            Visual = CarVisual.Build(transform, Profile);
            ready = true;
        }

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        void OnDisable()
        {
            All.Remove(this);
        }

        // ─────────────────────────────────────────────────────────── ввод

        public void SetPlayerDriven(bool on)
        {
            PlayerDriven = on;
            if (Visual != null && Visual.DriverDummy != null) Visual.DriverDummy.SetActive(on);
            if (on)
            {
                InThrottle = InSteer = InBrake = 0f;
                InHandbrake = InDrift = false;
            }
        }

        public void StopInput()
        {
            InThrottle = 0f;
            InSteer = 0f;
            InBrake = 1f;
            InHandbrake = true;
            InDrift = false;
        }

        void ReadPlayer()
        {
            float v = Input.GetAxis("Vertical");
            float h = Input.GetAxis("Horizontal");
            InThrottle = Mathf.Clamp(v, -1f, 1f);
            InSteer = Mathf.Clamp(h, -1f, 1f);
            InBrake = 0f;
            InHandbrake = Input.GetKey(KeyCode.Space);
            InDrift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        }

        // ─────────────────────────────────────────────────────────── физика

        void FixedUpdate()
        {
            if (!ready || Rb == null) return;

            if (PlayerDriven)
            {
                if (Game.I != null && Game.I.ControlLocked) StopInput();
                else ReadPlayer();
            }

            Vector3 vel = Rb.velocity;
            SpeedKph = vel.magnitude * 3.6f;
            float forwardSpeed = Vector3.Dot(vel, transform.forward);
            float kmh = forwardSpeed * 3.6f;

            bool hasDriver = PlayerDriven || (Ai != null && Ai.Mode != AiMode.Parked);
            float motor = 0f;
            float brake = InBrake;

            if (hasDriver)
            {
                if (InThrottle > 0.05f)
                {
                    if (kmh < -4f) brake = 1f;
                    else motor = 1f;
                }
                else if (InThrottle < -0.05f)
                {
                    if (kmh > 4f) brake = 1f;
                    else motor = -0.8f;
                }
            }

            // ограничение максимальной скорости
            float speedLimitK = Mathf.Clamp01(1f - Mathf.Abs(kmh) / Mathf.Max(30f, Profile.TopSpeed));
            float torque = Profile.Power * Profile.PowerMul * motor * Mathf.Lerp(0.28f, 1f, speedLimitK);

            float driftFactor = InDrift ? 1f : 0f;
            float maxSteer = Profile.SteerAngle * Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(0f, 160f, Mathf.Abs(kmh)));
            maxSteer *= (1f + driftFactor * 0.22f);
            Steering = Mathf.Lerp(Steering, InSteer * maxSteer, Time.fixedDeltaTime * 9f);

            float brakeTorque = brake * Profile.BrakePower;
            if (InHandbrake) brakeTorque = Profile.BrakePower * 1.8f;

            for (int i = 0; i < 4; i++)
            {
                if (Wc[i] == null) continue;
                bool front = i < 2;
                float wheelTorque = 0f;

                if (Profile.Drive == 1) wheelTorque = torque * 0.26f;               // AWD
                else if (Profile.Drive == 2) wheelTorque = front ? torque * 0.52f : 0f; // FWD
                else wheelTorque = front ? 0f : torque * 0.52f;                     // RWD

                Wc[i].motorTorque = wheelTorque;
                Wc[i].steerAngle = front ? Steering : 0f;

                float bt = brakeTorque;
                if (InHandbrake && front) bt *= 0.15f; // ручник только по задней оси
                Wc[i].brakeTorque = bt;

                var side = Wc[i].sidewaysFriction;
                if (front)
                {
                    side.stiffness = 1.7f * Profile.Grip * Profile.GripMul;
                }
                else
                {
                    float baseStiff = 1.75f * Profile.Grip * Profile.GripMul;
                    if (InHandbrake) side.stiffness = baseStiff * 0.55f;
                    else if (driftFactor > 0f) side.stiffness = baseStiff * Profile.DriftGrip;
                    else side.stiffness = baseStiff;
                }
                side.asymptoteValue = InDrift && !front ? 0.42f : 0.62f;
                Wc[i].sidewaysFriction = side;

                var fwd = Wc[i].forwardFriction;
                fwd.stiffness = InDrift && !front ? 1.1f : 1.5f;
                Wc[i].forwardFriction = fwd;
            }

            // прижимная сила (устойчивость на скорости)
            Rb.AddForce(-transform.up * Mathf.Abs(kmh) * 0.6f, ForceMode.Force);
            // мягкое сопротивление качению, чтобы машина не катилась сама
            if (Mathf.Abs(InThrottle) < 0.05f && !hasDriver)
                Rb.velocity = Vector3.Lerp(Rb.velocity, Vector3.zero, Time.fixedDeltaTime * 1.5f);

            UpdateWheelVisuals(kmh);
            CheckFlip();
        }

        void UpdateWheelVisuals(float kmh)
        {
            if (Visual == null) return;
            rollAngle += (kmh / 3.6f) / Mathf.Max(0.05f, Profile.WheelRadius) * Mathf.Rad2Deg * Time.fixedDeltaTime;
            rollAngle = Mathf.Repeat(rollAngle, 360f);
            bool leftDriftAngle = InDrift && Mathf.Abs(InSteer) > 0.2f;
            float extraYaw = leftDriftAngle ? -InSteer * 12f : 0f;

            for (int i = 0; i < 4; i++)
            {
                if (Visual.Wheels[i] == null) continue;
                bool front = i < 2;
                float yaw = front ? Steering : extraYaw;
                Visual.Wheels[i].localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(rollAngle, 0f, 0f);
            }
        }

        void CheckFlip()
        {
            float upDot = Vector3.Dot(transform.up, Vector3.up);
            bool upsideDown = upDot < 0.25f;
            if (upsideDown && SpeedKph < 6f) flipTimer += Time.fixedDeltaTime;
            else flipTimer = 0f;

            if (flipTimer > 2.5f)
            {
                flipTimer = 0f;
                Vector3 e = transform.eulerAngles;
                transform.rotation = Quaternion.Euler(0f, e.y, 0f);
                transform.position += Vector3.up * 0.9f;
                Rb.velocity = Vector3.zero;
                Rb.angularVelocity = Vector3.zero;
            }
        }
    }
}
