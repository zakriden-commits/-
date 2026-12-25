using UnityEngine;

namespace Ataginsk
{
    /// <summary>
    /// Кузов машины из гладких процедурных мешей: скруглённый силуэт, остекление, фары,
    /// бамперы, зеркала, диски со спицами, спойлеры, номерные знаки.
    /// </summary>
    public class CarVisual : MonoBehaviour
    {
        public Transform[] Wheels = new Transform[4];
        public Transform Seat;
        public Transform DoorPoint;
        public GameObject DriverDummy;
        public Transform Body;

        Material paint, paintDark, trim, glass, chrome, lightF, lightR, rubber, rim, plateMat, interior;

        public static CarVisual Build(Transform root, CarProfile p)
        {
            var go = new GameObject("Visual");
            go.transform.SetParent(root, false);
            var v = go.AddComponent<CarVisual>();
            v.Body = go.transform;

            v.paint = Art.Paint(p.Color);
            v.paintDark = Art.Paint(p.Color * 0.72f);
            v.trim = Art.Mat(new Color(0.075f, 0.078f, 0.085f), 0.35f, 0.55f);
            v.glass = Art.Glass(new Color(0.08f, 0.12f, 0.17f));
            v.chrome = Art.Metal(new Color(0.82f, 0.84f, 0.88f));
            v.lightF = Art.Emissive(new Color(1f, 0.96f, 0.85f), 1.7f);
            v.lightR = Art.Emissive(new Color(0.90f, 0.10f, 0.10f), 1.5f);
            v.rubber = Art.Mat(new Color(0.05f, 0.05f, 0.055f), 0f, 0.16f);
            v.rim = Art.Metal(new Color(0.74f, 0.75f, 0.78f));
            v.plateMat = Art.Mat(new Color(0.93f, 0.93f, 0.90f), 0f, 0.3f);
            v.interior = Art.Carpet(new Color(0.14f, 0.14f, 0.16f));

            // если в Assets/Resources/Models лежит настоящая модель (sedan.fbx и т.п.) — берём её
            var modelKey = p.Style.ToString().ToLowerInvariant();
            var external = ModelLibrary.Spawn(modelKey, v.Body, Vector3.zero, p.Length, v.paint);
            if (external == null) v.BuildBody(p);
            if (p.IsTaxi) v.AddTaxiSign(p);
            if (p.IsPolice) v.AddLightbar(p);
            v.AddWheels(p);
            v.AddInterior(p);
            return v;
        }

        // ─────────────────────────────────────────────────── корпус

        void BuildBody(CarProfile p)
        {
            switch (p.Style)
            {
                case BodyStyle.Bus: BuildBus(p); break;
                case BodyStyle.Cyber: BuildCyber(p); break;
                case BodyStyle.Van: BuildVan(p); break;
                case BodyStyle.Pickup: BuildPickup(p); break;
                case BodyStyle.Suv: BuildSuv(p); break;
                case BodyStyle.Sport: BuildSport(p); break;
                case BodyStyle.Hatch: BuildCar(p, true); break;
                default: BuildCar(p, false); break;
            }
        }

        /// <summary>Седан / хэтчбек / универсал.</summary>
        void BuildCar(CarProfile p, bool hatch)
        {
            float L = p.Length, W = p.Width, H = p.Height, r = p.WheelRadius;
            float bottom = r * 0.62f;
            float bodyH = Mathf.Max(0.45f, H - bottom);

            MeshLib.ShellObject("body", Body, new Vector3(0f, bottom, 0f), L, W, bodyH, paint,
                                0.17f, 0.11f, 5f, 30, 26);

            // пороги
            MeshLib.RoundedBoxObject("skirtL", Body, new Vector3(-W * 0.47f, bottom + 0.09f, 0f),
                                     new Vector3(0.09f, 0.17f, L * 0.62f), paintDark, 5f, 6, 10);
            MeshLib.RoundedBoxObject("skirtR", Body, new Vector3(W * 0.47f, bottom + 0.09f, 0f),
                                     new Vector3(0.09f, 0.17f, L * 0.62f), paintDark, 5f, 6, 10);

            // салон-остекление
            float cabL = hatch ? L * 0.48f : L * 0.44f;
            float cabZ = hatch ? -L * 0.08f : -L * 0.03f;
            float cabH = bodyH * 0.60f;
            float cabY = bottom + bodyH * 0.62f;
            MeshLib.RoundedBoxObject("glazing", Body, new Vector3(0f, cabY, cabZ),
                                     new Vector3(W * 0.88f, cabH, cabL), glass, 3.2f, 10, 18, false);

            // крыша
            MeshLib.RoundedBoxObject("roof", Body, new Vector3(0f, cabY + cabH * 0.42f, cabZ + (hatch ? 0.05f : 0.06f)),
                                     new Vector3(W * 0.80f, 0.09f, cabL * 0.86f), paint, 4.5f, 8, 16);

            // стойки
            MeshLib.RoundedBoxObject("pillarA", Body, new Vector3(0f, cabY, cabZ + cabL * 0.47f),
                                     new Vector3(W * 0.86f, cabH * 0.9f, 0.06f), paintDark, 3f, 6, 10, false);

            AddBumpers(p, bottom, bodyH);
            AddLights(p, bottom, bodyH);
            AddMirrors(p, cabY);
            AddPlate(p, bottom);
        }

