using UnityEngine;

namespace Ataginsk
{
    /// <summary>
    /// Процедурные текстуры и карты нормалей. Никаких внешних файлов — всё генерируется в рантайме,
    /// поэтому проект не тянет за собой бинарные ассеты и не ломается.
    /// </summary>
    public static class Tex
    {
        static Texture2D asphalt, asphaltN, concrete, concreteN, grass, metal, roof, shopFloor, dirt;
        static Texture2D facadeA, facadeB, facadeC, facadeD, brick, sand;

        /// <summary>Текстуры высокого разрешения из Assets/Resources/Textures (2048², ~55 МБ).
        /// Если файла нет — включается процедурная генерация, поэтому игра работает всегда.</summary>
        static Texture2D LoadColor(string name, System.Func<Texture2D> fallback)
        {
            var t = Resources.Load<Texture2D>("Textures/" + name);
            if (t != null)
            {
                t.wrapMode = TextureWrapMode.Repeat;
                t.filterMode = FilterMode.Trilinear;
                t.anisoLevel = 8;
                return t;
            }
            return fallback();
        }

        public static Texture2D Asphalt { get { if (asphalt == null) asphalt = LoadColor("asphalt", BuildAsphalt); return asphalt; } }
        public static Texture2D AsphaltNormal
        {
            get
            {
                if (asphaltN == null)
                {
                    asphaltN = NormalFromHeight(Asphalt, 1.1f);
                    if (asphaltN == null) asphaltN = NormalFromHeight(BuildAsphalt(), 1.1f);
                }
                return asphaltN;
            }
        }
        public static Texture2D Concrete { get { if (concrete == null) concrete = LoadColor("concrete", BuildConcrete); return concrete; } }
        public static Texture2D ConcreteNormal
        {
            get
            {
                if (concreteN == null)
                {
                    concreteN = NormalFromHeight(Concrete, 0.6f);
                    if (concreteN == null) concreteN = NormalFromHeight(BuildConcrete(), 0.6f);
                }
                return concreteN;
            }
        }
        public static Texture2D Grass { get { if (grass == null) grass = LoadColor("grass", BuildGrass); return grass; } }
        public static Texture2D Metal { get { if (metal == null) metal = LoadColor("metal", BuildMetal); return metal; } }
        public static Texture2D Roof { get { if (roof == null) roof = LoadColor("roof", BuildRoof); return roof; } }
        public static Texture2D ShopFloor { get { if (shopFloor == null) shopFloor = LoadColor("shopfloor", BuildShopFloor); return shopFloor; } }
        public static Texture2D Dirt { get { if (dirt == null) dirt = LoadColor("dirt", BuildDirt); return dirt; } }
        public static Texture2D Brick { get { if (brick == null) brick = LoadColor("brick", BuildConcrete); return brick; } }
        public static Texture2D Sand { get { if (sand == null) sand = LoadColor("sand", BuildDirt); return sand; } }

        public static Texture2D FacadeA { get { if (facadeA == null) facadeA = LoadColor("facadeA", () => BuildFacade(new Color(0.62f, 0.58f, 0.52f), 11, 0.55f)); return facadeA; } }
        public static Texture2D FacadeB { get { if (facadeB == null) facadeB = LoadColor("facadeB", () => BuildFacade(new Color(0.45f, 0.42f, 0.40f), 23, 0.45f)); return facadeB; } }
        public static Texture2D FacadeC { get { if (facadeC == null) facadeC = LoadColor("facadeC", () => BuildFacade(new Color(0.68f, 0.52f, 0.40f), 37, 0.62f)); return facadeC; } }
        public static Texture2D FacadeD { get { if (facadeD == null) facadeD = LoadColor("facadeD", () => BuildFacade(new Color(0.36f, 0.38f, 0.41f), 51, 0.5f)); return facadeD; } }

        // ──────────────────────────────────────────────────────────────── примитивы

