using UnityEngine;

namespace Ataginsk
{
    /// <summary>Сборка кузова машины из примитивов под конкретный стиль (седаны, спорт, автобус, кибертрак...).</summary>
    public class CarVisual : MonoBehaviour
    {
        public Transform[] Wheels = new Transform[4];
        public Transform Seat;
        public Transform DoorPoint;
        public GameObject DriverDummy;
        public Transform Body;

        Material paint, paintDark, trim, glass, chrome, lightF, lightR, rubber, rim, plateMat;

        public static CarVisual Build(Transform root, CarProfile p)
        {
            var go = new GameObject("Visual");
            go.transform.SetParent(root, false);
            var v = go.AddComponent<CarVisual>();
            v.Body = go.transform;
            v.paint = Art.Paint(p.Color);
            v.paintDark = Art.Paint(p.Color * 0.75f);
            v.trim = Art.Mat(new Color(0.09f, 0.09f, 0.10f), 0.2f, 0.45f);
            v.glass = Art.Glass(new Color(0.10f, 0.14f, 0.19f));
            v.chrome = Art.Metal(new Color(0.80f, 0.82f, 0.86f));
            v.lightF = Art.Emissive(new Color(1f, 0.95f, 0.82f), 1.5f);
            v.lightR = Art.Emissive(new Color(0.85f, 0.10f, 0.10f), 1.3f);
            v.rubber = Art.Mat(new Color(0.055f, 0.055f, 0.06f), 0f, 0.18f);
            v.rim = Art.Metal(new Color(0.72f, 0.73f, 0.76f));
            v.plateMat = Art.Mat(new Color(0.92f, 0.92f, 0.88f), 0f, 0.3f);

            switch (p.Style)
            {
                case BodyStyle.Bus: v.BuildBus(p); break;
                case BodyStyle.Cyber: v.BuildCyber(p); break;
                case BodyStyle.Sport: v.BuildSport(p); break;
                case BodyStyle.Suv: v.BuildSuv(p); break;
                case BodyStyle.Pickup: v.BuildPickup(p); break;
                case BodyStyle.Van: v.BuildVan(p); break;
                case BodyStyle.Hatch: v.BuildSedan(p, true); break;
                case BodyStyle.Police: v.BuildSedan(p, false); v.AddPolice(p); break;
                default: v.BuildSedan(p, false); break;
            }

            if (p.IsTaxi) v.AddTaxiSign(p);
            v.AddWheels(p);
            v.AddInterior(p);
            return v;
        }

        // ──────────────────────────────────────────────────────────── общие детали

        GameObject Part(string name, Vector3 pos, Vector3 size, Material m, Vector3? euler = null)
        {
            return Art.BoxRot(name, Body, pos, size, m, euler.HasValue ? euler.Value : Vector3.zero, false);
        }

