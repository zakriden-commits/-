using System.Collections.Generic;
using UnityEngine;

/// <summary>Waypoint pedestrian with CharacterController collision response.</summary>
public sealed class Pedestrian : MonoBehaviour
{
    public Humanoid Humanoid;
    public List<Vector3> Waypoints = new List<Vector3>();
    public float WalkSpeed = 1.35f;
    public float RunSpeed = 3.8f;
    public bool Running;
    public int Index;

    private CharacterController controller;
    private float verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (controller != null)
        {
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);
        }
        if (Humanoid == null)
        {
            Humanoid = GetComponent<Humanoid>();
        }
    }

    private void Start()
    {
        if (Humanoid == null)
        {
            Humanoid = gameObject.AddComponent<Humanoid>();
        }
        Humanoid.Build();
        if (Waypoints.Count == 0)
        {
            Waypoints.Add(transform.position + transform.forward * 8f);
            Waypoints.Add(transform.position + transform.right * 8f);
            Waypoints.Add(transform.position - transform.forward * 8f);
        }
    }

    public static Pedestrian Create(HumanoidVariant variant, Transform parent, Vector3 position)
    {
        var obj = new GameObject("Pedestrian_" + variant);
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        obj.AddComponent<CharacterController>();
        Humanoid humanoid = obj.AddComponent<Humanoid>();
        humanoid.Variant = variant;
        humanoid.Build();
        Pedestrian pedestrian = obj.AddComponent<Pedestrian>();
        pedestrian.Humanoid = humanoid;
        return pedestrian;
    }

    private void Update()
    {
        if (Humanoid == null || Waypoints.Count == 0)
        {
            return;
        }
        Vector3 target = Waypoints[Index % Waypoints.Count];
        Vector3 delta = target - transform.position;
        delta.y = 0f;
        if (delta.magnitude < 0.45f)
        {
            Index = (Index + 1) % Waypoints.Count;
            return;
        }
        Vector3 direction = delta.normalized;
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 5f);
        }
        float speed = Running ? RunSpeed : WalkSpeed;
        verticalVelocity -= 9.81f * Time.deltaTime;
        if (controller != null && controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
        Vector3 movement = transform.forward * speed + Vector3.up * verticalVelocity;
        if (controller != null)
        {
            controller.Move(movement * Time.deltaTime);
        }
        else
        {
            transform.position += movement * Time.deltaTime;
        }
        Humanoid.Speed = speed;
        Humanoid.Running = Running;
    }
}
