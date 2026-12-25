using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    /// <summary>Всплывающие уведомления справа и субтитры диалогов снизу.</summary>
    public class Notify : MonoBehaviour
    {
        class Toast
        {
            public string Text;
            public Color Color;
            public float End;
        }

        readonly List<Toast> toasts = new List<Toast>();
        string speaker = "";
        string line = "";
        float lineEnd;

        public void Show(string text, float dur = 3.2f, Color? color = null)
        {
            var t = new Toast();
            t.Text = text;
            t.Color = color.HasValue ? color.Value : UiKit.TextColor;
            t.End = Time.time + dur;
            toasts.Add(t);
            if (toasts.Count > 6) toasts.RemoveAt(0);
        }

        public void Say(string who, string text, float dur = 3.4f)
        {
            speaker = who;
            line = text;
            lineEnd = Time.time + dur;
        }

        /// <summary>Проиграть диалог по строкам, не блокируя управление.</summary>
        public void Sequence(string who, string[] lines, float per = 2.6f)
        {
            StartCoroutine(SequenceRoutine(who, lines, per));
        }

        IEnumerator SequenceRoutine(string who, string[] lines, float per)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                Say(who, lines[i], per);
                yield return new WaitForSeconds(per);
            }
        }

        void Update()
        {
            for (int i = toasts.Count - 1; i >= 0; i--)
                if (Time.time > toasts[i].End) toasts.RemoveAt(i);
            if (Time.time > lineEnd) line = "";
        }

        void OnGUI()
        {
            UiKit.Begin();
            float y = 150f;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var t = toasts[i];
                float w = 360f;
                var r = new Rect(Screen.width - w - 16f, y, w, 34f);
                UiKit.Fill(r, new Color(0.05f, 0.06f, 0.08f, 0.78f));
                UiKit.Fill(new Rect(r.x, r.y, 3f, r.height), t.Color);
                UiKit.Text(new Rect(r.x + 12f, r.y, r.width - 18f, r.height), t.Text, 15, t.Color, TextAnchor.MiddleLeft);
                y += 38f;
            }

            if (!string.IsNullOrEmpty(line))
            {
                float w = Mathf.Min(Screen.width - 120f, 900f);
                var r = new Rect((Screen.width - w) * 0.5f, Screen.height - 190f, w, 62f);
                UiKit.Fill(r, new Color(0.03f, 0.04f, 0.05f, 0.82f));
                UiKit.Fill(new Rect(r.x, r.y, w, 2f), new Color(0.25f, 0.8f, 0.95f, 0.9f));
                UiKit.Text(new Rect(r.x + 16f, r.y + 6f, w - 32f, 22f), speaker, 15, UiKit.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiKit.Text(new Rect(r.x + 16f, r.y + 26f, w - 32f, 30f), line, 17, UiKit.TextColor, TextAnchor.MiddleLeft);
            }
        }
    }
}