        void AddWheels(CarProfile p)
        {
            float x = p.Track * 0.5f - 0.04f;
            float z = p.WheelBase * 0.5f;
            float y = p.WheelRadius;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0) ? -x : x;
                float sz = (i < 2) ? z : -z;
                var anchor = new GameObject("Wheel" + i);
                anchor.transform.SetParent(Body, false);
                anchor.transform.localPosition = new Vector3(sx, y, sz);
                Art.Cyl("tyre", anchor.transform, Vector3.zero, p.WheelRadius, p.WheelWidth, rubber, false, true);
                Art.Cyl("rim", anchor.transform, Vector3.zero, p.WheelRadius * 0.62f, p.WheelWidth * 1.02f, rim, false, true);
                Art.Cyl("hub", anchor.transform, Vector3.zero, p.WheelRadius * 0.22f, p.WheelWidth * 1.1f, trim, false, true);
                Wheels[i] = anchor.transform;
            }
            // колёсные арки
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0) ? -1f : 1f;
                float sz = (i < 2) ? 1f : -1f;
                Part("arch" + i, new Vector3(sx * (p.Width * 0.5f - 0.02f), p.WheelRadius + 0.18f, sz * p.WheelBase * 0.5f),
                     new Vector3(0.10f, 0.42f, p.WheelRadius * 2.6f), trim);
            }
        }

        void AddInterior(CarProfile p)
        {
            var seatGo = new GameObject("Seat");
            seatGo.transform.SetParent(Body, false);
            bool left = true;
            float side = left ? -1f : 1f;
            float seatY = (p.Style == BodyStyle.Bus) ? 1.45f : (p.WheelRadius + 0.62f);
            float seatZ = (p.Style == BodyStyle.Bus) ? p.Length * 0.34f : p.Length * 0.02f;
            seatGo.transform.localPosition = new Vector3(side * p.Width * 0.20f, seatY, seatZ);
            Seat = seatGo.transform;

            var door = new GameObject("DoorPoint");
            door.transform.SetParent(Body, false);
            door.transform.localPosition = new Vector3(-(p.Width * 0.5f + 0.7f), 0.05f, seatZ);
            DoorPoint = door.transform;

            // руль
            if (p.Style != BodyStyle.Bus)
                Art.Cyl("steering", Body, new Vector3(side * p.Width * 0.20f, seatY + 0.22f, seatZ + 0.42f),
                        0.17f, 0.05f, trim, false, false).transform.localRotation = Quaternion.Euler(65f, 0f, 0f);

            // «водитель» внутри — виден, когда за рулём игрок
            var dummy = new GameObject("DriverDummy");
            dummy.transform.SetParent(Body, false);
            dummy.transform.localPosition = new Vector3(side * p.Width * 0.20f, seatY - 0.30f, seatZ);
            var skin = Art.Mat(new Color(0.84f, 0.68f, 0.56f));
            var shirt = Art.Mat(new Color(0.22f, 0.30f, 0.45f));
            Art.Box("torso", dummy.transform, new Vector3(0f, 0.30f, 0f), new Vector3(0.42f, 0.55f, 0.26f), shirt, false);
            Art.Sphere("head", dummy.transform, new Vector3(0f, 0.72f, 0f), 0.12f, skin, false);
            Art.Box("armL", dummy.transform, new Vector3(-0.24f, 0.34f, 0.12f), new Vector3(0.12f, 0.12f, 0.5f), shirt, false);
            Art.Box("armR", dummy.transform, new Vector3(0.24f, 0.34f, 0.12f), new Vector3(0.12f, 0.12f, 0.5f), shirt, false);
            dummy.SetActive(false);
            DriverDummy = dummy;
        }

        // ──────────────────────────────────────────────────────────── седан / хэтч

        void BuildSedan(CarProfile p, bool hatch)
        {
            float L = p.Length, W = p.Width, r = p.WheelRadius;
            float lowerY = r + 0.16f;
            Part("lower", new Vector3(0f, lowerY, 0f), new Vector3(W, 0.34f, L * 0.99f), paintDark);
            Part("body", new Vector3(0f, lowerY + 0.34f, 0f), new Vector3(W * 0.995f, 0.40f, L * 0.99f), paint);
            Part("shoulder", new Vector3(0f, lowerY + 0.70f, 0f), new Vector3(W * 0.96f, 0.10f, L * 0.97f), paint);

            float cabinZ = hatch ? -L * 0.08f : -L * 0.06f;
            float cabinL = hatch ? L * 0.50f : L * 0.44f;
            Part("cabin", new Vector3(0f, lowerY + 0.86f, cabinZ), new Vector3(W * 0.86f, 0.40f, cabinL), paint);
            Part("glassBand", new Vector3(0f, lowerY + 0.90f, cabinZ), new Vector3(W * 0.875f, 0.26f, cabinL * 0.92f), glass);
            // лобовое и заднее
            Part("windshield", new Vector3(0f, lowerY + 0.88f, cabinZ + cabinL * 0.5f), new Vector3(W * 0.80f, 0.34f, 0.05f), glass, new Vector3(-22f, 0f, 0f));
            Part("rearGlass", new Vector3(0f, lowerY + 0.88f, cabinZ - cabinL * 0.5f), new Vector3(W * 0.78f, 0.32f, 0.05f), glass, new Vector3(18f, 0f, 0f));
            Part("roof", new Vector3(0f, lowerY + 1.06f, cabinZ), new Vector3(W * 0.84f, 0.06f, cabinL * 0.90f), paint);

            // капот и багажник
            Part("hood", new Vector3(0f, lowerY + 0.74f, L * 0.30f), new Vector3(W * 0.90f, 0.08f, L * 0.34f), paint);
            if (!hatch) Part("trunk", new Vector3(0f, lowerY + 0.76f, -L * 0.40f), new Vector3(W * 0.90f, 0.10f, L * 0.22f), paint);

            Part("frontBumper", new Vector3(0f, lowerY + 0.02f, L * 0.5f - 0.04f), new Vector3(W * 1.01f, 0.30f, 0.12f), trim);
            Part("rearBumper", new Vector3(0f, lowerY + 0.02f, -L * 0.5f + 0.04f), new Vector3(W * 1.01f, 0.30f, 0.12f), trim);
            Part("grille", new Vector3(0f, lowerY + 0.42f, L * 0.5f - 0.02f), new Vector3(W * 0.52f, 0.16f, 0.06f), trim);
            Part("chromeBar", new Vector3(0f, lowerY + 0.53f, L * 0.5f - 0.01f), new Vector3(W * 0.55f, 0.04f, 0.05f), chrome);

            for (int s = -1; s <= 1; s += 2)
            {
                Part("head" + s, new Vector3(s * W * 0.33f, lowerY + 0.46f, L * 0.5f - 0.02f), new Vector3(W * 0.20f, 0.13f, 0.07f), lightF);
                Part("tail" + s, new Vector3(s * W * 0.33f, lowerY + 0.48f, -L * 0.5f + 0.02f), new Vector3(W * 0.22f, 0.13f, 0.06f), lightR);
                Part("mirror" + s, new Vector3(s * (W * 0.5f + 0.06f), lowerY + 0.86f, cabinZ + cabinL * 0.38f), new Vector3(0.16f, 0.08f, 0.07f), trim);
                Part("skirt" + s, new Vector3(s * W * 0.5f, lowerY + 0.02f, 0f), new Vector3(0.06f, 0.16f, L * 0.70f), trim);
            }
            // номер
            Part("plateF", new Vector3(0f, lowerY - 0.10f, L * 0.5f - 0.01f), new Vector3(0.44f, 0.12f, 0.03f), plateMat);
            Part("plateR", new Vector3(0f, lowerY - 0.10f, -L * 0.5f + 0.01f), new Vector3(0.44f, 0.12f, 0.03f), plateMat);
            Art.Label(p.Plate, Body, new Vector3(0f, lowerY - 0.10f, L * 0.5f + 0.001f), 0.07f, new Color(0.1f, 0.1f, 0.12f), new Vector3(0f, 0f, 0f));
        }

        void AddPolice(CarProfile p)
        {
            float L = p.Length, W = p.Width, r = p.WheelRadius;
            float roofY = r + 0.16f + 1.09f;
            Part("lightbarBase", new Vector3(0f, roofY, -L * 0.06f), new Vector3(W * 0.55f, 0.07f, 0.26f), trim);
            Part("lightBlue", new Vector3(-W * 0.16f, roofY + 0.07f, -L * 0.06f), new Vector3(W * 0.26f, 0.09f, 0.20f), Art.Emissive(new Color(0.20f, 0.45f, 1f), 2.2f));
            Part("lightRed", new Vector3(W * 0.16f, roofY + 0.07f, -L * 0.06f), new Vector3(W * 0.26f, 0.09f, 0.20f), Art.Emissive(new Color(1f, 0.16f, 0.16f), 2.2f));
            Art.Label("ФСБ", Body, new Vector3(-(W * 0.505f), r + 0.60f, -L * 0.10f), 0.20f, new Color(0.93f, 0.95f, 1f), new Vector3(0f, -90f, 0f));
            Art.Label("ФСБ", Body, new Vector3(W * 0.505f, r + 0.60f, -L * 0.10f), 0.20f, new Color(0.93f, 0.95f, 1f), new Vector3(0f, 90f, 0f));
        }

        void AddTaxiSign(CarProfile p)
        {
            float L = p.Length, W = p.Width, r = p.WheelRadius;
            float roofY = r + 0.16f + 1.12f;
            Part("taxiSign", new Vector3(0f, roofY, -L * 0.05f), new Vector3(W * 0.42f, 0.20f, 0.30f), Art.Emissive(new Color(1f, 0.85f, 0.2f), 1.2f));
            Art.Label("ТАКСИ", Body, new Vector3(0f, roofY + 0.001f, -L * 0.05f), 0.14f, new Color(0.12f, 0.1f, 0.05f), new Vector3(0f, 90f, 0f));
            for (int s = -1; s <= 1; s += 2)
                Part("checker" + s, new Vector3(s * (W * 0.5f + 0.005f), r + 0.52f, 0f), new Vector3(0.02f, 0.30f, L * 0.75f), Art.Mat(new Color(0.15f, 0.15f, 0.17f), 0f, 0.3f));
        }

        // ──────────────────────────────────────────────────────────── спорт

        void BuildSport(CarProfile p)
        {
            float L = p.Length, W = p.Width, r = p.WheelRadius;
            float lowY = r + 0.06f;
            Part("lower", new Vector3(0f, lowY, 0f), new Vector3(W, 0.30f, L * 0.99f), paintDark);
            Part("body", new Vector3(0f, lowY + 0.30f, 0f), new Vector3(W * 0.99f, 0.30f, L * 0.98f), paint);
            Part("nose", new Vector3(0f, lowY + 0.22f, L * 0.44f), new Vector3(W * 0.94f, 0.22f, L * 0.16f), paint, new Vector3(-8f, 0f, 0f));
            Part("cabin", new Vector3(0f, lowY + 0.62f, -L * 0.10f), new Vector3(W * 0.80f, 0.34f, L * 0.36f), paint);
            Part("glassBand", new Vector3(0f, lowY + 0.66f, -L * 0.10f), new Vector3(W * 0.815f, 0.22f, L * 0.34f), glass);
            Part("windshield", new Vector3(0f, lowY + 0.62f, L * 0.10f), new Vector3(W * 0.74f, 0.36f, 0.05f), glass, new Vector3(-34f, 0f, 0f));
            Part("roof", new Vector3(0f, lowY + 0.80f, -L * 0.13f), new Vector3(W * 0.76f, 0.05f, L * 0.30f), paint);
            Part("diffuser", new Vector3(0f, lowY + 0.02f, -L * 0.48f), new Vector3(W * 0.9f, 0.16f, 0.14f), trim);
            // антикрыло
            Part("wingPostL", new Vector3(-W * 0.32f, lowY + 0.72f, -L * 0.44f), new Vector3(0.06f, 0.30f, 0.16f), trim);
            Part("wingPostR", new Vector3(W * 0.32f, lowY + 0.72f, -L * 0.44f), new Vector3(0.06f, 0.30f, 0.16f), trim);
            Part("wing", new Vector3(0f, lowY + 0.90f, -L * 0.46f), new Vector3(W * 0.92f, 0.05f, 0.34f), paintDark);
            for (int s = -1; s <= 1; s += 2)
            {
                Part("head" + s, new Vector3(s * W * 0.32f, lowY + 0.36f, L * 0.485f), new Vector3(W * 0.22f, 0.09f, 0.06f), lightF);
                Part("tail" + s, new Vector3(s * W * 0.30f, lowY + 0.40f, -L * 0.485f), new Vector3(W * 0.26f, 0.09f, 0.05f), lightR);
                Part("skirt" + s, new Vector3(s * W * 0.5f, lowY + 0.02f, 0f), new Vector3(0.07f, 0.14f, L * 0.74f), trim);
                Part("mirror" + s, new Vector3(s * (W * 0.5f + 0.05f), lowY + 0.60f, L * 0.05f), new Vector3(0.13f, 0.06f, 0.06f), trim);
            }
        }

        // ──────────────────────────────────────────────────────────── внедорожник / пикап / фургон

        void BuildSuv(CarProfile p)
        {
            float L = p.Length, W = p.Width, r = p.WheelRadius;
            float baseY = r + 0.18f;
            Part("lower", new Vector3(0f, baseY, 0f), new Vector3(W, 0.44f, L * 0.99f), paintDark);
            Part("body", new Vector3(0f, baseY + 0.42f, 0f), new Vector3(W * 0.99f, 0.52f, L * 0.99f), paint);
            Part("cabin", new Vector3(0f, baseY + 0.98f, -L * 0.04f), new Vector3(W * 0.90f, 0.56f, L * 0.62f), paint);
            Part("glassBand", new Vector3(0f, baseY + 1.05f, -L * 0.04f), new Vector3(W * 0.915f, 0.34f, L * 0.60f), glass);
            Part("windshield", new Vector3(0f, baseY + 1.05f, L * 0.28f), new Vector3(W * 0.84f, 0.40f, 0.05f), glass, new Vector3(-16f, 0f, 0f));
            Part("roof", new Vector3(0f, baseY + 1.26f, -L * 0.04f), new Vector3(W * 0.88f, 0.06f, L * 0.60f), paint);
            Part("railL", new Vector3(-W * 0.38f, baseY + 1.32f, -L * 0.04f), new Vector3(0.07f, 0.07f, L * 0.56f), trim);
            Part("railR", new Vector3(W * 0.38f, baseY + 1.32f, -L * 0.04f), new Vector3(0.07f, 0.07f, L * 0.56f), trim);
            Part("frontBumper", new Vector3(0f, baseY - 0.02f, L * 0.5f - 0.05f), new Vector3(W * 1.02f, 0.34f, 0.14f), trim);
            Part("rearBumper", new Vector3(0f, baseY - 0.02f, -L * 0.5f + 0.05f), new Vector3(W * 1.02f, 0.34f, 0.14f), trim);
            Part("grille", new Vector3(0f, baseY + 0.46f, L * 0.5f - 0.02f), new Vector3(W * 0.60f, 0.22f, 0.06f), chrome);
            for (int s = -1; s <= 1; s += 2)
            {
                Part("head" + s, new Vector3(s * W * 0.34f, baseY + 0.52f, L * 0.5f - 0.02f), new Vector3(W * 0.20f, 0.15f, 0.07f), lightF);
                Part("tail" + s, new Vector3(s * W * 0.36f, baseY + 0.52f, -L * 0.5f + 0.02f), new Vector3(W * 0.16f, 0.22f, 0.06f), lightR);
                Part("mirror" + s, new Vector3(s * (W * 0.5f + 0.06f), baseY + 1.02f, L * 0.20f), new Vector3(0.17f, 0.09f, 0.07f), trim);
            }
        }

        void BuildPickup(CarProfile p)
        {
            BuildSuv(p);
            float L = p.Length, W = p.Width, r = p.WheelRadius;
            float baseY = r + 0.18f;
            // убираем заднюю часть кабины визуально: ставим борта кузова
            Part("bedFloor", new Vector3(0f, baseY + 0.62f, -L * 0.26f), new Vector3(W * 0.92f, 0.06f, L * 0.46f), trim);
            Part("bedWallL", new Vector3(-W * 0.46f, baseY + 0.80f, -L * 0.26f), new Vector3(0.08f, 0.36f, L * 0.46f), paint);
            Part("bedWallR", new Vector3(W * 0.46f, baseY + 0.80f, -L * 0.26f), new Vector3(0.08f, 0.36f, L * 0.46f), paint);
            Part("tailgate", new Vector3(0f, baseY + 0.80f, -L * 0.49f), new Vector3(W * 0.94f, 0.36f, 0.08f), paint);
        }

        void BuildVan(CarProfile p)
        {
            float L = p.Length, W = p.Width, r = p.WheelRadius;
            float baseY = r + 0.16f;
            Part("lower", new Vector3(0f, baseY, 0f), new Vector3(W, 0.42f, L * 0.99f), paintDark);
            Part("box", new Vector3(0f, baseY + 0.95f, -L * 0.02f), new Vector3(W * 0.99f, 1.40f, L * 0.96f), paint);
            Part("glassStrip", new Vector3(0f, baseY + 1.16f, L * 0.10f), new Vector3(W * 1.005f, 0.30f, L * 0.60f), glass);
            Part("windshield", new Vector3(0f, baseY + 1.05f, L * 0.475f), new Vector3(W * 0.86f, 0.55f, 0.05f), glass, new Vector3(-8f, 0f, 0f));
            Part("frontBumper", new Vector3(0f, baseY - 0.02f, L * 0.5f - 0.04f), new Vector3(W * 1.01f, 0.32f, 0.12f), trim);
            Part("rearBumper", new Vector3(0f, baseY - 0.02f, -L * 0.5f + 0.04f), new Vector3(W * 1.01f, 0.32f, 0.12f), trim);
            for (int s = -1; s <= 1; s += 2)
            {
                Part("head" + s, new Vector3(s * W * 0.34f, baseY + 0.40f, L * 0.5f - 0.02f), new Vector3(W * 0.20f, 0.16f, 0.07f), lightF);
                Part("tail" + s, new Vector3(s * W * 0.38f, baseY + 0.60f, -L * 0.5f + 0.02f), new Vector3(W * 0.14f, 0.34f, 0.06f), lightR);
                Part("mirror" + s, new Vector3(s * (W * 0.5f + 0.10f), baseY + 1.10f, L * 0.40f), new Vector3(0.22f, 0.10f, 0.07f), trim);
            }
        }

        // ──────────────────────────────────────────────────────────── автобус

        void BuildBus(CarProfile p)
        {
            float L = p.Length, W = p.Width, r = p.WheelRadius;
            float baseY = r + 0.10f;
            Part("lower", new Vector3(0f, baseY, 0f), new Vector3(W, 0.42f, L * 0.99f), paintDark);
            Part("box", new Vector3(0f, baseY + 1.30f, 0f), new Vector3(W * 0.995f, 2.20f, L * 0.98f), paint);
            // окна по бортам
            Part("winL", new Vector3(-W * 0.505f, baseY + 1.72f, -L * 0.02f), new Vector3(0.04f, 0.80f, L * 0.86f), glass);
            Part("winR", new Vector3(W * 0.505f, baseY + 1.72f, -L * 0.02f), new Vector3(0.04f, 0.80f, L * 0.86f), glass);
            Part("windshield", new Vector3(0f, baseY + 1.70f, L * 0.49f), new Vector3(W * 0.90f, 1.00f, 0.05f), glass, new Vector3(-4f, 0f, 0f));
            Part("rearGlass", new Vector3(0f, baseY + 1.70f, -L * 0.49f), new Vector3(W * 0.86f, 0.80f, 0.05f), glass);
            Part("roofCap", new Vector3(0f, baseY + 2.42f, 0f), new Vector3(W * 0.96f, 0.08f, L * 0.94f), paint);
            Part("acBox", new Vector3(0f, baseY + 2.52f, -L * 0.18f), new Vector3(W * 0.4f, 0.18f, L * 0.20f), trim);
            // двери
            Part("doorFront", new Vector3(-W * 0.505f, baseY + 1.05f, L * 0.32f), new Vector3(0.06f, 1.70f, 0.90f), trim);
            Part("doorMid", new Vector3(-W * 0.505f, baseY + 1.05f, -L * 0.08f), new Vector3(0.06f, 1.70f, 0.90f), trim);
            Part("frontBumper", new Vector3(0f, baseY - 0.06f, L * 0.5f - 0.06f), new Vector3(W * 1.01f, 0.40f, 0.16f), trim);
            Part("rearBumper", new Vector3(0f, baseY - 0.06f, -L * 0.5f + 0.06f), new Vector3(W * 1.01f, 0.40f, 0.16f), trim);
            Part("stripe", new Vector3(0f, baseY + 0.66f, 0f), new Vector3(W * 1.002f, 0.14f, L * 0.97f), Art.Paint(new Color(0.15f, 0.35f, 0.65f)));
            for (int s = -1; s <= 1; s += 2)
            {
                Part("head" + s, new Vector3(s * W * 0.34f, baseY + 0.42f, L * 0.5f - 0.02f), new Vector3(W * 0.20f, 0.18f, 0.07f), lightF);
                Part("tail" + s, new Vector3(s * W * 0.38f, baseY + 0.42f, -L * 0.5f + 0.02f), new Vector3(W * 0.16f, 0.20f, 0.06f), lightR);
                Part("mirror" + s, new Vector3(s * (W * 0.5f + 0.14f), baseY + 2.0f, L * 0.44f), new Vector3(0.26f, 0.14f, 0.08f), trim);
            }
            Art.Label("АТАГИНСК · МАРШРУТ 7", Body, new Vector3(-W * 0.51f, baseY + 0.95f, -L * 0.02f), 0.24f, new Color(0.10f, 0.18f, 0.35f), new Vector3(0f, -90f, 0f));
            // маршрутоуказатель
            Part("routeSign", new Vector3(0f, baseY + 1.55f, L * 0.492f), new Vector3(W * 0.55f, 0.24f, 0.03f), Art.Emissive(new Color(1f, 0.55f, 0.1f), 1.1f));
        }

        // ──────────────────────────────────────────────────────────── кибертрак

        void BuildCyber(CarProfile p)
        {
            float L = p.Length, W = p.Width, r = p.WheelRadius;
            float baseY = r + 0.10f;
            var metal = Art.Metal(new Color(0.66f, 0.67f, 0.70f));
            Part("lower", new Vector3(0f, baseY, 0f), new Vector3(W, 0.44f, L * 0.99f), metal);
            Part("body", new Vector3(0f, baseY + 0.42f, 0f), new Vector3(W * 0.99f, 0.36f, L * 0.98f), metal);
            // клиновидный верх: две плиты под углом
            Part("frontSlope", new Vector3(0f, baseY + 0.90f, L * 0.22f), new Vector3(W * 0.93f, 0.08f, L * 0.56f), metal, new Vector3(-13f, 0f, 0f));
            Part("rearSlope", new Vector3(0f, baseY + 0.90f, -L * 0.24f), new Vector3(W * 0.93f, 0.08f, L * 0.52f), metal, new Vector3(13f, 0f, 0f));
            Part("peak", new Vector3(0f, baseY + 1.02f, -L * 0.02f), new Vector3(W * 0.90f, 0.10f, 0.20f), metal);
            Part("glassL", new Vector3(-W * 0.44f, baseY + 0.92f, 0.0f), new Vector3(0.05f, 0.28f, L * 0.40f), glass);
            Part("glassR", new Vector3(W * 0.44f, baseY + 0.92f, 0.0f), new Vector3(0.05f, 0.28f, L * 0.40f), glass);
            Part("lightBar", new Vector3(0f, baseY + 0.72f, L * 0.492f), new Vector3(W * 0.96f, 0.07f, 0.05f), Art.Emissive(new Color(1f, 0.97f, 0.9f), 2f));
            Part("tailBar", new Vector3(0f, baseY + 0.72f, -L * 0.492f), new Vector3(W * 0.96f, 0.07f, 0.05f), Art.Emissive(new Color(0.9f, 0.12f, 0.12f), 1.8f));
            Part("bumperF", new Vector3(0f, baseY - 0.06f, L * 0.5f - 0.05f), new Vector3(W * 1.01f, 0.28f, 0.14f), trim);
            Part("bumperR", new Vector3(0f, baseY - 0.06f, -L * 0.5f + 0.05f), new Vector3(W * 1.01f, 0.28f, 0.14f), trim);
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0) ? -1f : 1f;
                float sz = (i < 2) ? 1f : -1f;
                Part("arch" + i, new Vector3(sx * (W * 0.5f - 0.02f), r + 0.22f, sz * p.WheelBase * 0.5f), new Vector3(0.10f, 0.50f, r * 2.8f), trim);
            }
        }
    }
}
