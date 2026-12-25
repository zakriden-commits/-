using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    /// <summary>Сборка Атагинского района: сетка улиц, тротуары, дома, вокзал, ФСБ, КПЗ, магазины, автосалон.</summary>
    public static class WorldBuilder
    {
        public const float RoadHalf = 8f;      // половина ширины дороги
        public const float BlockInner = 92f;   // граница кварталов
        public const float Extent = 190f;

        public static WorldData Build(Transform root)
        {
            var w = new WorldData();
            var district = Art.Node("AtaginskDistrict", root, Vector3.zero).transform;
            w.Root = district;

            Ground(district);
            Roads(district);
            Sidewalks(district);
            Markings(district);

            Landmarks.Station(district, w);
            Landmarks.Fsb(district, w);
            Landmarks.Kpk(district, w);
            Landmarks.Shop(district, w);
            Landmarks.Dealership(district, w);
            Landmarks.Tuning(district, w);
            Landmarks.Hospital(district, w);

            GenericBuildings(district);
            StreetProps(district);
            Points(district, w);

            return w;
        }

        // ─────────────────────────────────────────────────────────── земля и дороги

        static void Ground(Transform parent)
        {
            var grass = Art.TexMat(Tex.Grass, new Color(0.92f, 0.95f, 0.9f), 0.05f, 0f, new Vector2(60f, 60f));
            Art.Box("Ground", parent, new Vector3(0f, -0.5f, 0f), new Vector3(520f, 1f, 520f), grass, true);
        }

        static void Road(Transform parent, Vector3 center, float width, float length, bool alongZ, int index)
        {
            var mat = Art.TexMat(Tex.Asphalt, Color.white, 0.12f, 0f,
                                 alongZ ? new Vector2(width / 9f, length / 9f) : new Vector2(length / 9f, width / 9f),
                                 Tex.AsphaltNormal, 1.0f);
            Vector3 size = alongZ ? new Vector3(width, 0.10f, length) : new Vector3(length, 0.10f, width);
            Art.Box("Road" + index, parent, new Vector3(center.x, 0.02f, center.z), size, mat, true);
        }

        static void Roads(Transform parent)
        {
            int i = 0;
            float[] coords = { -100f, 0f, 100f };
            for (int k = 0; k < coords.Length; k++)
            {
                Road(parent, new Vector3(coords[k], 0f, 0f), RoadHalf * 2f, Extent * 2f, true, i++);
                Road(parent, new Vector3(0f, 0f, coords[k]), RoadHalf * 2f, Extent * 2f, false, i++);
            }
        }

        static void Sidewalks(Transform parent)
        {
            var mat = Art.TexMat(Tex.Concrete, new Color(0.95f, 0.94f, 0.9f), 0.1f, 0f, new Vector2(8f, 40f), Tex.ConcreteNormal, 0.6f);
            var matH = Art.TexMat(Tex.Concrete, new Color(0.95f, 0.94f, 0.9f), 0.1f, 0f, new Vector2(40f, 8f), Tex.ConcreteNormal, 0.6f);
            float[] coords = { -100f, 0f, 100f };

            for (int k = 0; k < coords.Length; k++)
            {
                // вдоль вертикальных дорог
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = coords[k] + s * (RoadHalf + 2f);
                    Art.Box("SidewalkV", parent, new Vector3(x, 0.08f, 0f), new Vector3(4f, 0.16f, Extent * 2f), mat, true);
                }
                // вдоль горизонтальных дорог
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = coords[k] + s * (RoadHalf + 2f);
                    Art.Box("SidewalkH", parent, new Vector3(0f, 0.08f, z), new Vector3(Extent * 2f, 0.16f, 4f), matH, true);
                }
            }

            // бордюры
            var curb = Art.Mat(new Color(0.72f, 0.71f, 0.68f), 0f, 0.15f);
            for (int k = 0; k < coords.Length; k++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Art.Box("CurbV", parent, new Vector3(coords[k] + s * (RoadHalf + 0.15f), 0.06f, 0f), new Vector3(0.3f, 0.24f, Extent * 2f), curb, false);
                    Art.Box("CurbH", parent, new Vector3(0f, 0.06f, coords[k] + s * (RoadHalf + 0.15f)), new Vector3(Extent * 2f, 0.24f, 0.3f), curb, false);
                }
            }
        }

        static void Markings(Transform parent)
        {
            var white = Art.Mat(new Color(0.94f, 0.94f, 0.9f), 0f, 0.25f);
            var yellow = Art.Mat(new Color(0.95f, 0.8f, 0.2f), 0f, 0.25f);
            float[] coords = { -100f, 0f, 100f };

            // прерывистая осевая
            for (int k = 0; k < coords.Length; k++)
            {
                for (float t = -Extent + 6f; t < Extent; t += 14f)
                {
                    if (Mathf.Abs(Mathf.Abs(t) - 100f) < 12f || Mathf.Abs(t) < 12f) continue;
                    Art.Box("DashV", parent, new Vector3(coords[k], 0.08f, t), new Vector3(0.3f, 0.02f, 4f), white, false);
                    Art.Box("DashH", parent, new Vector3(t, 0.08f, coords[k]), new Vector3(4f, 0.02f, 0.3f), white, false);
                }
            }

            // сплошные края
            for (int k = 0; k < coords.Length; k++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Art.Box("EdgeV", parent, new Vector3(coords[k] + s * 7.3f, 0.08f, 0f), new Vector3(0.2f, 0.02f, Extent * 2f), white, false);
                    Art.Box("EdgeH", parent, new Vector3(0f, 0.08f, coords[k] + s * 7.3f), new Vector3(Extent * 2f, 0.02f, 0.2f), white, false);
                }
            }

            // зебры на пяти перекрёстках
            Vector2[] crossings = { new Vector2(0f, 0f), new Vector2(0f, 100f), new Vector2(100f, 0f), new Vector2(-100f, 0f), new Vector2(0f, -100f) };
            for (int c = 0; c < crossings.Length; c++)
            {
                float cx = crossings[c].x, cz = crossings[c].y;
                for (int i = 0; i < 7; i++)
                {
                    float off = -5.4f + i * 1.8f;
                    Art.Box("Zebra", parent, new Vector3(cx + off, 0.085f, cz + 10.5f), new Vector3(1.0f, 0.02f, 2.6f), white, false);
                    Art.Box("Zebra", parent, new Vector3(cx + off, 0.085f, cz - 10.5f), new Vector3(1.0f, 0.02f, 2.6f), white, false);
                    Art.Box("Zebra", parent, new Vector3(cx + 10.5f, 0.085f, cz + off), new Vector3(2.6f, 0.02f, 1.0f), white, false);
                    Art.Box("Zebra", parent, new Vector3(cx - 10.5f, 0.085f, cz + off), new Vector3(2.6f, 0.02f, 1.0f), white, false);
                }
                // жёлтая разметка по центру перекрёстка
                Art.Box("Center", parent, new Vector3(cx, 0.083f, cz), new Vector3(3f, 0.02f, 3f), yellow, false);
            }
        }

        // ─────────────────────────────────────────────────────────── дома

        static void GenericBuildings(Transform parent)
        {
            // вокруг достопримечательностей
            Props.Building(parent, new Vector3(85f, 0f, 26f), 14f, 16f, 17f, 180f, Tex.FacadeA, new Color(0.92f, 0.9f, 0.86f), "АПТЕКА", new Color(0.2f, 0.75f, 0.4f), true);
            Props.Building(parent, new Vector3(-85f, 0f, 84f), 16f, 18f, 23f, 90f, Tex.FacadeB, new Color(0.9f, 0.9f, 0.92f), null, Color.white, false);
            Props.Building(parent, new Vector3(-22f, 0f, 78f), 16f, 14f, 19f, 180f, Tex.FacadeC, new Color(0.95f, 0.92f, 0.88f), "ПАРИКМАХЕРСКАЯ", new Color(1f, 0.7f, 0.25f), true);
            Props.Building(parent, new Vector3(-84f, 0f, -22f), 15f, 16f, 21f, 90f, Tex.FacadeA, new Color(0.9f, 0.92f, 0.9f), "КАФЕ «У ДЯДИ»", new Color(0.95f, 0.55f, 0.2f), true);
            Props.Building(parent, new Vector3(-20f, 0f, -86f), 16f, 14f, 18f, 0f, Tex.FacadeB, new Color(0.92f, 0.9f, 0.9f), null, Color.white, false);
            Props.Building(parent, new Vector3(85f, 0f, -22f), 14f, 15f, 20f, 270f, Tex.FacadeC, new Color(0.95f, 0.93f, 0.9f), "ШИНЫ И ДИСКИ", new Color(0.8f, 0.85f, 0.9f), true);
            Props.Building(parent, new Vector3(22f, 0f, -86f), 16f, 14f, 16f, 0f, Tex.FacadeA, new Color(0.9f, 0.9f, 0.88f), "СТОЛОВАЯ", new Color(0.9f, 0.8f, 0.3f), true);

            // дальний фон района — силуэт города
            float[] xs = { -150f, -120f, 120f, 150f };
            float[] zs = { -150f, -60f, 30f, 150f };
            int seed = 1;
            foreach (float x in xs)
            {
                foreach (float z in zs)
                {
                    float h = 14f + (seed % 5) * 5f;
                    float wdt = 14f + (seed % 3) * 4f;
                    Props.Building(parent, new Vector3(x, 0f, z), wdt, wdt, h, (seed * 37) % 360,
                                   seed % 2 == 0 ? Tex.FacadeB : Tex.FacadeD, new Color(0.9f, 0.9f, 0.94f), null, Color.white, false);
                    seed++;
                }
            }
            // дома по периметру
            for (int i = 0; i < 6; i++)
            {
                Props.Building(parent, new Vector3(-160f + i * 64f, 0f, 168f), 22f, 16f, 20f, 180f, Tex.FacadeD, new Color(0.88f, 0.88f, 0.92f), null, Color.white, false);
                Props.Building(parent, new Vector3(-160f + i * 64f, 0f, -168f), 22f, 16f, 18f, 0f, Tex.FacadeA, new Color(0.92f, 0.9f, 0.88f), null, Color.white, false);
            }

            // киоски у вокзала
            Kiosk(parent, new Vector3(14f, 0f, 26f), 180f, "ПРЕССА", new Color(0.15f, 0.45f, 0.75f));
            Kiosk(parent, new Vector3(86f, 0f, 46f), 270f, "ШАУРМА", new Color(0.85f, 0.35f, 0.15f));

            // билборды
            Props.Billboard(parent, new Vector3(-70f, 0f, 12f), 180f, "АТАГИНСК — ГОРОД, ГДЕ ВСЁ РЯДОМ", new Color(0.12f, 0.35f, 0.55f), Color.white);
            Props.Billboard(parent, new Vector3(70f, 0f, -12f), 0f, "AvtoDyadya: от Лады до Cybertruck", new Color(0.1f, 0.1f, 0.14f), new Color(0.25f, 0.85f, 1f));
        }

        static void Kiosk(Transform parent, Vector3 pos, float yaw, string sign, Color color)
        {
            var n = Art.Node("Kiosk", parent, pos);
            n.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Art.Box("body", n.transform, new Vector3(0f, 1.6f, 0f), new Vector3(4f, 3.2f, 3f), Art.Paint(color), true);
            Art.Box("roof", n.transform, new Vector3(0f, 3.3f, 0f), new Vector3(4.6f, 0.2f, 3.6f), Art.Mat(new Color(0.2f, 0.22f, 0.25f)), false);
            Art.Box("window", n.transform, new Vector3(0f, 1.9f, -1.53f), new Vector3(3f, 1.4f, 0.06f), Art.Glass(new Color(0.4f, 0.55f, 0.6f)), false);
            Art.Box("counter", n.transform, new Vector3(0f, 1.1f, -1.7f), new Vector3(3.2f, 0.15f, 0.5f), Art.Mat(new Color(0.5f, 0.4f, 0.28f)), true);
            Art.Label(sign, n.transform, new Vector3(0f, 3.0f, -1.55f), 0.65f, Color.white, Vector3.zero);
        }

        // ─────────────────────────────────────────────────────────── уличные объекты

        static void StreetProps(Transform parent)
        {
            float[] coords = { -100f, 0f, 100f };
            int seed = 7;

            for (int k = 0; k < coords.Length; k++)
            {
                for (float t = -140f; t <= 140f; t += 40f)
                {
                    // фонари по обе стороны вертикальных улиц
                    Props.Streetlight(parent, new Vector3(coords[k] + 10.5f, 0.15f, t), 180f);
                    Props.Streetlight(parent, new Vector3(coords[k] - 10.5f, 0.15f, t + 20f), 0f);
                    // деревья
                    if ((int)(t / 40f + 10f) % 2 == 0)
                    {
                        Props.Tree(parent, new Vector3(coords[k] + 11.5f, 0.15f, t + 12f), seed++);
                        Props.Tree(parent, new Vector3(coords[k] - 11.5f, 0.15f, t + 30f), seed++);
                    }
                    Props.Bin(parent, new Vector3(coords[k] + 10.2f, 0.15f, t + 8f));

                    // фонари по горизонтальным улицам
                    Props.Streetlight(parent, new Vector3(t, 0.15f, coords[k] + 10.5f), 90f);
                    Props.Streetlight(parent, new Vector3(t + 20f, 0.15f, coords[k] - 10.5f), 270f);
                }
            }

            // деревья и лавки на площади
            for (int i = 0; i < 6; i++)
            {
                Props.Tree(parent, new Vector3(26f + i * 9f, 0.15f, 23f), seed++);
                Props.Tree(parent, new Vector3(-30f - i * 8f, 0.15f, 20f), seed++);
            }
            for (int i = 0; i < 3; i++)
                Props.Bench(parent, new Vector3(-40f + i * 6f, 0.15f, 18f), 0f);

            // мусорки/грязь в переулках
            Props.TrashPile(parent, new Vector3(-70f, 0.15f, 34f), 3);
            Props.TrashPile(parent, new Vector3(74f, 0.15f, -34f), 9);
        }

        // ─────────────────────────────────────────────────────────── точки и маршруты

        static void Points(Transform parent, WorldData w)
        {
            // ── автобусные остановки
            BusStop(parent, w, new Vector3(20f, 0f, 13.2f), 180f, "Атагинский вокзал", new Vector3(20f, 0.25f, 3f));
            BusStop(parent, w, new Vector3(13.2f, 0f, 60f), 270f, "Улица Ленина", new Vector3(3f, 0.25f, 60f));
            BusStop(parent, w, new Vector3(-13.2f, 0f, 46f), 90f, "ФСБ", new Vector3(-3f, 0.25f, 46f));
            BusStop(parent, w, new Vector3(13.2f, 0f, -30f), 270f, "Магазин 24/7", new Vector3(3f, 0.25f, -30f));
            BusStop(parent, w, new Vector3(-13.2f, 0f, -70f), 90f, "AvtoDyadya", new Vector3(-3f, 0.25f, -70f));
            BusStop(parent, w, new Vector3(20f, 0f, -13.2f), 0f, "КПЗ · Вокзальная", new Vector3(20f, 0.25f, -3f));

            // ── точки заказов такси
            AddTaxi(w, new Vector3(34f, 0.25f, 4f), "У вокзала");
            AddTaxi(w, new Vector3(-34f, 0.25f, 4f), "У ФСБ");
            AddTaxi(w, new Vector3(4f, 0.25f, 84f), "Северная улица");
            AddTaxi(w, new Vector3(-4f, 0.25f, -84f), "Южная улица");
            AddTaxi(w, new Vector3(96f, 0.25f, 44f), "Восточный рынок");
            AddTaxi(w, new Vector3(-96f, 0.25f, -44f), "Западный рынок");
            AddTaxi(w, new Vector3(62f, 0.25f, 4f), "Центр");
            AddTaxi(w, new Vector3(-62f, 0.25f, -4f), "Центр-запад");
            AddTaxi(w, new Vector3(4f, 0.25f, -46f), "24/7");
            AddTaxi(w, new Vector3(-4f, 0.25f, 64f), "Поликлиника");

            // ── пешеходы
            w.PedSpawns.Add(new Vector3(44f, 0.2f, 26f));
            w.PedSpawns.Add(new Vector3(58f, 0.2f, 24f));
            w.PedSpawns.Add(new Vector3(30f, 0.2f, 30f));
            w.PedSpawns.Add(new Vector3(12f, 0.2f, 40f));
            w.PedSpawns.Add(new Vector3(-12f, 0.2f, 34f));
            w.PedSpawns.Add(new Vector3(-40f, 0.2f, 14f));
            w.PedSpawns.Add(new Vector3(40f, 0.2f, -14f));
            w.PedSpawns.Add(new Vector3(12f, 0.2f, -24f));
            w.PedSpawns.Add(new Vector3(-12f, 0.2f, -30f));
            w.PedSpawns.Add(new Vector3(30f, 0.2f, -22f));
            w.PedSpawns.Add(new Vector3(-30f, 0.2f, -14f));
            w.PedSpawns.Add(new Vector3(70f, 0.2f, 14f));
            w.PedSpawns.Add(new Vector3(-70f, 0.2f, -14f));
            w.PedSpawns.Add(new Vector3(12f, 0.2f, 90f));
            w.PedSpawns.Add(new Vector3(-12f, 0.2f, -90f));

            // ── дорожные точки для такси/пешеходов/трафика
            w.RoadPoints.Add(new Vector3(0f, 0.2f, 0f));
            w.RoadPoints.Add(new Vector3(100f, 0.2f, 0f));
            w.RoadPoints.Add(new Vector3(-100f, 0.2f, 0f));
            w.RoadPoints.Add(new Vector3(0f, 0.2f, 100f));
            w.RoadPoints.Add(new Vector3(0f, 0.2f, -100f));
            w.RoadPoints.Add(new Vector3(46f, 0.2f, 0f));
            w.RoadPoints.Add(new Vector3(-46f, 0.2f, 0f));
            w.RoadPoints.Add(new Vector3(0f, 0.2f, 46f));
            w.RoadPoints.Add(new Vector3(0f, 0.2f, -46f));

            // ── маршруты трафика
            var ring = new List<Vector3>
            {
                new Vector3(-96f, 0.25f, -96f),
                new Vector3(-96f, 0.25f, 96f),
                new Vector3(96f, 0.25f, 96f),
                new Vector3(96f, 0.25f, -96f)
            };
            w.TrafficLoops.Add(ring);

            var stationLoop = new List<Vector3>
            {
                new Vector3(4f, 0.25f, -4f),
                new Vector3(4f, 0.25f, 96f),
                new Vector3(96f, 0.25f, 96f),
                new Vector3(96f, 0.25f, -4f)
            };
            w.TrafficLoops.Add(stationLoop);

            var westLoop = new List<Vector3>
            {
                new Vector3(-4f, 0.25f, -96f),
                new Vector3(-4f, 0.25f, 4f),
                new Vector3(-96f, 0.25f, 4f),
                new Vector3(-96f, 0.25f, -96f)
            };
            w.TrafficLoops.Add(westLoop);
        }

        static void BusStop(Transform parent, WorldData w, Vector3 shelterPos, float yaw, string name, Vector3 stopPoint)
        {
            Props.BusShelter(parent, shelterPos, yaw, name);
            Art.Box("stopPad", parent, new Vector3(stopPoint.x, 0.1f, stopPoint.z), new Vector3(2f, 0.12f, 2f), Art.Mat(new Color(0.85f, 0.75f, 0.2f)), false);
            w.BusStops.Add(stopPoint);
            w.BusStopNames.Add(name);
        }

        static void AddTaxi(WorldData w, Vector3 p, string name)
        {
            w.TaxiPoints.Add(p);
            w.TaxiPointNames.Add(name);
        }
    }
}
