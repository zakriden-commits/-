using UnityEngine;

namespace Ataginsk
{
    /// <summary>Камера от третьего лица: орбита пешком, погоня за машиной, катсцены.</summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera Cam;
        public float Yaw;
        public float Pitch = 12f;
        public float Sensitivity = 2.2f;
        public float FootDistance = 4.6f;

        float carYawOffset;
        float smoothDist = 6f;
        float shake;
        float fov = 62f;

        void Awake()
        {
            Cam = GetComponent<Camera>();
            if (Cam != null) Cam.nearClipPlane = 0.05f;
            Yaw = 0f;
        }

        public void Shake(float amount)
        {
            shake = Mathf.Max(shake, amount);
        }

        void LateUpdate()
        {
            var g = Game.I;
            if (g == null || g.Player == null || g.Player.transform == null) return;

            bool mouseOk = !g.ControlLocked;
            float mx = mouseOk ? Input.GetAxis("Mouse X") : 0f;
            float my = mouseOk ? Input.GetAxis("Mouse Y") : 0f;

            if (g.Cinematic && g.CutsceneFocus != null)
            {
                Cinematic(g.CutsceneFocus);
                return;
            }

            if (g.Player.InCar && g.PlayerCar != null) CarView(g, mx, my);
            else FootView(g, mx, my);

            shake = Mathf.Max(0f, shake - Time.deltaTime * 2.5f);
            if (shake > 0f && Cam != null)
                transform.position += Random.insideUnitSphere * shake * 0.06f;

            if (Cam != null) Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, fov, Time.deltaTime * 3f);
        }

        void FootView(Game g, float mx, float my)
        {
            Yaw += mx * Sensitivity;
            Pitch -= my * Sensitivity;
            Pitch = Mathf.Clamp(Pitch, -28f, 68f);
            carYawOffset = Mathf.Lerp(carYawOffset, 0f, Time.deltaTime * 4f);

            var player = g.Player;
            Vector3 pivot = player.transform.position + Vector3.up * 1.55f;
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            float dist = FootDistance;
            Vector3 wanted = pivot - rot * Vector3.forward * dist;

            RaycastHit hit;
            Vector3 dir = wanted - pivot;
            if (Physics.SphereCast(pivot, 0.25f, dir.normalized, out hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && !hit.collider.transform.IsChildOf(player.transform))
                    wanted = pivot + dir.normalized * Mathf.Max(0.8f, hit.distance - 0.15f);
            }

            transform.position = Vector3.Lerp(transform.position, wanted, Time.deltaTime * 14f);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(pivot - transform.position), Time.deltaTime * 16f);
            fov = 62f;
        }

        void CarView(Game g, float mx, float my)
        {
            var car = g.PlayerCar;
            Yaw += mx * Sensitivity;
            carYawOffset += mx * Sensitivity;
            carYawOffset = Mathf.Clamp(carYawOffset, -150f, 150f);
            if (Mathf.Abs(mx) < 0.01f) carYawOffset = Mathf.Lerp(carYawOffset, 0f, Time.deltaTime * 1.6f);
            Pitch = Mathf.Clamp(Pitch - my * Sensitivity * 0.6f, -5f, 55f);

            float speed01 = Mathf.Clamp01(car.SpeedKph / 160f);
            float targetDist = 7.6f + speed01 * 2.6f;
            smoothDist = Mathf.Lerp(smoothDist, targetDist, Time.deltaTime * 2f);

            float yaw = car.transform.eulerAngles.y + carYawOffset;
            float height = 2.7f + Pitch * 0.03f;
            Vector3 wanted = car.transform.position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, height, -smoothDist);
            Vector3 look = car.transform.position + Vector3.up * 1.3f + car.transform.forward * (4f + speed01 * 3f);

            RaycastHit hit;
            Vector3 dir = wanted - car.transform.position;
            if (Physics.SphereCast(car.transform.position + Vector3.up, 0.3f, dir.normalized, out hit, dir.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && !hit.collider.transform.IsChildOf(car.transform))
                    wanted = car.transform.position + Vector3.up + dir.normalized * Mathf.Max(2f, hit.distance - 0.4f);
            }

            transform.position = Vector3.Lerp(transform.position, wanted, Time.deltaTime * 12f);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look - transform.position), Time.deltaTime * 12f);
            fov = Mathf.Lerp(62f, 74f, speed01);
        }

        void Cinematic(Transform focus)
        {
            Vector3 wanted = focus.position + focus.right * 2.6f + focus.up * 1.5f - focus.forward * 2.2f;
            transform.position = Vector3.Lerp(transform.position, wanted, Time.deltaTime * 3.5f);
            Vector3 look = focus.position + focus.up * 1.2f;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look - transform.position), Time.deltaTime * 3.5f);
            fov = 50f;
        }
    }
}