        void AddBumpers(CarProfile p, float bottom, float bodyH)
        {
            float L = p.Length, W = p.Width, r = p.WheelRadius;
            MeshLib.RoundedBoxObject("bumperF", Body, new Vector3(0f, bottom + 0.10f, L * 0.49f),
                                     new Vector3(W * 0.96f, 0.26f, 0.30f), trim, 4f, 8, 14);
            MeshLib.RoundedBoxObject("bumperR", Body, new Vector3(0f, bottom + 0.10f, -L * 0.49f),
                                     new Vector3(W * 0.96f, 0.26f, 0.28f), trim, 4f, 8, 14);
            MeshLib.RoundedBoxObject("grille", Body, new Vector3(0f, bottom + 0.34f, L * 0.495f),
                                     new Vector3(W * 0.48f, 0.14f, 0.06f), trim, 3f, 6, 12, false);
            MeshLib.RoundedBoxObject("exhaust", Body, new Vector3(W * 0.22f, r * 0.5f, -L * 0.5f),
                                     new Vector3(0.09f, 0.09f, 0.16f), chrome, 3f, 6, 10, false);
        }

        void AddLights(CarProfile p, float bottom, float bodyH)
        {
            float L = p.Length, W = p.Width;
            float y = bottom + bodyH * 0.52f;
            for (int s = -1; s <= 1; s += 2)
            {
                MeshLib.RoundedBoxObject("head" + s, Body, new Vector3(s * W * 0.33f, y, L * 0.485f),
                                         new Vector3(W * 0.24f, 0.13f, 0.10f), lightF, 3f, 6, 10, false);
                MeshLib.RoundedBoxObject("tail" + s, Body, new Vector3(s * W * 0.35f, y, -L * 0.487f),
                                         new Vector3(W * 0.22f, 0.12f, 0.08f), lightR, 3f, 6, 10, false);
            }
        }

        void AddMirrors(CarProfile p, float y)
        {
            float W = p.Width;
            for (int s = -1; s <= 1; s += 2)
            {
                Art.Box("mirrorArm" + s, Body, new Vector3(s * (W * 0.5f + 0.05f), y, p.Length * 0.12f),
                        new Vector3(0.10f, 0.04f, 0.04f), trim, false);
                MeshLib.RoundedBoxObject("mirror" + s, Body, new Vector3(s * (W * 0.5f + 0.12f), y + 0.02f, p.Length * 0.12f),
                                         new Vector3(0.12f, 0.08f, 0.16f), paintDark, 4f, 6, 10, false);
            }
        }

        void AddPlate(CarProfile p, float bottom)
        {
            Art.Box("plateF", Body, new Vector3(0f, bottom + 0.02f, p.Length * 0.505f),
                    new Vector3(0.36f, 0.09f, 0.02f), plateMat, false);
            Art.Label(p.Plate, Body, new Vector3(0f, bottom + 0.02f, p.Length * 0.512f), 0.055f, new Color(0.1f, 0.1f, 0.12f), Vector3.zero);
        }

        // ─────────────────────────────────────────────────── спорт

