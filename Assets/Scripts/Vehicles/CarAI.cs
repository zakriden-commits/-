using System.Collections.Generic;
using UnityEngine;

/// <summary>Simple waypoint driver used for traffic and the FSB pursuit.</summary>
public sealed class CarAI : MonoBehaviour
{
    public List<Vector3> Waypoints = new List<Vector3>();
    public float CruiseSpeed = 35f;
    public int Index;
    private CarControl control;

    private void Awake()
    {
        control = GetComponent<CarControl>();
    }

    private void Update()
    {
        if (control == null || control.PlayerDriven || Waypoints.Count == 0)
        {
            return;
        }
        Vector3 target = Waypoints[Index % Waypoints.Count];
        Vector3 delta = target - transform.position;
        delta.y = 0f;
        if (delta.magnitude < 2.5f)
        {
            Index = (Index + 1) % Waypoints.Count;
            return;
        }
        Vector3 local = transform.InverseTransformDirection(delta.normalized);
        control.AISteer = Mathf.Clamp(local.x * 2.5f, -1f, 1f);
        control.AIThrottle = Mathf.Clamp((CruiseSpeed - control.SpeedKph) / 12f, -0.35f, 1f);
    }
}
