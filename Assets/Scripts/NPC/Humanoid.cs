using UnityEngine;

namespace Ataginsk
{
    public enum Outfit { Civilian, TaxiDriver, BusDriver, Fsb, Thief, Shopkeeper, Suit }

    /// <summary>
    /// Гладкая человекоподобная модель (1.8 м): капсулы вместо боксов, двухзвенные руки и ноги,
    /// покадровая анимация ходьбы, бега, удара, дыхания и поворота головы.
    /// </summary>
    public class Humanoid : MonoBehaviour
    {
        public Transform Hip, Torso, Head, ArmL, ArmR, LegL, LegR;
        public Transform ElbowL, ElbowR, KneeL, KneeR;

        public float Speed;
        public bool Running;
        public float PunchTime = -99f;
        public bool Masked;
        public float Phase;

        Outfit outfit;
        float lean;
        float lookYaw;
        float lookTimer;
        float breathe;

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

            Color skin = new Color(0.87f, 0.72f, 0.60f);
            Color shirt = new Color(0.35f, 0.42f, 0.55f);
            Color pants = new Color(0.20f, 0.22f, 0.28f);
            Color shoes = new Color(0.09f, 0.09f, 0.11f);
            Color hair = new Color(0.12f, 0.10f, 0.08f);
            bool hasCap = false;
            Color capColor = new Color(0.15f, 0.15f, 0.18f);
            Masked = false;

            switch (type)
            {
                case Outfit.Civilian:
                    shirt = new Color(0.22f + (float)rnd.NextDouble() * 0.6f, 0.22f + (float)rnd.NextDouble() * 0.55f, 0.22f + (float)rnd.NextDouble() * 0.55f);
                    pants = new Color(0.12f + (float)rnd.NextDouble() * 0.3f, 0.13f + (float)rnd.NextDouble() * 0.3f, 0.2f + (float)rnd.NextDouble() * 0.3f);
                    hair = new Color(0.06f + (float)rnd.NextDouble() * 0.3f, 0.05f + (float)rnd.NextDouble() * 0.22f, 0.04f + (float)rnd.NextDouble() * 0.16f);
                    skin = new Color(0.70f + (float)rnd.NextDouble() * 0.22f, 0.55f + (float)rnd.NextDouble() * 0.22f, 0.44f + (float)rnd.NextDouble() * 0.22f);
                    hasCap = rnd.NextDouble() > 0.6;
                    break;
                case Outfit.TaxiDriver:
                    shirt = new Color(0.95f, 0.84f, 0.22f);
                    pants = new Color(0.15f, 0.17f, 0.21f);
                    hasCap = true; capColor = new Color(0.12f, 0.12f, 0.14f);
                    break;
                case Outfit.BusDriver:
                    shirt = new Color(0.18f, 0.34f, 0.62f);
                    pants = new Color(0.13f, 0.15f, 0.19f);
                    hasCap = true; capColor = new Color(0.14f, 0.16f, 0.22f);
                    break;
                case Outfit.Fsb:
                    shirt = new Color(0.08f, 0.09f, 0.11f);
                    pants = new Color(0.07f, 0.07f, 0.09f);
                    shoes = new Color(0.04f, 0.04f, 0.05f);
                    skin = new Color(0.80f, 0.65f, 0.54f);
                    Masked = true;
                    break;
                case Outfit.Thief:
                    shirt = new Color(0.30f, 0.25f, 0.20f);
                    pants = new Color(0.15f, 0.14f, 0.13f);
                    hair = new Color(0.32f, 0.22f, 0.12f);
                    hasCap = true; capColor = new Color(0.20f, 0.19f, 0.16f);
                    break;
                case Outfit.Shopkeeper:
                    shirt = new Color(0.16f, 0.55f, 0.35f);
                    pants = new Color(0.12f, 0.13f, 0.16f);
                    break;
                case Outfit.Suit:
                    shirt = new Color(0.11f, 0.12f, 0.16f);
                    pants = new Color(0.10f, 0.11f, 0.14f);
                    hair = new Color(0.08f, 0.07f, 0.06f);
                    break;
            }

            var skinMat = Art.Mat(skin, 0f, 0.22f);
            var shirtMat = Art.Carpet(shirt);
            var pantsMat = Art.Carpet(pants);
            var shoeMat = Art.Mat(shoes, 0.05f, 0.35f);
            var hairMat = Art.Carpet(hair);

            // ── таз
            var hipNode = Art.Node("Hip", transform, new Vector3(0f, 0.92f, 0f)).transform;
            Hip = hipNode;
            Art.Blob("pelvis", hipNode, new Vector3(0f, 0.02f, 0f), new Vector3(0.34f, 0.26f, 0.22f), pantsMat);

