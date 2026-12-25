using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    public enum AiMode { Parked, Traffic, Chase, Blockade }

    /// <summary>Простой ИИ машины: городской трафик по маршруту и погоня за игроком.</summary>
    public class CarAI : MonoBehaviour
    {
        public AiMode Mode = AiMode.Parked;
        public CarControl Car;
        public Transform Target;
        public List<Vector3> Route = new List<Vector3>();
        public int RouteIndex;
        public float CruiseSpeed = 9f;
        public bool Loop = true;

        float stuckTimer;
        float reverseTimer;
        float honkCooldown;

        void Awake()
        {
            Car = GetComponent<CarControl>();
        }

        public void SetRoute(List<Vector3> route)
        {
            Route = route;
            RouteIndex = 0;
        }

        void Update()
        {
            if (Car == null) return;
            if (Mode == AiMode.Parked)
            {
                Car.InThrottle = 0f;
                Car.InSteer = 0f;
                Car.InBrake = 1f;
                Car.InHandbrake = true;
                return;
            }

            Car.InHandbrake = false;
            Car.InDrift = false;
            Car.InBrake = 0f;
            honkCooldown -= Time.deltaTime;

            Vector3 targetPoint = Vector3.zero;
            bool hasTarget = false;

            if (Mode == AiMode.Traffic && Route != null && Route.Count > 1)
            {
                targetPoint = Route[Mathf.Clamp(RouteIndex, 0, Route.Count - 1)];
                if (Flat(targetPoint - transform.position).magnitude < 7f)
                {
                    RouteIndex++;
                    if (RouteIndex >= Route.Count)
                        RouteIndex = Loop ? 0 : Route.Count - 1;
                }
                hasTarget = true;
            }
            else if ((Mode == AiMode.Chase || Mode == AiMode.Blockade) && Target != null)
            {
                targetPoint = Target.position;
                hasTarget = true;
            }

            if (!hasTarget)
            {
                Car.InThrottle = 0f;
                Car.InSteer = 0f;
                Car.InBrake = 1f;
                return;
            }

            Vector3 local = transform.InverseTransformPoint(targetPoint);
            float dist = Flat(targetPoint - transform.position).magnitude;
            float steer = Mathf.Clamp(local.x / Mathf.Max(2.5f, Mathf.Abs(local.z)) * 1.6f, -1f, 1f);
            if (local.z < 0f) steer = -steer; // цель сзади — выворачиваем

            Car.InSteer = steer;

            float desiredSpeed = Mode == AiMode.Traffic ? CruiseSpeed : 45f;
            if (Mode == AiMode.Chase && dist < 7f) desiredSpeed = 6f;
            if (Mode == AiMode.Blockade && dist < 6f) desiredSpeed = 0f;
            if (Mode == AiMode.Traffic && Mathf.Abs(Vector3.SignedAngle(transform.forward, Flat(targetPoint - transform.position), Vector3.up)) > 55f)
                desiredSpeed *= 0.5f;

            // препятствие впереди
            RaycastHit hit;
            Vector3 origin = transform.position + Vector3.up * 0.7f + transform.forward * 1.6f;
            if (Physics.Raycast(origin, transform.forward, out hit, 7f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && hit.collider.transform.root != transform.root)
                    desiredSpeed = Mathf.Min(desiredSpeed, Mathf.Max(0f, hit.distance - 2.5f) * 1.6f);
            }

            float speed = Car.SpeedKph / 3.6f;
            if (speed < desiredSpeed - 0.6f) Car.InThrottle = Mathf.Clamp01(0.35f + (desiredSpeed - speed) * 0.2f);
            else if (speed > desiredSpeed + 1.2f) { Car.InThrottle = 0f; Car.InBrake = 1f; }
            else Car.InThrottle = 0.15f;

            // застревание
            if (Mode != AiMode.Blockade && speed < 0.7f && desiredSpeed > 2f) stuckTimer += Time.deltaTime;
            else stuckTimer = 0f;
            if (stuckTimer > 2.5f && reverseTimer <= 0f) reverseTimer = 1.4f;

            if (reverseTimer > 0f)
            {
                reverseTimer -= Time.deltaTime;
                Car.InThrottle = -1f;
                Car.InSteer = -steer;
                Car.InBrake = 0f;
                if (reverseTimer <= 0f) stuckTimer = 0f;
            }
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
