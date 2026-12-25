using UnityEngine;

namespace Ataginsk
{
    /// <summary>Городские объекты: дома, фонари, деревья, лавки, остановки, заборы, билборды.</summary>
    public static class Props
    {
        /// <summary>
        /// Дом: текстурный фасад, цоколь, межэтажные пояса, угловые пилястры, карниз,
        /// крыша с парапетом и техникой, водосточные трубы, балконы, витрина и вывеска.
        /// </summary>
        public static GameObject Building(Transform parent, Vector3 center, float w, float d, float h, float yaw,
                                          Texture2D facade, Color tint, string sign, Color signColor, bool shopFront = false)
        {
            var root = Art.Node("Building", parent, center);
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var rnd = new System.Random(Mathf.RoundToInt(Mathf.Abs(center.x) * 13f + Mathf.Abs(center.z) * 7f + w + h));

            var bodyMat = Art.TexMat(facade, tint, 0.16f, 0.02f, new Vector2(Mathf.Max(1f, w / 12f), Mathf.Max(1f, h / 22f)));
            Art.Box("body", root.transform, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), bodyMat, true);

            var trimMat = Art.Mat(tint * 0.88f, 0.05f, 0.25f);
            var darkMat = Art.Mat(tint * 0.62f, 0.05f, 0.3f);

            // цоколь
            var plinthMat = Art.TexMat(Tex.Concrete, tint * 0.82f, 0.12f, 0f, new Vector2(Mathf.Max(1f, w / 5f), 1f));
            Art.Box("plinth", root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(w + 0.18f, 1.10f, d + 0.18f), plinthMat, false);

            // межэтажные пояса
            int floors = Mathf.Max(2, Mathf.RoundToInt(h / 3.4f));
            for (int i = 1; i < floors; i++)
            {
                float y = h * i / floors;
                Art.Box("course" + i, root.transform, new Vector3(0f, y, 0f),
                        new Vector3(w + 0.16f, 0.16f, d + 0.16f), trimMat, false);
            }