            // ── корпус
            var torso = Art.Node("Torso", hipNode, Vector3.zero).transform;
            Torso = torso;
            Art.Capsule("waist", torso, new Vector3(0f, 0.16f, 0f), 0.145f, 0.30f, shirtMat, false, new Vector3(1f, 1f, 0.78f));
            Art.Blob("chest", torso, new Vector3(0f, 0.36f, 0f), new Vector3(0.44f, 0.40f, 0.26f), shirtMat);
            Art.Blob("shoulderL", torso, new Vector3(-0.19f, 0.47f, 0f), new Vector3(0.17f, 0.16f, 0.18f), shirtMat);
            Art.Blob("shoulderR", torso, new Vector3(0.19f, 0.47f, 0f), new Vector3(0.17f, 0.16f, 0.18f), shirtMat);
            Art.Capsule("neck", torso, new Vector3(0f, 0.56f, 0f), 0.052f, 0.12f, skinMat);

            // ── голова
            var head = Art.Node("Head", torso, new Vector3(0f, 0.70f, 0f)).transform;
            Head = head;
            Art.Blob("skull", head, new Vector3(0f, 0.02f, 0f), new Vector3(0.205f, 0.235f, 0.215f), skinMat);
            Art.Blob("jaw", head, new Vector3(0f, -0.055f, 0.012f), new Vector3(0.165f, 0.115f, 0.18f), skinMat);
            Art.Blob("nose", head, new Vector3(0f, 0.005f, 0.105f), new Vector3(0.045f, 0.055f, 0.05f), skinMat);
            Art.Blob("earL", head, new Vector3(-0.10f, 0.01f, 0.0f), new Vector3(0.035f, 0.06f, 0.05f), skinMat);
            Art.Blob("earR", head, new Vector3(0.10f, 0.01f, 0.0f), new Vector3(0.035f, 0.06f, 0.05f), skinMat);

            var eyeMat = Art.Mat(new Color(0.10f, 0.10f, 0.12f), 0f, 0.55f);
            var whiteMat = Art.Mat(new Color(0.95f, 0.95f, 0.93f), 0f, 0.3f);
            Art.Blob("eyeWhiteL", head, new Vector3(-0.048f, 0.03f, 0.093f), new Vector3(0.045f, 0.030f, 0.02f), whiteMat);
            Art.Blob("eyeWhiteR", head, new Vector3(0.048f, 0.03f, 0.093f), new Vector3(0.045f, 0.030f, 0.02f), whiteMat);
            Art.Blob("eyeL", head, new Vector3(-0.048f, 0.03f, 0.100f), new Vector3(0.020f, 0.020f, 0.015f), eyeMat);
            Art.Blob("eyeR", head, new Vector3(0.048f, 0.03f, 0.100f), new Vector3(0.020f, 0.020f, 0.015f), eyeMat);
            Art.Blob("browL", head, new Vector3(-0.048f, 0.055f, 0.098f), new Vector3(0.052f, 0.012f, 0.02f), hairMat);
            Art.Blob("browR", head, new Vector3(0.048f, 0.055f, 0.098f), new Vector3(0.052f, 0.012f, 0.02f), hairMat);
            Art.Blob("mouth", head, new Vector3(0f, -0.055f, 0.093f), new Vector3(0.055f, 0.012f, 0.02f), Art.Mat(new Color(0.45f, 0.22f, 0.20f)));

            // волосы (шапка-полусфера)
            if (type != Outfit.Fsb)
            {
                Art.Blob("hair", head, new Vector3(0f, 0.075f, -0.005f), new Vector3(0.222f, 0.15f, 0.23f), hairMat);
                Art.Blob("hairBack", head, new Vector3(0f, 0.02f, -0.075f), new Vector3(0.20f, 0.19f, 0.14f), hairMat);
            }

            if (hasCap)
            {
                Art.Blob("cap", head, new Vector3(0f, 0.105f, 0.005f), new Vector3(0.235f, 0.115f, 0.235f), Art.Carpet(capColor));
                Art.Box("visor", head, new Vector3(0f, 0.055f, 0.115f), new Vector3(0.20f, 0.018f, 0.10f), Art.Carpet(capColor * 0.85f), false);
            }

