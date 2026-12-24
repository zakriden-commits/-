using UnityEngine;

namespace Nurmadog
{
    /// <summary>
    /// «Живой» портрет: бойцa в камеру. Idle-покачивание + периодический удар в камеру.
    /// </summary>
    public class PortraitRig : MonoBehaviour
    {
        [Header("Animation")]
        [SerializeField] private float punchPeriod = 3.1f;
        [SerializeField] private float punchDuration = 0.34f;
        [SerializeField] private float punchStrength = 0.55f; // lunge toward camera
        [SerializeField] private float idleBobSpeed = 1.6f;
        [SerializeField] private float idleBobAmplitude = 0.05f;
        [SerializeField] private float selectedScale = 1.16f;

        private float _elapsed;
        private bool _selected;
        private float _punchTimer = -1f;

        public bool IsSelected => _selected;

        private Renderer[] _renderers;
        private Vector3 _baseScale;
        private Vector3 _baseLocalPos;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _baseScale = transform.localScale;
            _baseLocalPos = transform.localPosition;
        }

        public void SetSelected(bool selected)
        {
            if (_selected == selected) return;
            _selected = selected;
            transform.localScale = _baseScale * (selected ? selectedScale : 1f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;

            // периодическая атака
            if (_punchTimer < 0f && _elapsed >= punchPeriod)
            {
                _punchTimer = 0f;
                _elapsed = 0f;
            }

            float bobZ = Mathf.Sin(_elapsed * idleBobSpeed) * idleBobAmplitude;

            float punchOffset = 0f;
            if (_punchTimer >= 0f)
            {
                _punchTimer += Time.deltaTime;
                float t = _punchTimer / punchDuration;
                if (t >= 1f)
                {
                    _punchTimer = -1f;
                }
                else
                {
                    float curve = punchStrength * Mathf.Sin(t * Mathf.PI);
                    punchOffset = curve;
                }
            }

            // idle: лёгкое покачивание + удар в камеру (local +Z → world -Z)
            transform.rotation = Quaternion.Euler(Mathf.Sin(_elapsed * idleBobSpeed) * 2f, 180f, 0f);
            transform.localPosition = new Vector3(_baseLocalPos.x, _baseLocalPos.y + bobZ, _baseLocalPos.z + punchOffset);
        }
    }
}