            // угловые пилястры и водосточные трубы
            var pipeMat = Art.Metal(new Color(0.34f, 0.35f, 0.36f));
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Art.Box("pilaster", root.transform, new Vector3(sx * (w * 0.5f - 0.05f), h * 0.5f, sz * (d * 0.5f - 0.05f)),
                            new Vector3(0.30f, h, 0.30f), trimMat, false);
                    Art.Cyl("pipe", root.transform, new Vector3(sx * (w * 0.5f + 0.10f), h * 0.5f, sz * (d * 0.5f + 0.10f)),
                            0.055f, h, pipeMat, false);
                }
            }

            // карниз
            Art.Box("cornice", root.transform, new Vector3(0f, h + 0.28f, 0f), new Vector3(w + 0.55f, 0.30f, d + 0.55f), trimMat, false);

            // крыша
            var roofMat = Art.TexMat(Tex.Roof, new Color(0.8f, 0.8f, 0.8f), 0.08f, 0f, new Vector2(w / 6f, d / 6f));
            if (h < 16f && rnd.NextDouble() > 0.45)
            {
                // двускатная крыша
                float slope = Mathf.Atan2(h * 0.22f, d * 0.5f) * Mathf.Rad2Deg;
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    var slab = Art.BoxRot("slope", root.transform,
                                          new Vector3(0f, h + h * 0.11f + 0.36f, sz * d * 0.25f),
                                          new Vector3(w + 0.5f, 0.16f, d * 0.56f), roofMat,
                                          new Vector3(sz * slope, 0f, 0f), false);
                    slab.transform.localScale = new Vector3(w + 0.5f, 0.16f, d * 0.56f);
                }
            }
            else
            {
                Art.Box("roof", root.transform, new Vector3(0f, h + 0.44f, 0f), new Vector3(w * 1.01f, 0.22f, d * 1.01f), roofMat, false);
                Art.Box("parapetF", root.transform, new Vector3(0f, h + 0.80f, d * 0.5f), new Vector3(w, 0.6f, 0.22f), roofMat, false);
                Art.Box("parapetB", root.transform, new Vector3(0f, h + 0.80f, -d * 0.5f), new Vector3(w, 0.6f, 0.22f), roofMat, false);
                Art.Box("parapetL", root.transform, new Vector3(-w * 0.5f, h + 0.80f, 0f), new Vector3(0.22f, 0.6f, d), roofMat, false);
                Art.Box("parapetR", root.transform, new Vector3(w * 0.5f, h + 0.80f, 0f), new Vector3(0.22f, 0.6f, d), roofMat, false);
            }

            // техника на крыше
            var acMat = Art.Metal(new Color(0.62f, 0.64f, 0.62f));
            Art.Box("ac1", root.transform, new Vector3(w * 0.22f, h + 1.05f, -d * 0.2f), new Vector3(1.6f, 0.8f, 1.2f), acMat, false);
            Art.Box("ac2", root.transform, new Vector3(-w * 0.24f, h + 0.98f, -d * 0.24f), new Vector3(1.2f, 0.6f, 1.0f), acMat, false);
            Art.Cyl("vent", root.transform, new Vector3(-w * 0.25f, h + 1.6f, d * 0.15f), 0.18f, 1.6f, Art.Metal(new Color(0.45f, 0.45f, 0.47f)), false);
            Art.Cyl("antenna", root.transform, new Vector3(w * 0.34f, h + 2.4f, d * 0.28f), 0.035f, 3.6f, pipeMat, false);

            // балконы
            if (!shopFront && floors >= 3 && rnd.NextDouble() > 0.25)
            {
                var slabMat = Art.Mat(tint * 0.8f, 0f, 0.2f);
                var railMat = Art.Metal(new Color(0.28f, 0.29f, 0.31f));
                for (int i = 2; i < floors; i += 2)
                {
                    float y = h * i / floors - 0.85f;
                    Art.Box("balcony", root.transform, new Vector3(w * 0.12f, y, d * 0.5f + 0.42f),
                            new Vector3(w * 0.34f, 0.12f, 0.9f), slabMat, false);
                    Art.Box("railTop", root.transform, new Vector3(w * 0.12f, y + 0.95f, d * 0.5f + 0.85f),
                            new Vector3(w * 0.34f, 0.06f, 0.06f), railMat, false);
                    int bars = Mathf.Clamp(Mathf.RoundToInt(w * 1.6f), 4, 12);
                    for (int b = 0; b < bars; b++)
                    {
                        float px = w * 0.12f - w * 0.17f + (b / (float)(bars - 1)) * w * 0.34f;
                        Art.Box("bar", root.transform, new Vector3(px, y + 0.5f, d * 0.5f + 0.85f),
                                new Vector3(0.04f, 0.9f, 0.04f), railMat, false);
                    }
                }
            }

            if (shopFront)
            {
                var glass = Art.Glass(new Color(0.16f, 0.22f, 0.28f));
                Art.Box("storefront", root.transform, new Vector3(0f, 2.0f, d * 0.5f + 0.06f), new Vector3(w * 0.86f, 3.2f, 0.10f), glass, false);
                var frameMat = Art.Metal(new Color(0.25f, 0.26f, 0.28f));
                Art.Box("frameL", root.transform, new Vector3(-w * 0.43f, 2.0f, d * 0.5f + 0.12f), new Vector3(0.14f, 3.4f, 0.14f), frameMat, false);
                Art.Box("frameR", root.transform, new Vector3(w * 0.43f, 2.0f, d * 0.5f + 0.12f), new Vector3(0.14f, 3.4f, 0.14f), frameMat, false);
                Art.Box("frameT", root.transform, new Vector3(0f, 3.62f, d * 0.5f + 0.12f), new Vector3(w * 0.88f, 0.14f, 0.14f), frameMat, false);
                Art.Box("awning", root.transform, new Vector3(0f, 3.95f, d * 0.5f + 0.55f), new Vector3(w * 0.9f, 0.12f, 1.1f),
                        Art.Paint(new Color(0.18f, 0.42f, 0.62f)), false);
                // ступени крыльца
                Art.Box("step1", root.transform, new Vector3(0f, 0.12f, d * 0.5f + 0.75f), new Vector3(w * 0.5f, 0.24f, 0.9f), plinthMat, false);
                Art.Box("step2", root.transform, new Vector3(0f, 0.30f, d * 0.5f + 0.55f), new Vector3(w * 0.5f, 0.20f, 0.6f), plinthMat, false);
            }
            else
            {
                var doorMat = Art.Mat(new Color(0.16f, 0.13f, 0.11f), 0.1f, 0.3f);
                Art.Box("door", root.transform, new Vector3(0f, 1.15f, d * 0.5f + 0.06f), new Vector3(2.0f, 2.3f, 0.14f), doorMat, false);
                Art.Box("doorFrame", root.transform, new Vector3(0f, 2.40f, d * 0.5f + 0.10f), new Vector3(2.5f, 0.18f, 0.24f), trimMat, false);
                Art.Box("doorFrameL", root.transform, new Vector3(-1.15f, 1.15f, d * 0.5f + 0.10f), new Vector3(0.18f, 2.3f, 0.24f), trimMat, false);
                Art.Box("doorFrameR", root.transform, new Vector3(1.15f, 1.15f, d * 0.5f + 0.10f), new Vector3(0.18f, 2.3f, 0.24f), trimMat, false);
                Art.Box("step", root.transform, new Vector3(0f, 0.14f, d * 0.5f + 0.55f), new Vector3(2.9f, 0.28f, 0.9f), plinthMat, false);
            }

            if (!string.IsNullOrEmpty(sign))
            {
                var signMat = Art.Mat(signColor * 0.25f, 0.2f, 0.4f);
                Art.Box("signBoard", root.transform, new Vector3(0f, h * 0.62f, d * 0.5f + 0.10f),
                        new Vector3(Mathf.Min(w * 0.7f, 7f), Mathf.Clamp(h * 0.09f, 0.5f, 1.6f), 0.12f), signMat, false);
                Art.Label(sign, root.transform, new Vector3(0f, h * 0.62f, d * 0.5f + 0.18f),
                          Mathf.Clamp(h * 0.075f, 0.45f, 1.5f), signColor, Vector3.zero);
            }
            return root;
        }

        public static void Streetlight(Transform parent, Vector3 pos, float yaw)
        {
            var n = Art.Node("Streetlight", parent, pos);
            n.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var metal = Art.Metal(new Color(0.32f, 0.33f, 0.36f));
            Art.Cyl("pole", n.transform, new Vector3(0f, 3.2f, 0f), 0.09f, 6.4f, metal, true);
            Art.BoxRot("arm", n.transform, new Vector3(0f, 6.3f, 0.7f), new Vector3(0.1f, 0.1f, 1.6f), metal, new Vector3(-12f, 0f, 0f), false);
            Art.Box("lamp", n.transform, new Vector3(0f, 6.15f, 1.45f), new Vector3(0.5f, 0.16f, 0.7f), Art.Emissive(new Color(1f, 0.93f, 0.75f), 1.1f), false);
        }

        public static void Tree(Transform parent, Vector3 pos, int seed)
        {
            var rnd = new System.Random(seed);
            var n = Art.Node("Tree", parent, pos);
            float h = 3.0f + (float)rnd.NextDouble() * 2.4f;
            var barkMat = Art.Mat(new Color(0.26f, 0.19f, 0.13f), 0f, 0.12f);
            Art.Cyl("trunk", n.transform, new Vector3(0f, h * 0.5f, 0f), 0.17f, h, barkMat, true);

            // ветки
            int branches = 3 + rnd.Next(3);
            for (int i = 0; i < branches; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float len = 1.1f + (float)rnd.NextDouble() * 1.0f;
                var br = Art.Cyl("branch", n.transform, new Vector3(0f, h * (0.62f + (float)rnd.NextDouble() * 0.3f), 0f),
                                 0.06f, len, barkMat, false);
                br.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 42f + (float)rnd.NextDouble() * 22f);
                br.transform.localPosition += new Vector3(Mathf.Cos(a) * len * 0.32f, len * 0.30f, Mathf.Sin(a) * len * 0.32f);
            }

            float tone = 0.85f + (float)rnd.NextDouble() * 0.3f;
            var leaf = Art.Mat(new Color(0.16f * tone, 0.34f * tone, 0.14f * tone), 0f, 0.15f);
            var leafDark = Art.Mat(new Color(0.11f * tone, 0.25f * tone, 0.10f * tone), 0f, 0.12f);

            int blobs = 7 + rnd.Next(4);
            for (int i = 0; i < blobs; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float r = (float)rnd.NextDouble() * 1.15f;
                float y = h + 0.2f + (float)rnd.NextDouble() * 1.6f;
                float rad = 0.62f + (float)rnd.NextDouble() * 0.55f;
                var leafGo = Art.Blob("leaf", n.transform,
                                      new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r),
                                      new Vector3(rad * 1.9f, rad * 1.55f, rad * 1.9f),
                                      (i % 3 == 0) ? leafDark : leaf);
                leafGo.transform.localRotation = Quaternion.Euler((float)rnd.NextDouble() * 40f - 20f,
                                                                 (float)rnd.NextDouble() * 360f,
                                                                 (float)rnd.NextDouble() * 40f - 20f);
            }
        }

        public static void Bench(Transform parent, Vector3 pos, float yaw)
        {
            var n = Art.Node("Bench", parent, pos);
            n.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var wood = Art.Mat(new Color(0.42f, 0.28f, 0.16f), 0f, 0.2f);
            Art.Box("seat", n.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.08f, 0.5f), wood, true);
            Art.Box("back", n.transform, new Vector3(0f, 0.75f, -0.22f), new Vector3(1.8f, 0.4f, 0.07f), wood, true);
            var m = Art.Metal(new Color(0.2f, 0.2f, 0.22f));
            Art.Box("legL", n.transform, new Vector3(-0.75f, 0.22f, 0f), new Vector3(0.07f, 0.45f, 0.45f), m, false);
            Art.Box("legR", n.transform, new Vector3(0.75f, 0.22f, 0f), new Vector3(0.07f, 0.45f, 0.45f), m, false);
        }

        public static void Bin(Transform parent, Vector3 pos)
        {
            var n = Art.Node("Bin", parent, pos);
            Art.Cyl("body", n.transform, new Vector3(0f, 0.45f, 0f), 0.26f, 0.9f, Art.Metal(new Color(0.22f, 0.28f, 0.22f)), true);
            Art.Cyl("lid", n.transform, new Vector3(0f, 0.93f, 0f), 0.28f, 0.06f, Art.Metal(new Color(0.15f, 0.2f, 0.15f)), false);
        }

        public static void BusShelter(Transform parent, Vector3 pos, float yaw, string title)
        {
            var n = Art.Node("BusShelter", parent, pos);
            n.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var metal = Art.Metal(new Color(0.34f, 0.36f, 0.4f));
            var glass = Art.Glass(new Color(0.2f, 0.28f, 0.34f));
            Art.Box("roof", n.transform, new Vector3(0f, 2.55f, 0f), new Vector3(4.6f, 0.12f, 2.0f), metal, true);
            Art.Box("back", n.transform, new Vector3(0f, 1.35f, -0.95f), new Vector3(4.4f, 2.3f, 0.08f), glass, true);
            Art.Box("sideL", n.transform, new Vector3(-2.2f, 1.35f, 0f), new Vector3(0.08f, 2.3f, 1.9f), glass, true);
            Art.Box("sideR", n.transform, new Vector3(2.2f, 1.35f, 0f), new Vector3(0.08f, 2.3f, 1.9f), glass, true);
            for (int s = -1; s <= 1; s += 2)
                Art.Cyl("post" + s, n.transform, new Vector3(s * 2.2f, 1.25f, 0.9f), 0.07f, 2.5f, metal, true);
            Art.Box("bench", n.transform, new Vector3(0f, 0.48f, -0.6f), new Vector3(3.6f, 0.09f, 0.45f), Art.Mat(new Color(0.4f, 0.3f, 0.2f)), true);
            Art.Box("sign", n.transform, new Vector3(2.6f, 2.7f, 0.6f), new Vector3(0.12f, 0.6f, 2.2f), Art.Paint(new Color(0.15f, 0.45f, 0.75f)), false);
            Art.Label(title, n.transform, new Vector3(2.6f, 3.15f, 0.6f), 0.30f, new Color(0.95f, 0.97f, 1f), new Vector3(0f, 90f, 0f));
        }

        public static void Fence(Transform parent, Vector3 from, Vector3 to, float height = 2f)
        {
            Vector3 dir = to - from;
            float len = dir.magnitude;
            if (len < 0.2f) return;
            var n = Art.Node("Fence", parent, from + dir * 0.5f);
            n.transform.localRotation = Quaternion.LookRotation(dir.normalized);
            var metal = Art.Metal(new Color(0.28f, 0.30f, 0.32f));
            int posts = Mathf.Max(2, Mathf.RoundToInt(len / 3f));
            for (int i = 0; i <= posts; i++)
            {
                float t = (float)i / posts;
                Art.Cyl("post", n.transform, new Vector3(0f, height * 0.5f, -len * 0.5f + len * t), 0.05f, height, metal, false);
            }
            Art.Box("railTop", n.transform, new Vector3(0f, height - 0.1f, 0f), new Vector3(0.05f, 0.05f, len), metal, false);
            Art.Box("railMid", n.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.05f, 0.05f, len), metal, false);
            Art.Box("mesh", n.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.02f, height * 0.85f, len), Art.Glass(new Color(0.35f, 0.4f, 0.45f)), true);
        }

        public static void Billboard(Transform parent, Vector3 pos, float yaw, string text, Color bg, Color fg)
        {
            var n = Art.Node("Billboard", parent, pos);
            n.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Art.Cyl("legL", n.transform, new Vector3(-2.2f, 2f, 0f), 0.12f, 4f, Art.Metal(new Color(0.3f, 0.3f, 0.32f)), true);
            Art.Cyl("legR", n.transform, new Vector3(2.2f, 2f, 0f), 0.12f, 4f, Art.Metal(new Color(0.3f, 0.3f, 0.32f)), true);
            Art.Box("board", n.transform, new Vector3(0f, 5.2f, 0f), new Vector3(6.4f, 3.2f, 0.2f), Art.Matte(bg), true);
            Art.Box("frame", n.transform, new Vector3(0f, 5.2f, -0.02f), new Vector3(6.7f, 3.5f, 0.12f), Art.Metal(new Color(0.22f, 0.23f, 0.25f)), false);
            Art.Label(text, n.transform, new Vector3(0f, 5.2f, 0.13f), 0.85f, fg, Vector3.zero);
        }

        public static void TrashPile(Transform parent, Vector3 pos, int seed)
        {
            var rnd = new System.Random(seed);
            var n = Art.Node("Trash", parent, pos);
            for (int i = 0; i < 5; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float r = (float)rnd.NextDouble() * 0.9f;
                Art.Box("bag", n.transform, new Vector3(Mathf.Cos(a) * r, 0.18f, Mathf.Sin(a) * r),
                        new Vector3(0.4f, 0.35f, 0.4f), Art.Mat(new Color(0.12f, 0.13f, 0.14f)), false);
            }
            Art.Box("container", n.transform, new Vector3(0.9f, 0.7f, 0f), new Vector3(1.1f, 1.4f, 0.9f), Art.Metal(new Color(0.25f, 0.35f, 0.28f)), true);
        }
    }
}