        void BuildSport(CarProfile p)
        {
            float L = p.Length, W = p.Width, H = p.Height, r = p.WheelRadius;
            float bottom = r * 0.58f;
            float bodyH = Mathf.Max(0.40f, H - bottom);

            MeshLib.ShellObject("body", Body, new Vector3(0f, bottom, 0f), L, W, bodyH, paint,
                                0.22f, 0.14f, 6f, 32, 28);

            float cabH = bodyH * 0.46f;
            float cabY = bottom + bodyH * 0.66f;
            float cabL = L * 0.34f;
            MeshLib.RoundedBoxObject("glazing", Body, new Vector3(0f, cabY, -L * 0.06f),
                                     new Vector3(W * 0.82f, cabH, cabL), glass, 3f, 10, 18, false);
            MeshLib.RoundedBoxObject("roof", Body, new Vector3(0f, cabY + cabH * 0.42f, -L * 0.06f),
                                     new Vector3(W * 0.74f, 0.08f, cabL * 0.82f), paint, 4.5f, 8, 16);

            AddBumpers(p, bottom, bodyH);
            AddLights(p, bottom, bodyH);
            AddMirrors(p, cabY);
            AddPlate(p, bottom);

            // антикрыло
            for (int s = -1; s <= 1; s += 2)
                Art.Box("wingPost" + s, Body, new Vector3(s * W * 0.30f, bottom + bodyH * 0.62f, -L * 0.45f),
                        new Vector3(0.05f, 0.16f, 0.05f), trim, false);
            MeshLib.RoundedBoxObject("wing", Body, new Vector3(0f, bottom + bodyH * 0.72f, -L * 0.45f),
                                     new Vector3(W * 0.86f, 0.05f, 0.26f), paintDark, 4f, 6, 12, false);

            // сплиттер и диффузор
            MeshLib.RoundedBoxObject("splitter", Body, new Vector3(0f, r * 0.30f, L * 0.50f),
                                     new Vector3(W * 0.92f, 0.05f, 0.22f), trim, 4f, 6, 12, false);
        }

        // ─────────────────────────────────────────────────── внедорожник

        void BuildSuv(CarProfile p)
        {
            float L = p.Length, W = p.Width, H = p.Height, r = p.WheelRadius;
            float bottom = r * 0.70f;
            float bodyH = Mathf.Max(0.60f, H - bottom - 0.05f);

            MeshLib.ShellObject("body", Body, new Vector3(0f, bottom, 0f), L, W, bodyH * 0.82f, paint,
                                0.10f, 0.06f, 6.5f, 28, 26);

            float cabL = L * 0.58f;
            float cabH = bodyH * 0.55f;
            float cabY = bottom + bodyH * 0.62f;
            MeshLib.RoundedBoxObject("glazing", Body, new Vector3(0f, cabY, -L * 0.02f),
                                     new Vector3(W * 0.90f, cabH, cabL), glass, 3.6f, 10, 18, false);
            MeshLib.RoundedBoxObject("roof", Body, new Vector3(0f, cabY + cabH * 0.44f, -L * 0.02f),
                                     new Vector3(W * 0.86f, 0.10f, cabL * 0.94f), paint, 5f, 8, 16);

            // рейлинги
            for (int s = -1; s <= 1; s += 2)
                Art.Box("rail" + s, Body, new Vector3(s * W * 0.34f, cabY + cabH * 0.52f, -L * 0.02f),
                        new Vector3(0.05f, 0.05f, cabL * 0.9f), trim, false);

            AddBumpers(p, bottom, bodyH);
            AddLights(p, bottom, bodyH);
            AddMirrors(p, cabY);
            AddPlate(p, bottom);
        }

        // ─────────────────────────────────────────────────── пикап

        void BuildPickup(CarProfile p)
        {
            float L = p.Length, W = p.Width, H = p.Height, r = p.WheelRadius;
            float bottom = r * 0.70f;
            float bodyH = Mathf.Max(0.55f, H - bottom - 0.10f);

            MeshLib.ShellObject("body", Body, new Vector3(0f, bottom, 0.02f), L, W, bodyH * 0.78f, paint,
                                0.10f, 0.05f, 6.5f, 28, 26);

            float cabL = L * 0.34f;
            float cabH = bodyH * 0.58f;
            float cabY = bottom + bodyH * 0.60f;
            float cabZ = L * 0.16f;
            MeshLib.RoundedBoxObject("glazing", Body, new Vector3(0f, cabY, cabZ),
                                     new Vector3(W * 0.88f, cabH, cabL), glass, 3.6f, 10, 18, false);
            MeshLib.RoundedBoxObject("roof", Body, new Vector3(0f, cabY + cabH * 0.44f, cabZ),
                                     new Vector3(W * 0.84f, 0.10f, cabL * 0.92f), paint, 5f, 8, 16);

            // кузов-борт
            float bedZ = -L * 0.22f;
            MeshLib.RoundedBoxObject("bedBottom", Body, new Vector3(0f, bottom + 0.30f, bedZ),
                                     new Vector3(W * 0.92f, 0.08f, L * 0.46f), paintDark, 4f, 6, 12, false);
            for (int s = -1; s <= 1; s += 2)
                MeshLib.RoundedBoxObject("bedSide" + s, Body, new Vector3(s * W * 0.44f, bottom + 0.44f, bedZ),
                                         new Vector3(0.08f, 0.30f, L * 0.46f), paint, 4f, 6, 12, false);
            MeshLib.RoundedBoxObject("tailgate", Body, new Vector3(0f, bottom + 0.44f, bedZ - L * 0.23f),
                                     new Vector3(W * 0.92f, 0.30f, 0.08f), paint, 4f, 6, 12, false);

            AddBumpers(p, bottom, bodyH);
            AddLights(p, bottom, bodyH);
            AddMirrors(p, cabY);
            AddPlate(p, bottom);
        }