            if (type == Outfit.Fsb)
            {
                // балаклава закрывает голову, сверху белая маска-щиток и каска
                Art.Blob("balaclava", head, new Vector3(0f, 0.0f, -0.002f), new Vector3(0.228f, 0.262f, 0.238f), Art.Carpet(new Color(0.06f, 0.06f, 0.075f)));
                Art.Blob("maskPlate", head, new Vector3(0f, -0.005f, 0.095f), new Vector3(0.175f, 0.135f, 0.055f), Art.Mat(new Color(0.93f, 0.93f, 0.90f), 0.05f, 0.65f));
                Art.Blob("maskGlass", head, new Vector3(0f, 0.038f, 0.115f), new Vector3(0.135f, 0.042f, 0.03f), Art.Glass(new Color(0.16f, 0.26f, 0.36f)));
                Art.Blob("helmet", head, new Vector3(0f, 0.115f, -0.005f), new Vector3(0.245f, 0.13f, 0.25f), Art.Mat(new Color(0.075f, 0.08f, 0.095f), 0.15f, 0.35f));
                Art.Capsule("vest", torso, new Vector3(0f, 0.34f, 0f), 0.20f, 0.46f, Art.Carpet(new Color(0.09f, 0.10f, 0.12f)), false, new Vector3(1f, 1f, 0.85f));
                Art.Box("plate", torso, new Vector3(0f, 0.36f, 0.135f), new Vector3(0.20f, 0.15f, 0.04f), Art.Mat(new Color(0.12f, 0.13f, 0.15f), 0.2f, 0.4f), false);
                Art.Label("ФСБ", torso, new Vector3(0f, 0.40f, 0.16f), 0.10f, new Color(0.86f, 0.89f, 0.96f), Vector3.zero);
            }

            if (type == Outfit.Thief)
                Art.Blob("beard", head, new Vector3(0f, -0.075f, 0.065f), new Vector3(0.155f, 0.10f, 0.11f), Art.Carpet(new Color(0.28f, 0.20f, 0.13f)));

            if (type == Outfit.Suit)
            {
                Art.Box("shirtFront", torso, new Vector3(0f, 0.36f, 0.125f), new Vector3(0.11f, 0.34f, 0.02f), Art.Mat(new Color(0.93f, 0.93f, 0.95f)), false);
                Art.Box("tie", torso, new Vector3(0f, 0.34f, 0.135f), new Vector3(0.045f, 0.26f, 0.015f), Art.Carpet(new Color(0.55f, 0.12f, 0.14f)), false);
            }

            if (type == Outfit.Shopkeeper)
                Art.Box("apron", torso, new Vector3(0f, 0.22f, 0.13f), new Vector3(0.30f, 0.44f, 0.02f), Art.Carpet(new Color(0.10f, 0.34f, 0.24f)), false);

            // ── руки (два звена)
            ArmL = MakeArm("ArmL", torso, new Vector3(-0.215f, 0.47f, 0f), shirtMat, skinMat, true);
            ArmR = MakeArm("ArmR", torso, new Vector3(0.215f, 0.47f, 0f), shirtMat, skinMat, false);

            // ── ноги (два звена)
            LegL = MakeLeg("LegL", hipNode, new Vector3(-0.098f, -0.04f, 0f), pantsMat, shoeMat, true);
            LegR = MakeLeg("LegR", hipNode, new Vector3(0.098f, -0.04f, 0f), pantsMat, shoeMat, false);

            var cap = gameObject.AddComponent<CapsuleCollider>();
            cap.height = 1.8f;
            cap.radius = 0.30f;
            cap.center = new Vector3(0f, 0.9f, 0f);
        }

        Transform MakeArm(string name, Transform parent, Vector3 pos, Material sleeve, Material skinMat, bool left)
        {
            var shoulder = Art.Node(name, parent, pos).transform;
            Art.Capsule(name + "_upper", shoulder, new Vector3(0f, -0.15f, 0f), 0.058f, 0.30f, sleeve, false, new Vector3(1f, 1f, 1f));
            var elbow = Art.Node(name + "_elbow", shoulder, new Vector3(0f, -0.30f, 0f)).transform;
            Art.Capsule(name + "_fore", elbow, new Vector3(0f, -0.125f, 0f), 0.049f, 0.26f, sleeve, false, new Vector3(1f, 1f, 1f));
            Art.Blob(name + "_hand", elbow, new Vector3(0f, -0.265f, 0.01f), new Vector3(0.085f, 0.10f, 0.06f), skinMat);

            if (left) ElbowL = elbow; else ElbowR = elbow;
            return shoulder;
        }

