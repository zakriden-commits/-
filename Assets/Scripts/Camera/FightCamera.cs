using UnityEngine;

namespace Nurmadog
{
    /// <summary>
    /// Side-on Orthographic-camera: следует за серединой двух бойцов,
    /// слегка увеличивает зум при большой дистанции.
    /// 2D-вид боя сбоку.
    /// </summary>
    public class FightCamera : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private Fighter playerA;
        [SerializeField] private Fighter playerB;

        [Header("Camera settings")]
        [SerializeField] private float height = 1.15f;
        [SerializeField] private float cameraZ = -4.6f; // отрицательное Z — камера перед сценой
        [SerializeField] private float defaultOrthoSize = 2.3f;
        [SerializeField] private float farOrthoSize = 3.6f;
        [SerializeField] private float farDistance = 4.0f;
        [SerializeField] private float easeSpeed = 8f;

        private Camera _camera;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera == null)
            {
                Debug.LogError("[FightCamera] Нет Camera на объекте! Добавь компоненту Camera или выбери другого родителя.");
                enabled = false;
            }
        }

        public void SetTargets(Fighter a, Fighter b)
        {
            playerA = a;
            playerB = b;
        }

        private void LateUpdate()
        {
            if (_camera == null) return;
            if (playerA == null || playerB == null)
            {
                // временная камера на середину сцены
                var mid = Vector3.zero;
                if (playerA != null) mid += playerA.transform.position;
                if (playerB != null) mid += playerB.transform.position;
                mid *= 0.5f;
                transform.position = Vector3.Lerp(transform.position, new Vector3(mid.x, height, cameraZ), Mathf.Clamp01(Time.deltaTime * easeSpeed));
                return;
            }

            var playerMid = (playerA.transform.position + playerB.transform.position) * 0.5f;
            float dist = Mathf.Abs(playerA.transform.position.x - playerB.transform.position.x);
            float zoom = Mathf.InverseLerp(1.0f, farDistance, dist);
            float targetSize = Mathf.Lerp(defaultOrthoSize, farOrthoSize, Mathf.Clamp01(zoom));

            _camera.orthographicSize = Mathf.Lerp(_camera.orthographicSize, targetSize, Mathf.Clamp01(Time.deltaTime * easeSpeed));

            Vector3 desiredPos = new Vector3(playerMid.x, height, cameraZ);
            transform.position = Vector3.Lerp(transform.position, desiredPos, Mathf.Clamp01(Time.deltaTime * easeSpeed));

            Vector3 lookAt = new Vector3(playerMid.x, 0.85f, 0f);
            Quaternion desiredRot = Quaternion.LookRotation(lookAt - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Mathf.Clamp01(Time.deltaTime * easeSpeed));
        }
    }
}