        // ─────────────────────────────────────────────────── фургон

        void BuildVan(CarProfile p)
        {
            float L = p.Length, W = p.Width, H = p.Height, r = p.WheelRadius;
            float bottom = r * 0.66f;
            float bodyH = Mathf.Max(0.85f, H - bottom);

            MeshLib.ShellObject("body", Body, new Vector3(0f, bottom, 0f), L, W, bodyH, paint,
                                0.06f, 0.03f, 7.5f, 26, 26);

            // лобовое стекло и боковые окна кабины
            MeshLib.RoundedBoxObject("windshield", Body, new Vector3(0f, bottom + bodyH * 0.68f, L * 0.44f),
                                     new Vector3(W * 0.84f, bodyH * 0.34f, 0.10f), glass, 3f, 8, 14, false);
            for (int s = -1; s <= 1; s += 2)
                MeshLib.RoundedBoxObject("sideWindow" + s, Body, new Vector3(s * W * 0.47f, bottom + bodyH * 0.68f, L * 0.30f),
                                         new Vector3(0.06f, bodyH * 0.30f, L * 0.18f), glass, 3f, 8, 12, false);

            AddBumpers(p, bottom, bodyH);
            AddLights(p, bottom, bodyH);
            AddMirrors(p, bottom + bodyH * 0.72f);
            AddPlate(p, bottom);
        }

        // ─────────────────────────────────────────────────── автобус

        void BuildBus(CarProfile p)
        {
            float L = p.Length, W = p.Width, H = p.Height, r = p.WheelRadius;
            float bottom = r * 0.55f;
            float bodyH = Mathf.Max(1.2f, H - bottom);

            MeshLib.ShellObject("body", Body, new Vector3(0f, bottom, 0f), L, W, bodyH, paint,
                                0.02f, 0.02f, 9f, 24, 26);

            // лента окон по бортам
            for (int s = -1; s <= 1; s += 2)
                MeshLib.RoundedBoxObject("windowStrip" + s, Body, new Vector3(s * W * 0.48f, bottom + bodyH * 0.66f, 0f),
                                         new Vector3(0.06f, bodyH * 0.30f, L * 0.80f), glass, 3f, 8, 14, false);

            // лобовое и заднее
            MeshLib.RoundedBoxObject("windshield", Body, new Vector3(0f, bottom + bodyH * 0.62f, L * 0.475f),
                                     new Vector3(W * 0.86f, bodyH * 0.40f, 0.10f), glass, 3f, 8, 14, false);

            // двери
            for (int s = -1; s <= 1; s += 2)
                MeshLib.RoundedBoxObject("door" + s, Body, new Vector3(s * W * 0.485f, bottom + bodyH * 0.38f, L * 0.28f),
                                         new Vector3(0.05f, bodyH * 0.55f, 0.95f), paintDark, 4f, 6, 10, false);

            // маршрутная вывеска
            Art.Box("signBoard", Body, new Vector3(0f, bottom + bodyH * 0.86f, L * 0.49f),
                    new Vector3(1.7f, 0.26f, 0.05f), Art.Mat(new Color(0.05f, 0.05f, 0.06f)), false);
            Art.Label("№7  ВОКЗАЛ", Body, new Vector3(0f, bottom + bodyH * 0.86f, L * 0.515f), 0.16f,
                      new Color(1f, 0.82f, 0.25f), Vector3.zero);

            AddBumpers(p, bottom, bodyH);
            AddLights(p, bottom, bodyH);
            AddPlate(p, bottom);
        }

        // ─────────────────────────────────────────────────── кибертрак

