using System.Collections.Generic;
using UnityEngine;

/// <summary>Waypoint and moving-target driver used by traffic and FSB pursuit.</summary>
public sealed class CarAI : MonoBehaviour
{
    public List<Vector3> Waypoints = new List<Vector3>();
    public Transform Target;
    public float CruiseSpeed = 35f;
    public float StopDistance = 5f;
    public int Index;
    private CarControl control;

    private void Awake()
    {
        control = GetComponent<CarControl>();
    }

    public void SetTarget(Transform target)
    {
        Target = target;
    }

    private void Update()
    {
        if (control == null || control.PlayerDriven)
        {
            return;
        }
        Vector3 target;
        bool movingTarget = Target != null;
        if (movingTarget)
        {
            target = Target.position;
        }
        else
        {
            if (Waypoints.Count == 0)
            {
                control.AIThrottle = 0f;
                control.AISteer = 0f;
                return;
            }
            target = Waypoints[Index % Waypoints.Count];
        }
        Vector3 delta = target - transform.position;
        delta.y = 0f;
        float distance = delta.magnitude;
        if (!movingTarget && distance < 2.5f)
        {
            Index = (Index + 1) % Waypoints.Count;
            return;
        }
        if (movingTarget && distance < StopDistance)
        {
            control.AISteer = 0f;
            control.AIThrottle = control.SpeedKph > 3f ? -0.25f : 0f;
            return;
        }
        Vector3 direction = distance > 0.001f ? delta / distance : transform.forward;
        Vector3 local = transform.InverseTransformDirection(direction);
        control.AISteer = Mathf.Clamp(local.x * 2.5f, -1f, 1f);
        float desiredSpeed = movingTarget ? Mathf.Max(CruiseSpeed, control.SpeedKph * 0.85f) : CruiseSpeed;
        control.AIThrottle = Mathf.Clamp((desiredSpeed - control.SpeedKph) / 12f, -0.35f, 1f);
    }
}