        static Texture2D Make(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 8;
            return t;
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263 + seed * 1442695041;
                n = (n ^ (n >> 13)) * 1274126177;
                return ((n ^ (n >> 16)) & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        static Texture2D BuildAsphalt()
        {
            const int S = 512;
            var t = Make(S, S);
            var px = new Color32[S * S];
            var rnd = new System.Random(1337);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.035f, y * 0.035f);
                    float n2 = Mathf.PerlinNoise(x * 0.19f + 5.1f, y * 0.19f + 3.7f);
                    float g = 0.20f + n * 0.09f + (n2 - 0.5f) * 0.05f + (float)(rnd.NextDouble() - 0.5) * 0.055f;
                    // редкие светлые камешки
                    if (Hash(x, y, 7) > 0.988f) g += 0.12f;
                    // тёмные трещины
                    float crack = Mathf.Abs(Mathf.PerlinNoise(x * 0.012f + 11f, y * 0.012f + 4f) - 0.5f);
                    if (crack < 0.012f) g -= 0.1f;
                    g = Mathf.Clamp01(g);
                    px[y * S + x] = new Color32((byte)(g * 255), (byte)(g * 252), (byte)(g * 246), 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        static Texture2D BuildConcrete()
        {
            const int S = 256;
            var t = Make(S, S);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.06f, y * 0.06f);
                    float g = 0.52f + n * 0.1f + (Hash(x, y, 3) - 0.5f) * 0.05f;
                    // швы плитки 64px
                    if (x % 64 < 2 || y % 64 < 2) g -= 0.14f;
                    g = Mathf.Clamp01(g);
                    px[y * S + x] = new Color32((byte)(g * 250), (byte)(g * 248), (byte)(g * 244), 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        static Texture2D BuildGrass()
        {
            const int S = 256;
            var t = Make(S, S);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.05f, y * 0.05f);
                    float n2 = Mathf.PerlinNoise(x * 0.3f + 9f, y * 0.3f + 2f);
                    float g = 0.34f + n * 0.22f + (n2 - 0.5f) * 0.08f;
                    var c = Color.Lerp(new Color(0.24f, 0.38f, 0.16f), new Color(0.47f, 0.58f, 0.27f), Mathf.Clamp01(g));
                    if ((x + y) % 7 == 0) c *= 1.06f;
                    px[y * S + x] = c;
                }
            }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        static Texture2D BuildMetal()
        {
            const int S = 128;
            var t = Make(S, S);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float g = 0.62f + (Hash(x, y, 11) - 0.5f) * 0.12f + Mathf.Sin(x * 0.8f) * 0.02f;
                    px[y * S + x] = new Color(g, g, g * 1.02f, 1f);
                }
            }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        static Texture2D BuildRoof()
        {
            const int S = 128;
            var t = Make(S, S);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.2f, y * 0.2f);
                    float g = 0.24f + n * 0.09f + (Hash(x, y, 5) - 0.5f) * 0.08f;
                    px[y * S + x] = new Color(g, g * 0.99f, g * 0.97f, 1f);
                }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        static Texture2D BuildShopFloor()
        {
            const int S = 256;
            var t = Make(S, S);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    bool a = ((x / 32) + (y / 32)) % 2 == 0;
                    float g = (a ? 0.78f : 0.66f) + (Hash(x, y, 2) - 0.5f) * 0.03f;
                    if (x % 32 < 2 || y % 32 < 2) g -= 0.08f;
                    px[y * S + x] = new Color(g, g, g * 0.99f, 1f);
                }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        static Texture2D BuildDirt()
        {
            const int S = 256;
            var t = Make(S, S);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.04f, y * 0.04f);
                    var c = Color.Lerp(new Color(0.33f, 0.28f, 0.22f), new Color(0.52f, 0.45f, 0.35f), n);
                    px[y * S + x] = c;
                }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Фасад с окнами: сетка 6x8, часть окон горит.</summary>
        static Texture2D BuildFacade(Color wall, int seed, float litChance)
        {
            const int S = 512;
            var t = Make(S, S);
            var px = new Color32[S * S];
            var rnd = new System.Random(seed);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.05f, y * 0.05f);
                    Color c = wall * (0.88f + n * 0.22f);
                    // грязь у земли
                    if (y < 40) c *= 0.82f;
                    px[y * S + x] = c;
                }

            int cols = 6, rows = 8;
            int cw = S / cols, ch = S / rows;
            for (int cy = 0; cy < rows; cy++)
                for (int cx = 0; cx < cols; cx++)
                {
                    int ox = cx * cw + (int)(cw * 0.16f);
                    int oy = cy * ch + (int)(ch * 0.14f);
                    int w = (int)(cw * 0.68f);
                    int h = (int)(ch * 0.5f);
                    bool lit = rnd.NextDouble() < litChance;
                    Color glass = lit ? new Color(0.98f, 0.86f, 0.58f) : new Color(0.13f, 0.19f, 0.26f);
                    for (int y = oy; y < oy + h && y < S; y++)
                        for (int x = ox; x < ox + w && x < S; x++)
                        {
                            float edge = 1f;
                            if (x - ox < 2 || ox + w - x < 3 || y - oy < 2 || oy + h - y < 3) edge = 0.55f;
                            px[y * S + x] = glass * edge;
                        }
                    // подоконник
                    for (int x = ox - 3; x < ox + w + 3 && x < S && x >= 0; x++)
                    {
                        int yy = oy - 3;
                        if (yy >= 0 && yy < S) px[yy * S + x] = wall * 0.7f;
                    }
                }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Карта нормалей из яркости — даёт объём на асфальте и бетоне в Built-in RP.</summary>
        public static Texture2D NormalFromHeight(Texture2D src, float strength)
        {
            if (src == null) return null;

            Color32[] px;
            try { px = src.GetPixels32(); }
            catch { return null; }   // текстура загружена из файла и не Read/Write

            int w = src.width, h = src.height;
            var outPx = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int xl = Mathf.Max(0, x - 1), xr = Mathf.Min(w - 1, x + 1);
                    int yd = Mathf.Max(0, y - 1), yu = Mathf.Min(h - 1, y + 1);
                    float hl = px[y * w + xl].r / 255f, hr = px[y * w + xr].r / 255f;
                    float hd = px[yd * w + x].r / 255f, hu = px[yu * w + x].r / 255f;
                    Vector3 nrm = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
                    outPx[y * w + x] = new Color32(
                        (byte)((nrm.x * 0.5f + 0.5f) * 255f),
                        (byte)((nrm.y * 0.5f + 0.5f) * 255f),
                        (byte)((nrm.z * 0.5f + 0.5f) * 255f), 255);
                }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.SetPixels32(outPx);
            t.Apply(true);
            return t;
        }
    }
}