        void BuildCyber(CarProfile p)
        {
            float L = p.Length, W = p.Width, H = p.Height, r = p.WheelRadius;
            float bottom = r * 0.68f;
            float bodyH = Mathf.Max(0.55f, H - bottom);

            // гранёный корпус — низкая степень скругления
            MeshLib.ShellObject("body", Body, new Vector3(0f, bottom, 0f), L, W, bodyH * 0.72f, paint,
                                0.06f, 0.04f, 12f, 18, 30);

            // «палатка» кабины — треугольная призма
            var roof = new GameObject("roofPrism");
            roof.transform.SetParent(Body, false);
            roof.transform.localPosition = new Vector3(0f, bottom + bodyH * 0.66f, L * 0.05f);
            var mf = roof.AddComponent<MeshFilter>();
            mf.sharedMesh = Prism(L * 0.44f, W * 0.92f, bodyH * 0.46f);
            var mr = roof.AddComponent<MeshRenderer>();
            mr.sharedMaterial = paint;

            MeshLib.RoundedBoxObject("windshield", Body, new Vector3(0f, bottom + bodyH * 0.60f, L * 0.30f),
                                     new Vector3(W * 0.80f, bodyH * 0.30f, 0.10f), glass, 3f, 8, 12, false);

            // световая полоса вместо фар
            MeshLib.RoundedBoxObject("lightBar", Body, new Vector3(0f, bottom + bodyH * 0.46f, L * 0.49f),
                                     new Vector3(W * 0.92f, 0.07f, 0.06f), lightF, 3f, 6, 12, false);
            MeshLib.RoundedBoxObject("tailBar", Body, new Vector3(0f, bottom + bodyH * 0.46f, -L * 0.49f),
                                     new Vector3(W * 0.92f, 0.07f, 0.06f), lightR, 3f, 6, 12, false);

            AddBumpers(p, bottom, bodyH);
            AddPlate(p, bottom);
        }

        static Mesh Prism(float length, float width, float height)
        {
            var verts = new Vector3[]
            {
                new Vector3(-width * 0.5f, 0f, -length * 0.5f),
                new Vector3( width * 0.5f, 0f, -length * 0.5f),
                new Vector3( width * 0.5f, 0f,  length * 0.5f),
                new Vector3(-width * 0.5f, 0f,  length * 0.5f),
                new Vector3(-width * 0.5f, height, -length * 0.28f),
                new Vector3( width * 0.5f, height, -length * 0.28f),
                new Vector3( width * 0.5f, height,  length * 0.28f),
                new Vector3(-width * 0.5f, height,  length * 0.28f)
            };
            var tris = new int[]
            {
                0,1,2, 0,2,3,          // низ
                4,6,5, 4,7,6,          // верх
                0,4,5, 0,5,1,          // перед
                3,2,6, 3,6,7,          // зад
                0,3,7, 0,7,4,          // левый
                1,5,6, 1,6,2           // правый
            };
            var m = new Mesh();
            m.name = "Prism";
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ─────────────────────────────────────────────────── колёса

        void AddWheels(CarProfile p)
        {
            float x = p.Track * 0.5f - 0.02f;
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
                Art.Cyl("rimFace", anchor.transform, Vector3.zero, p.WheelRadius * 0.66f, p.WheelWidth * 1.04f, rim, false, true);
                Art.Cyl("rimInner", anchor.transform, Vector3.zero, p.WheelRadius * 0.34f, p.WheelWidth * 1.06f, trim, false, true);
                Art.Blob("hub", anchor.transform, Vector3.zero, Vector3.one * p.WheelRadius * 0.28f, chrome);

                for (int s = 0; s < 5; s++)
                {
                    var spoke = Art.Box("spoke" + s, anchor.transform, Vector3.zero,
                                        new Vector3(0.05f, p.WheelRadius * 1.18f, 0.035f), paintDark, false);
                    spoke.transform.localRotation = Quaternion.Euler(0f, 0f, s * 36f);
                    spoke.transform.localPosition = Vector3.zero;
                }

                Wheels[i] = anchor.transform;
            }
        }

        // ─────────────────────────────────────────────────── салон

