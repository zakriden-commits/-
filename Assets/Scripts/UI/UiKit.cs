using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    /// <summary>Мини-UI-кит на IMGUI: панели, кнопки, текст, иконки. Без префабов и без TextMeshPro.</summary>
    public static class UiKit
    {
        static GUISkin skin;
        static Texture2D white;
        static readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();

        public static Color Bg = new Color(0.06f, 0.07f, 0.09f, 0.92f);
        public static Color Panel = new Color(0.11f, 0.13f, 0.16f, 0.96f);
        public static Color PanelLight = new Color(0.16f, 0.19f, 0.23f, 0.96f);
        public static Color Accent = new Color(0.20f, 0.80f, 0.95f, 1f);
        public static Color Accent2 = new Color(0.95f, 0.76f, 0.20f, 1f);
        public static Color Danger = new Color(0.92f, 0.30f, 0.30f, 1f);
        public static Color Ok = new Color(0.42f, 0.88f, 0.48f, 1f);
        public static Color TextColor = new Color(0.92f, 0.94f, 0.97f, 1f);
        public static Color Dim = new Color(0.62f, 0.67f, 0.73f, 1f);

        public static Texture2D White
        {
            get
            {
                if (white == null)
                {
                    white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    white.SetPixel(0, 0, Color.white);
                    white.Apply();
                    white.hideFlags = HideFlags.HideAndDontSave;
                }
                return white;
            }
        }

        public static void Begin()
        {
            if (skin == null)
            {
                skin = Object.Instantiate(GUI.skin);
                if (Art.Font != null) skin.font = Art.Font;
            }
            GUI.skin = skin;
        }

        static GUIStyle Style(int size, Color c, TextAnchor anchor, FontStyle fs, bool shadow)
        {
            string key = size + "|" + c.ToString() + "|" + (int)anchor + "|" + (int)fs + "|" + shadow;
            GUIStyle s;
            if (styles.TryGetValue(key, out s)) return s;
            s = new GUIStyle(GUI.skin.label);
            s.fontSize = size;
            s.normal.textColor = c;
            s.alignment = anchor;
            s.fontStyle = fs;
            s.wordWrap = false;
            s.richText = false;
            s.clipping = TextClipping.Overflow;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            styles[key] = s;
            return s;
        }

        public static void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = old;
        }

        public static void PanelBox(Rect r, Color fill, Color border)
        {
            Fill(r, fill);
            Fill(new Rect(r.x, r.y, r.width, 1f), border);
            Fill(new Rect(r.x, r.yMax - 1f, r.width, 1f), border);
            Fill(new Rect(r.x, r.y, 1f, r.height), border);
            Fill(new Rect(r.xMax - 1f, r.y, 1f, r.height), border);
        }

        public static void Shadow(Rect r, float spread, float alpha)
        {
            Fill(new Rect(r.x - spread, r.y - spread, r.width + spread * 2f, r.height + spread * 2f), new Color(0f, 0f, 0f, alpha));
        }

        public static void Text(Rect r, string s, int size, Color c, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle fs = FontStyle.Normal)
        {
            GUI.Label(r, s, Style(size, c, anchor, fs, false));
        }

        public static void TextShadow(Rect r, string s, int size, Color c, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle fs = FontStyle.Normal)
        {
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), s, Style(size, new Color(0f, 0f, 0f, 0.75f), anchor, fs, false));
            GUI.Label(r, s, Style(size, c, anchor, fs, false));
        }

        /// <summary>Кнопка. Возвращает true при клике.</summary>
        public static bool Btn(Rect r, string label, int size = 16, bool active = false, bool enabled = true)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Color fill = !enabled ? new Color(0.14f, 0.15f, 0.17f, 0.9f)
                       : active ? new Color(0.18f, 0.55f, 0.68f, 1f)
                       : hover ? new Color(0.24f, 0.30f, 0.37f, 1f)
                       : new Color(0.17f, 0.20f, 0.24f, 1f);
            Color border = active ? Accent : new Color(0.30f, 0.35f, 0.42f, 1f);
            PanelBox(r, fill, border);
            Text(r, label, size, enabled ? TextColor : Dim, TextAnchor.MiddleCenter);
            if (!enabled) return false;
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (clicked) Sound.PlaySfx(Sfx.Click, 0.35f);
            return clicked;
        }

        public static void Bar(Rect r, float value01, Color fg, Color bg)
        {
            Fill(r, bg);
            float w = Mathf.Clamp01(value01) * (r.width - 2f);
            Fill(new Rect(r.x + 1f, r.y + 1f, w, r.height - 2f), fg);
            PanelBox(r, new Color(0f, 0f, 0f, 0f), new Color(1f, 1f, 1f, 0.25f));
        }

        public static void Circle(Rect r, Color c)
        {
            int steps = 24;
            Vector2 center = r.center;
            float radius = Mathf.Min(r.width, r.height) * 0.5f;
            for (int i = 0; i < steps; i++)
            {
                float a0 = Mathf.PI * 2f * i / steps;
                Fill(new Rect(center.x + Mathf.Cos(a0) * radius - 1.5f, center.y + Mathf.Sin(a0) * radius - 1.5f, 3f, 3f), c);
            }
            Fill(new Rect(center.x - radius * 0.72f, center.y - radius * 0.72f, radius * 1.44f, radius * 1.44f), c);
        }

        // ────────────────────────────────────────────────────────── иконки товаров

        public static void IconPhone(Rect r, Color body, Color screen)
        {
            PanelBox(r, body, new Color(0f, 0f, 0f, 0.4f));
            Fill(new Rect(r.x + 3f, r.y + 6f, r.width - 6f, r.height - 12f), screen);
            Fill(new Rect(r.x + r.width * 0.4f, r.y + 2f, r.width * 0.2f, 2f), new Color(1f, 1f, 1f, 0.5f));
        }

        public static void IconSim(Rect r, Color c)
        {
            PanelBox(r, c, new Color(0f, 0f, 0f, 0.45f));
            // срезанный угол и чип
            Fill(new Rect(r.x + 2f, r.y + 2f, r.width * 0.45f, r.height * 0.45f), new Color(0.85f, 0.7f, 0.2f, 1f));
            for (int i = 0; i < 3; i++)
                Fill(new Rect(r.x + 2f + i * 3f, r.y + r.height - 6f, 1.5f, 4f), new Color(0f, 0f, 0f, 0.5f));
        }

        public static void IconMedkit(Rect r, Color c)
        {
            PanelBox(r, c, new Color(0f, 0f, 0f, 0.45f));
            Fill(new Rect(r.center.x - 2f, r.y + 3f, 4f, r.height - 6f), Color.white);
            Fill(new Rect(r.x + 3f, r.center.y - 2f, r.width - 6f, 4f), Color.white);
        }

        public static void IconMask(Rect r, Color c)
        {
            PanelBox(r, c, new Color(0f, 0f, 0f, 0.45f));
            Fill(new Rect(r.x + 3f, r.y + r.height * 0.35f, r.width - 6f, r.height * 0.35f), new Color(0.1f, 0.12f, 0.15f, 1f));
        }

        public static void IconStar(Rect r, Color c)
        {
            Fill(new Rect(r.center.x - 1.5f, r.y, 3f, r.height), c);
            Fill(new Rect(r.x, r.center.y - 1.5f, r.width, 3f), c);
            Fill(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), c);
        }

        public static void IconCar(Rect r, Color c)
        {
            Fill(new Rect(r.x + 2f, r.y + r.height * 0.5f, r.width - 4f, r.height * 0.32f), c);
            Fill(new Rect(r.x + r.width * 0.25f, r.y + r.height * 0.28f, r.width * 0.5f, r.height * 0.26f), c);
            Circle(new Rect(r.x + 1f, r.y + r.height * 0.72f, r.height * 0.3f, r.height * 0.3f), new Color(0.1f, 0.1f, 0.12f, 1f));
            Circle(new Rect(r.xMax - r.height * 0.32f, r.y + r.height * 0.72f, r.height * 0.3f, r.height * 0.3f), new Color(0.1f, 0.1f, 0.12f, 1f));
        }

        public static void IconWrench(Rect r, Color c)
        {
            Fill(new Rect(r.x + r.width * 0.45f, r.y, r.width * 0.12f, r.height * 0.7f), c);
            Circle(new Rect(r.x + r.width * 0.3f, r.y + 1f, r.width * 0.4f, r.width * 0.4f), c);
            Circle(new Rect(r.x + r.width * 0.42f, r.y + r.height * 0.62f, r.width * 0.2f, r.width * 0.2f), new Color(0f, 0f, 0f, 0.6f));
        }

        public static void IconShop(Rect r, Color c)
        {
            Fill(new Rect(r.x + 1f, r.y + r.height * 0.3f, r.width - 2f, r.height * 0.7f), c);
            Fill(new Rect(r.x, r.y + r.height * 0.15f, r.width, r.height * 0.18f), new Color(1f, 1f, 1f, 0.85f));
            Fill(new Rect(r.x + r.width * 0.4f, r.y + r.height * 0.55f, r.width * 0.2f, r.height * 0.45f), new Color(0f, 0f, 0f, 0.45f));
        }
    }
}