        Transform MakeLeg(string name, Transform parent, Vector3 pos, Material pantsMat, Material shoeMat, bool left)
        {
            var hip = Art.Node(name, parent, pos).transform;
            Art.Capsule(name + "_thigh", hip, new Vector3(0f, -0.22f, 0f), 0.077f, 0.44f, pantsMat, false, new Vector3(1f, 1f, 1f));
            var knee = Art.Node(name + "_knee", hip, new Vector3(0f, -0.44f, 0f)).transform;
            Art.Capsule(name + "_shin", knee, new Vector3(0f, -0.20f, 0f), 0.063f, 0.40f, pantsMat, false, new Vector3(1f, 1f, 1f));
            var foot = Art.Blob(name + "_foot", knee, new Vector3(0f, -0.42f, 0.045f), new Vector3(0.135f, 0.10f, 0.27f), shoeMat);
            foot.transform.localRotation = Quaternion.Euler(-6f, 0f, 0f);

            if (left) KneeL = knee; else KneeR = knee;
            return hip;
        }

        public void Punch()
        {
            PunchTime = Time.time;
        }

        public void SetVisible(bool v)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = v;
        }

        void Update()
        {
            Animate();
        }

        void Animate()
        {
            if (LegL == null || LegR == null || ArmL == null || ArmR == null) return;

            float speed = Mathf.Clamp(Speed, 0f, 9f);
            bool moving = speed > 0.12f;

            Phase += Time.deltaTime * (moving ? (2.3f + speed * 0.95f) : 1.15f);
            breathe += Time.deltaTime * 1.6f;

            float amp = moving ? Mathf.Lerp(16f, 40f, Mathf.InverseLerp(0.4f, 7f, speed)) : 0f;
            if (Running) amp *= 1.12f;

            float swing = Mathf.Sin(Phase);
            float swing2 = Mathf.Sin(Phase + Mathf.PI);

            // ноги
            LegL.localRotation = Quaternion.Euler(swing * amp, 0f, -2f);
            LegR.localRotation = Quaternion.Euler(swing2 * amp, 0f, 2f);

            float kneeL = Mathf.Max(0f, -swing) * amp * 1.5f + (moving ? 6f : 3f);
            float kneeR = Mathf.Max(0f, -swing2) * amp * 1.5f + (moving ? 6f : 3f);
            if (KneeL != null) KneeL.localRotation = Quaternion.Euler(kneeL, 0f, 0f);
            if (KneeR != null) KneeR.localRotation = Quaternion.Euler(kneeR, 0f, 0f);

            // руки
            float armAmp = moving ? amp * 0.8f : 0f;
            float idle = moving ? 0f : Mathf.Sin(breathe) * 1.5f;
            if (ArmL != null) ArmL.localRotation = Quaternion.Euler(swing2 * armAmp + idle, 0f, 7f);
            if (ArmR != null) ArmR.localRotation = Quaternion.Euler(swing * armAmp + idle, 0f, -7f);

            if (ElbowL != null) ElbowL.localRotation = Quaternion.Euler(-(12f + armAmp * 0.55f), 0f, 0f);
            if (ElbowR != null) ElbowR.localRotation = Quaternion.Euler(-(12f + armAmp * 0.55f), 0f, 0f);

            // удар правой
            float pk = Time.time - PunchTime;
            bool punching = pk >= 0f && pk < 0.45f;
            if (punching && ArmR != null)
            {
                float k = Mathf.Sin(Mathf.Clamp01(pk / 0.45f) * Mathf.PI);
                ArmR.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -105f, k), Mathf.Lerp(0f, -18f, k), -8f);
                if (ElbowR != null) ElbowR.localRotation = Quaternion.Euler(-Mathf.Lerp(25f, 2f, k), 0f, 0f);
            }

            // наклон корпуса, покачивание таза и поворот головы
            float targetLean = moving ? (Running ? 13f : 6f) : Mathf.Sin(breathe * 0.7f) * 1.1f;
            lean = Mathf.Lerp(lean, targetLean, Time.deltaTime * 6f);
            if (Torso != null)
                Torso.localRotation = Quaternion.Euler(lean, moving ? Mathf.Sin(Phase) * 4f : 0f, moving ? Mathf.Sin(Phase) * 2.5f : 0f);

            if (Hip != null)
            {
                float bob = moving ? Mathf.Abs(Mathf.Sin(Phase)) * 0.035f * Mathf.Clamp(speed, 1f, 5f) * 0.2f : Mathf.Sin(breathe * 0.8f) * 0.006f;
                Hip.localPosition = new Vector3(0f, 0.92f + bob, 0f);
            }

            if (Head != null)
            {
                lookTimer -= Time.deltaTime;
                if (lookTimer <= 0f)
                {
                    lookYaw = Mathf.Sin(breathe * 0.37f) * 22f * (moving ? 0.5f : 1f);
                    lookTimer = 1.6f;
                }
                Head.localRotation = Quaternion.Euler(-lean * 0.45f + Mathf.Sin(breathe) * 1.2f, lookYaw, 0f);
            }
        }
    }
}