        void AddInterior(CarProfile p)
        {
            bool bus = p.Style == BodyStyle.Bus;
            float seatX = -p.Width * 0.20f;
            float seatY = bus ? p.Height * 0.52f : (p.WheelRadius + 0.55f);
            float seatZ = bus ? p.Length * 0.36f : p.Length * 0.02f;

            var seatGo = new GameObject("Seat");
            seatGo.transform.SetParent(Body, false);
            seatGo.transform.localPosition = new Vector3(seatX, seatY, seatZ);
            Seat = seatGo.transform;

            var door = new GameObject("DoorPoint");
            door.transform.SetParent(Body, false);
            door.transform.localPosition = new Vector3(-(p.Width * 0.5f + 0.7f), 0.05f, seatZ);
            DoorPoint = door.transform;

            // сиденье и спинка
            MeshLib.RoundedBoxObject("seatBase", Body, new Vector3(seatX, seatY - 0.34f, seatZ + 0.02f),
                                     new Vector3(0.42f, 0.14f, 0.46f), interior, 5f, 6, 10, false);
            MeshLib.RoundedBoxObject("seatBack", Body, new Vector3(seatX, seatY - 0.10f, seatZ - 0.22f),
                                     new Vector3(0.42f, 0.46f, 0.12f), interior, 5f, 6, 10, false);

            if (!bus)
            {
                var wheel = Art.Cyl("steering", Body, new Vector3(seatX, seatY + 0.14f, seatZ + 0.40f),
                                    0.16f, 0.045f, trim, false, false);
                wheel.transform.localRotation = Quaternion.Euler(68f, 0f, 0f);
                Art.Cyl("steerCol", Body, new Vector3(seatX, seatY + 0.06f, seatZ + 0.50f), 0.04f, 0.26f, trim, false, false)
                    .transform.localRotation = Quaternion.Euler(68f, 0f, 0f);
            }

            // водитель-заглушка (виден, когда за рулём игрок)
            var dummy = new GameObject("DriverDummy");
            dummy.transform.SetParent(Body, false);
            dummy.transform.localPosition = new Vector3(seatX, seatY - 0.34f, seatZ);

            var skin = Art.Mat(new Color(0.84f, 0.68f, 0.56f), 0f, 0.25f);
            var shirt = Art.Carpet(new Color(0.22f, 0.30f, 0.45f));
            Art.Capsule("torso", dummy.transform, new Vector3(0f, 0.30f, 0f), 0.16f, 0.44f, shirt, false, new Vector3(1f, 1f, 0.7f));
            Art.Blob("head", dummy.transform, new Vector3(0f, 0.66f, 0.02f), new Vector3(0.21f, 0.23f, 0.21f), skin);
            Art.Capsule("armL", dummy.transform, new Vector3(-0.20f, 0.30f, 0.10f), 0.055f, 0.34f, shirt, false, null)
                .transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
            Art.Capsule("armR", dummy.transform, new Vector3(0.20f, 0.30f, 0.10f), 0.055f, 0.34f, shirt, false, null)
                .transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
            dummy.SetActive(false);
            DriverDummy = dummy;
        }

        // ─────────────────────────────────────────────────── опознавательные знаки

        void AddTaxiSign(CarProfile p)
        {
            float y = p.WheelRadius * 0.62f + (p.Height - p.WheelRadius * 0.62f) + 0.12f;
            MeshLib.RoundedBoxObject("taxiSign", Body, new Vector3(0f, y, -p.Length * 0.03f),
                                     new Vector3(0.62f, 0.20f, 0.26f), Art.Emissive(new Color(1f, 0.85f, 0.20f), 0.6f), 4f, 6, 10, false);
            Art.Label("ТАКСИ", Body, new Vector3(0f, y, -p.Length * 0.03f + 0.14f), 0.11f, new Color(0.15f, 0.12f, 0.05f), Vector3.zero);
        }

        void AddLightbar(CarProfile p)
        {
            float y = p.WheelRadius * 0.62f + (p.Height - p.WheelRadius * 0.62f) + 0.10f;
            MeshLib.RoundedBoxObject("barBase", Body, new Vector3(0f, y, -p.Length * 0.02f),
                                     new Vector3(1.10f, 0.10f, 0.24f), trim, 4f, 6, 10, false);
            MeshLib.RoundedBoxObject("barBlue", Body, new Vector3(-0.26f, y + 0.07f, -p.Length * 0.02f),
                                     new Vector3(0.44f, 0.10f, 0.20f), Art.Emissive(new Color(0.20f, 0.45f, 1f), 2.2f), 4f, 6, 10, false);
            MeshLib.RoundedBoxObject("barRed", Body, new Vector3(0.26f, y + 0.07f, -p.Length * 0.02f),
                                     new Vector3(0.44f, 0.10f, 0.20f), Art.Emissive(new Color(1f, 0.18f, 0.18f), 2.2f), 4f, 6, 10, false);
        }
    }
}
