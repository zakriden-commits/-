using UnityEngine;

namespace Ataginsk
{
    public enum Outfit { Civilian, TaxiDriver, BusDriver, Fsb, Thief, Shopkeeper, Suit }

    /// <summary>Процедурная человекоподобная модель (1.8 м) с анимацией ходьбы, бега и удара.</summary>
    public class Humanoid : MonoBehaviour
    {
        public Transform Hip, Torso, Head, ArmL, ArmR, LegL, LegR;
        public float Speed;
        public bool Running;
        public float PunchTime = -99f;
        public bool Masked;
        public float Phase;

        Outfit outfit;
        float lean;

        public static Humanoid Build(Transform parent, Vector3 localPos, Outfit outfitType, int seed)
        {
            var go = new GameObject("Humanoid_" + outfitType);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var h = go.AddComponent<Humanoid>();
            h.BuildBody(outfitType, seed);
            return h;
        }

        public void BuildBody(Outfit type, int seed)
        {
            outfit = type;
            var rnd = new System.Random(seed);

            Color skin = new Color(0.86f, 0.70f, 0.58f);
            Color shirt = new Color(0.35f, 0.42f, 0.55f);
            Color pants = new Color(0.20f, 0.22f, 0.28f);
            Color shoes = new Color(0.10f, 0.10f, 0.12f);
            Color hair = new Color(0.12f, 0.10f, 0.08f);
            Masked = false;

            switch (type)
            {
                case Outfit.Civilian:
                    shirt = new Color(0.25f + (float)rnd.NextDouble() * 0.6f, 0.25f + (float)rnd.NextDouble() * 0.55f, 0.25f + (float)rnd.NextDouble() * 0.55f);
                    pants = new Color(0.12f + (float)rnd.NextDouble() * 0.3f, 0.13f + (float)rnd.NextDouble() * 0.3f, 0.2f + (float)rnd.NextDouble() * 0.3f);
                    hair = new Color(0.08f + (float)rnd.NextDouble() * 0.25f, 0.06f + (float)rnd.NextDouble() * 0.2f, 0.05f + (float)rnd.NextDouble() * 0.15f);
                    break;
                case Outfit.TaxiDriver:
                    shirt = new Color(0.95f, 0.85f, 0.25f); pants = new Color(0.16f, 0.18f, 0.22f); hair = new Color(0.08f, 0.07f, 0.06f);
                    break;
                case Outfit.BusDriver:
                    shirt = new Color(0.20f, 0.35f, 0.65f); pants = new Color(0.14f, 0.16f, 0.2f);
                    break;
                case Outfit.Fsb:
                    shirt = new Color(0.09f, 0.10f, 0.13f); pants = new Color(0.07f, 0.08f, 0.10f);
                    shoes = new Color(0.05f, 0.05f, 0.06f);
                    Masked = true;
                    break;
                case Outfit.Thief:
                    shirt = new Color(0.28f, 0.24f, 0.20f); pants = new Color(0.16f, 0.15f, 0.14f);
                    hair = new Color(0.3f, 0.2f, 0.1f);
                    break;
                case Outfit.Shopkeeper:
                    shirt = new Color(0.16f, 0.55f, 0.35f); pants = new Color(0.12f, 0.13f, 0.16f);
                    break;
                case Outfit.Suit:
                    shirt = new Color(0.12f, 0.13f, 0.17f); pants = new Color(0.10f, 0.11f, 0.14f);
                    break;
            }

            var skinMat = Art.Mat(skin, 0f, 0.15f);
            var shirtMat = Art.Mat(shirt, 0f, 0.12f);
            var pantsMat = Art.Mat(pants, 0f, 0.1f);
            var shoeMat = Art.Mat(shoes, 0.1f, 0.35f);
            var hairMat = Art.Mat(hair, 0f, 0.1f);

            // корпус
            Torso = Art.Node("Torso", transform, new Vector3(0f, 0.92f, 0f)).transform;
            Art.Box("chest", Torso, new Vector3(0f, 0.30f, 0f), new Vector3(0.46f, 0.60f, 0.27f), shirtMat, false);
            Art.Box("pelvis", Torso, new Vector3(0f, -0.02f, 0f), new Vector3(0.41f, 0.20f, 0.25f), pantsMat, false);
            // шея
            Art.Box("neck", Torso, new Vector3(0f, 0.63f, 0f), new Vector3(0.13f, 0.10f, 0.13f), skinMat, false);

            // голова
            var headNode = Art.Node("Head", Torso, new Vector3(0f, 0.80f, 0f));
            Head = headNode.transform;
            Art.Sphere("skull", Head, new Vector3(0f, 0.02f, 0f), 0.125f, skinMat, false);
            Art.Box("hair", Head, new Vector3(0f, 0.09f, -0.01f), new Vector3(0.235f, 0.11f, 0.24f), hairMat, false);
            // глаза
            var eyeMat = Art.Mat(new Color(0.12f, 0.12f, 0.14f), 0f, 0.4f);
            Art.Box("eyeL", Head, new Vector3(-0.045f, 0.02f, 0.115f), new Vector3(0.035f, 0.022f, 0.02f), eyeMat, false);
            Art.Box("eyeR", Head, new Vector3(0.045f, 0.02f, 0.115f), new Vector3(0.035f, 0.022f, 0.02f), eyeMat, false);

            if (type == Outfit.Fsb)
            {
                // чёрная балаклава + белая маска-щиток
                Art.Box("balaclava", Head, new Vector3(0f, 0.02f, -0.01f), new Vector3(0.27f, 0.29f, 0.27f), Art.Carpet(new Color(0.07f, 0.07f, 0.09f)), false);
                Art.Box("mask", Head, new Vector3(0f, 0.0f, 0.13f), new Vector3(0.20f, 0.14f, 0.05f), Art.Mat(new Color(0.93f, 0.93f, 0.90f), 0f, 0.5f), false);
                Art.Box("maskGlass", Head, new Vector3(0f, 0.055f, 0.15f), new Vector3(0.16f, 0.045f, 0.02f), Art.Glass(new Color(0.15f, 0.25f, 0.35f)), false);
                Art.Box("helmet", Head, new Vector3(0f, 0.13f, 0f), new Vector3(0.28f, 0.10f, 0.29f), Art.Carpet(new Color(0.08f, 0.08f, 0.10f)), false);
                Art.Box("vest", Torso, new Vector3(0f, 0.32f, 0f), new Vector3(0.50f, 0.44f, 0.33f), Art.Mat(new Color(0.10f, 0.11f, 0.13f), 0.1f, 0.3f), false);
                Art.Label("ФСБ", Torso, new Vector3(0f, 0.38f, 0.18f), 0.11f, new Color(0.85f, 0.88f, 0.95f), Vector3.zero);
            }
            if (type == Outfit.Thief)
            {
                Art.Box("cap", Head, new Vector3(0f, 0.15f, 0.01f), new Vector3(0.26f, 0.07f, 0.26f), Art.Mat(new Color(0.2f, 0.19f, 0.16f)), false);
                Art.Box("beard", Head, new Vector3(0f, -0.09f, 0.08f), new Vector3(0.16f, 0.09f, 0.11f), Art.Mat(new Color(0.25f, 0.18f, 0.12f)), false);
            }

            // руки
            LegL = MakeLimb("LegL", new Vector3(-0.115f, 0.86f, 0f), new Vector3(0.17f, 0.86f, 0.19f), pantsMat, shoeMat, true);
            LegR = MakeLimb("LegR", new Vector3(0.115f, 0.86f, 0f), new Vector3(0.17f, 0.86f, 0.19f), pantsMat, shoeMat, true);
            ArmL = MakeLimb("ArmL", new Vector3(-0.30f, 1.44f, 0f), new Vector3(0.13f, 0.60f, 0.15f), shirtMat, skinMat, false);
            ArmR = MakeLimb("ArmR", new Vector3(0.30f, 1.44f, 0f), new Vector3(0.13f, 0.60f, 0.15f), shirtMat, skinMat, false);

            // коллайдер для попаданий
            var cap = gameObject.AddComponent<CapsuleCollider>();
            cap.height = 1.8f;
            cap.radius = 0.3f;
            cap.center = new Vector3(0f, 0.9f, 0f);
        }

