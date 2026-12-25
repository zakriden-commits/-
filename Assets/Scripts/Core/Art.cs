using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    /// <summary>Фабрика материалов, примитивов и надписей. Только Built-in RP (шейдер Standard).</summary>
    public static class Art
    {
        static Shader std;
        static Shader textShader;
        static Font font;
        static Material labelMat;
        static bool fontHooked;
        static readonly List<Renderer> labelRenderers = new List<Renderer>();
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static Shader Std
        {
            get
            {
                if (std == null)
                {
                    std = Shader.Find("Standard");
                    if (std == null) std = Shader.Find("Legacy Shaders/Diffuse");
                }
                return std;
            }
        }

        /// <summary>Шейдер мировых надписей с проверкой глубины (текст не светится сквозь стены).</summary>
        public static Shader TextShader
        {
            get
            {
                if (textShader == null)
                {
                    textShader = Shader.Find("Ataginsk/WorldText");
                    if (textShader == null) textShader = Shader.Find("Sprites/Default");
                    if (textShader == null) textShader = Shader.Find("GUI/Text Shader");
                }
                return textShader;
            }
        }

        static Material LabelMaterial
        {
            get
            {
                if (labelMat == null)
                {
                    var sh = TextShader;
                    if (sh == null) return null;
                    labelMat = new Material(sh);
                    labelMat.name = "M_WorldText";
                    if (Font != null && Font.material != null) labelMat.mainTexture = Font.material.mainTexture;
                    if (!fontHooked && Font != null)
                    {
                        Font.textureRebuilt += OnFontRebuilt;
                        fontHooked = true;
                    }
                }
                return labelMat;
            }
        }

        static void OnFontRebuilt(Font f)
        {
            if (f == null || f.material == null) return;
            if (labelMat != null) labelMat.mainTexture = f.material.mainTexture;
        }

        public static Font Font
        {
            get
            {
                if (font == null)
                {
                    // В Unity 2022.3 встроенный шрифт называется LegacyRuntime.ttf
                    try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
                    catch { font = null; }
                    if (font == null)
                    {
                        try { font = Font.CreateDynamicFontFromOSFont(new string[] { "Arial", "Segoe UI", "Tahoma", "Liberation Sans" }, 16); }
                        catch { font = null; }
                    }
                }
                return font;
            }
        }

        static string Key(Color c, float m, float s, string extra)
        {
            return c.r.ToString("F3") + c.g.ToString("F3") + c.b.ToString("F3") + m.ToString("F2") + s.ToString("F2") + extra;
        }

        public static Material Mat(Color c, float metallic = 0f, float smooth = 0.25f)
        {
            string k = Key(c, metallic, smooth, "solid");
            Material m;
            if (cache.TryGetValue(k, out m) && m != null) return m;
            m = new Material(Std) { name = "M_" + k };
            m.color = c;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            cache[k] = m;
            return m;
        }

        public static Material Matte(Color c) { return Mat(c, 0f, 0.08f); }
        public static Material Metal(Color c) { return Mat(c, 1f, 0.75f); }
        public static Material Paint(Color c) { return Mat(c, 0.55f, 0.82f); }
        public static Material Carpet(Color c) { return Mat(c, 0f, 0.03f); }

        public static Material Glass(Color c)
        {
            string k = Key(c, 0.2f, 0.95f, "glass");
            Material m;
            if (cache.TryGetValue(k, out m) && m != null) return m;
            m = new Material(Std) { name = "M_glass" };
            m.color = new Color(c.r, c.g, c.b, 0.55f);
            m.SetFloat("_Metallic", 0.25f);
            m.SetFloat("_Glossiness", 0.95f);
            m.SetFloat("_Mode", 3f); // Transparent
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            cache[k] = m;
            return m;
        }

        public static Material Emissive(Color c, float intensity = 1.6f)
        {
            string k = Key(c, intensity, 0f, "emit");
            Material m;
            if (cache.TryGetValue(k, out m) && m != null) return m;
            m = new Material(Std) { name = "M_emit" };
            m.color = c;
            m.SetFloat("_Glossiness", 0.3f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", c * intensity);
            cache[k] = m;
            return m;
        }

        /// <summary>Материал с текстурой (и картой нормалей) + тайлинг.</summary>
        public static Material TexMat(Texture2D tex, Color tint, float smooth = 0.15f, float metallic = 0f,
                                      Vector2 tiling = default(Vector2), Texture2D normal = null, float normalScale = 1f)
        {
            var m = new Material(Std);
            m.name = "M_tex";
            m.color = tint;
            if (tex != null)
            {
                m.mainTexture = tex;
                m.mainTextureScale = tiling == Vector2.zero ? Vector2.one : tiling;
                m.mainTextureOffset = Vector2.zero;
            }
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", normalScale);
                m.EnableKeyword("_NORMALMAP");
            }
            return m;
        }

        // ──────────────────────────────────────────────────────────── примитивы

        public static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat, bool collider = true)
        {
            return BoxRot(name, parent, localPos, size, mat, Vector3.zero, collider);
        }

        public static GameObject BoxRot(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat, Vector3 euler, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(euler);
            t.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (!collider) KillCollider(go);
            return go;
        }

        public static GameObject Cyl(string name, Transform parent, Vector3 localPos, float radius, float height,
                                     Material mat, bool collider = false, bool alongX = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            if (alongX) t.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (!collider) KillCollider(go);
            return go;
        }

        public static GameObject Sphere(string name, Transform parent, Vector3 localPos, float radius, Material mat, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localScale = Vector3.one * radius * 2f;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!collider) KillCollider(go);
            return go;
        }

        /// <summary>Гладкая капсула — основной строительный блок персонажей (без «кубиков»).</summary>
        public static GameObject Capsule(string name, Transform parent, Vector3 localPos, float radius, float height,
                                         Material mat, bool collider = false, Vector3? scale = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            var tr = go.transform;
            tr.SetParent(parent, false);
            tr.localPosition = localPos;
            tr.localScale = new Vector3(radius * 2f, Mathf.Max(0.02f, height * 0.5f), radius * 2f);
            if (scale.HasValue) tr.localScale = Vector3.Scale(tr.localScale, scale.Value);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (!collider) KillCollider(go);
            return go;
        }

        /// <summary>Сплюснутая сфера — голова, плечи, кулаки.</summary>
        public static GameObject Blob(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            var tr = go.transform;
            tr.SetParent(parent, false);
            tr.localPosition = localPos;
            tr.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!collider) KillCollider(go);
            return go;
        }

        public static GameObject Quad(string name, Transform parent, Vector3 localPos, Vector2 size, Material mat, Vector3 euler)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(euler);
            t.localScale = new Vector3(size.x, size.y, 1f);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            KillCollider(go);
            return go;
        }

        public static void KillCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c == null) return;
            c.enabled = false;
            Object.Destroy(c);
        }

        /// <summary>Объёмная надпись (TextMesh) — вывески «Атагинский вокзал», «AvtoDyadya» и т.д.</summary>
        public static TextMesh Label(string text, Transform parent, Vector3 localPos, float heightMeters, Color color,
                                     Vector3? euler = null, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            if (Font == null) return null;
            var go = new GameObject("Label_" + text);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.identity;

            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 64;
            tm.characterSize = 0.1f;
            tm.color = color;
            if (Font != null) tm.font = Font;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                var lm = LabelMaterial;
                if (lm != null) mr.sharedMaterial = lm;
                else if (Font != null) mr.sharedMaterial = Font.material;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                labelRenderers.Add(mr);
            }
            // 64 (fontSize) * 0.1 (characterSize) ≈ 6.4 юнита на строку при scale 1
            float k = Mathf.Max(0.02f, heightMeters / 3.2f);
            t.localScale = Vector3.one * k;
            return tm;
        }

        /// <summary>Конусный «луч» маркера цели (полая пирамида из 4 плоскостей не нужна — берём цилиндр).</summary>
        public static GameObject Beam(Transform parent, Vector3 localPos, float radius, float height, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Beam";
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localScale = new Vector3(radius, height * 0.5f, radius);
            var mr = go.GetComponent<MeshRenderer>();
            var m = Emissive(color, 1.2f);
            m = new Material(m);
            m.SetFloat("_Glossiness", 0.1f);
            m.color = new Color(color.r, color.g, color.b, 0.5f);
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = 3000;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 1.4f);
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            KillCollider(go);
            return go;
        }

        /// <summary>Пустой объект-контейнер.</summary>
        public static GameObject Node(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }
    }
}
