using UnityEngine;

/// <summary>Small third-person camera rig; no Cinemachine dependency.</summary>
public sealed class CameraRig : MonoBehaviour
{
    public Transform Target;
    public float Yaw;
    public float Pitch = 12f;
    public float Distance = 4.8f;
    public float Height = 1.25f;
    public float Sensitivity = 2.4f;

    private Camera camera;

    private void Awake()
    {
        camera = Camera.main;
    }

    private void LateUpdate()
    {
        if (Target == null)
        {
            return;
        }
        if (camera == null)
        {
            camera = Camera.main;
        }
        if (camera == null)
        {
            return;
        }
        if (Input.GetMouseButton(1))
        {
            Yaw += Input.GetAxis("Mouse X") * Sensitivity;
            Pitch = Mathf.Clamp(Pitch - Input.GetAxis("Mouse Y") * Sensitivity, -18f, 65f);
        }
        Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
        Vector3 focus = Target.position + Vector3.up * Height;
        Vector3 desired = focus + rotation * new Vector3(0f, 0.65f, -Distance);
        camera.transform.position = Vector3.Lerp(camera.transform.position, desired, 1f - Mathf.Exp(-10f * Time.deltaTime));
        camera.transform.rotation = Quaternion.LookRotation(focus - camera.transform.position, Vector3.up);
    }
}