        Transform MakeLimb(string name, Vector3 pos, Vector3 size, Material cloth, Material end, bool isLeg)
        {
            var pivot = Art.Node(name, transform, pos);
            Art.Box(name + "_mesh", pivot.transform, new Vector3(0f, -size.y * 0.5f, 0f), size, cloth, false);
            // кисть/ступня
            if (isLeg)
                Art.Box(name + "_foot", pivot.transform, new Vector3(0f, -size.y + 0.03f, 0.05f), new Vector3(size.x * 1.05f, 0.10f, 0.26f), end, false);
            else
                Art.Box(name + "_hand", pivot.transform, new Vector3(0f, -size.y - 0.02f, 0f), new Vector3(0.12f, 0.13f, 0.13f), end, false);
            return pivot.transform;
        }

        public void Punch()
        {
            PunchTime = Time.time;
        }

        public void SetVisible(bool v)
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = v;
        }

        void Update()
        {
            Animate();
        }

        void Animate()
        {
            if (LegL == null || LegR == null || ArmL == null || ArmR == null) return;

            float speed = Mathf.Clamp(Speed, 0f, 9f);
            bool moving = speed > 0.15f;
            Phase += Time.deltaTime * (moving ? (2.2f + speed * 0.85f) : 1.4f);

            float amp = moving ? Mathf.Lerp(18f, 42f, Mathf.InverseLerp(0.5f, 7f, speed)) : 0f;
            if (Running) amp *= 1.15f;

            float swing = Mathf.Sin(Phase);
            float swing2 = Mathf.Sin(Phase + Mathf.PI);

            LegL.localRotation = Quaternion.Euler(swing * amp, 0f, 0f);
            LegR.localRotation = Quaternion.Euler(swing2 * amp, 0f, 0f);

            float armAmp = moving ? amp * 0.75f : 2f;
            ArmL.localRotation = Quaternion.Euler(swing2 * armAmp, 0f, 6f);
            ArmR.localRotation = Quaternion.Euler(swing * armAmp, 0f, -6f);

            // удар правой рукой
            float pk = Time.time - PunchTime;
            if (pk >= 0f && pk < 0.45f)
            {
                float k = Mathf.Sin(Mathf.Clamp01(pk / 0.45f) * Mathf.PI);
                ArmR.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -95f, k), 0f, -12f);
            }

            // наклон корпуса при беге и дыхание в покое
            lean = Mathf.Lerp(lean, moving ? (Running ? 12f : 5f) : Mathf.Sin(Phase) * 1.2f, Time.deltaTime * 6f);
            if (Torso != null) Torso.localRotation = Quaternion.Euler(lean, 0f, 0f);

            // голова чуть покачивается
            if (Head != null) Head.localRotation = Quaternion.Euler(-lean * 0.4f + Mathf.Sin(Phase * 0.7f) * 1.5f, 0f, 0f);
        }
    }
}
