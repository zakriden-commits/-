using UnityEngine;

namespace Ataginsk
{
    /// <summary>Маркер цели в мире: светящийся столб и вращающийся ромб.</summary>
    public class Marker : MonoBehaviour
    {
        Transform spin;
        Transform beam;
        Vector3 spinBase;
        Color color = new Color(0.25f, 0.85f, 1f);

        public static Marker Create(Transform parent)
        {
            var go = new GameObject("Marker");
            if (parent != null) go.transform.SetParent(parent, false);
            var m = go.AddComponent<Marker>();
            m.color = new Color(0.25f, 0.9f, 1f);
            var b = Art.Beam(go.transform, new Vector3(0f, 4f, 0f), 1.1f, 8f, m.color);
            m.beam = b.transform;
            var d = Art.Box("diamond", go.transform, new Vector3(0f, 8.6f, 0f), new Vector3(1.1f, 1.1f, 0.12f), Art.Emissive(m.color, 1.8f), false);
            m.spin = d.transform;
            m.spinBase = d.transform.localPosition;
            go.SetActive(false);
            return m;
        }

        public void SetColor(Color c)
        {
            color = c;
            if (beam != null)
            {
                var mr = beam.GetComponent<MeshRenderer>();
                if (mr != null && mr.material != null) mr.material.SetColor("_EmissionColor", c * 1.4f);
            }
            if (spin != null)
            {
                var mr = spin.GetComponent<MeshRenderer>();
                if (mr != null && mr.material != null) mr.material.SetColor("_EmissionColor", c * 1.8f);
            }
        }

        public void Show(Vector3 worldPos)
        {
            transform.position = worldPos;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (spin != null)
            {
                spin.Rotate(0f, 0f, 90f * Time.deltaTime);
                var p = spinBase;
                p.y += Mathf.Sin(Time.time * 2.2f) * 0.25f;
                spin.localPosition = p;
            }
        }
    }
}
