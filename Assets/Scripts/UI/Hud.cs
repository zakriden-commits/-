using UnityEngine;

namespace Ataginsk
{
    /// <summary>HUD: здоровье слева сверху, деньги, розыск, работа, подсказки, спидометр, КПЗ, затемнение.</summary>
    public class Hud : MonoBehaviour
    {
        public string Prompt = "";
        float fade;
        float fadeTarget;
        float hitFlash;
        float introTimer = 12f;

        public void FadeTo(float a) { fadeTarget = Mathf.Clamp01(a); }
        public void HitFlash() { hitFlash = 1f; }

        void Update()
        {
            fade = Mathf.Lerp(fade, fadeTarget, Time.deltaTime * 2.6f);
            hitFlash = Mathf.Max(0f, hitFlash - Time.deltaTime * 1.8f);
            if (introTimer > 0f) introTimer -= Time.deltaTime;
        }

        void OnGUI()
        {
            var g = Game.I;
            if (g == null || g.Player == null) return;
            UiKit.Begin();

            DrawHealth(g);
            DrawMoneyAndWanted(g);
            DrawJob(g);
            DrawSpeed(g);
            DrawMinimap(g);
            DrawPrompt(g);
            DrawIntro(g);
            DrawJail(g);

            if (hitFlash > 0.01f)
                UiKit.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.8f, 0.05f, 0.05f, hitFlash * 0.22f));
            if (fade > 0.01f)
                UiKit.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, fade));
        }

        // ─────────────────────────────────────────────────────────── здоровье

        void DrawHealth(Game g)
        {
            float x = 18f, y = 18f;
            var panel = new Rect(x - 6f, y - 6f, 300f, 114f);
            UiKit.Fill(panel, new Color(0.04f, 0.05f, 0.07f, 0.55f));

            // сердце
            var heart = new Rect(x, y + 2f, 18f, 18f);
            UiKit.Circle(new Rect(heart.x, heart.y + 6f, 14f, 14f), new Color(0.95f, 0.25f, 0.3f));
            UiKit.Fill(new Rect(heart.x + 9f, heart.y + 1f, 10f, 10f), new Color(0.95f, 0.25f, 0.3f));

            float hp01 = Mathf.Clamp01(g.Health / Mathf.Max(1f, g.MaxHealth));
            Color hpColor = hp01 > 0.55f ? new Color(0.35f, 0.85f, 0.45f)
                          : hp01 > 0.25f ? new Color(0.95f, 0.75f, 0.2f)
                          : new Color(0.95f, 0.25f, 0.25f);
            var bar = new Rect(x + 26f, y + 3f, 210f, 16f);
            UiKit.Bar(bar, hp01, hpColor, new Color(0f, 0f, 0f, 0.6f));
            UiKit.Text(new Rect(bar.x + 6f, bar.y, bar.width - 10f, bar.height), Mathf.RoundToInt(g.Health) + " / " + Mathf.RoundToInt(g.MaxHealth) + " HP", 12, Color.white, TextAnchor.MiddleLeft);
            UiKit.Text(new Rect(x + 26f, y + 22f, 210f, 16f), "ЗДОРОВЬЕ", 11, UiKit.Dim, TextAnchor.MiddleLeft);

            // иконки инвентаря
            float ix = x, iy = y + 42f;
            UiKit.IconMedkit(new Rect(ix, iy, 20f, 20f), new Color(0.9f, 0.95f, 0.95f));
            UiKit.Text(new Rect(ix + 25f, iy - 1f, 44f, 22f), "x" + g.Medkits, 14, UiKit.TextColor, TextAnchor.MiddleLeft);

            UiKit.IconMask(new Rect(ix + 62f, iy, 20f, 20f), g.HasMask ? (g.MaskOn ? UiKit.Accent : new Color(0.7f, 0.75f, 0.8f)) : new Color(0.28f, 0.3f, 0.33f));
            UiKit.Text(new Rect(ix + 86f, iy - 1f, 90f, 22f), g.HasMask ? (g.MaskOn ? "маска" : "снять") : "нет маски", 12, UiKit.Dim, TextAnchor.MiddleLeft);

            UiKit.IconPhone(new Rect(ix + 146f, iy, 14f, 20f), g.HasPhone ? new Color(0.3f, 0.35f, 0.4f) : new Color(0.2f, 0.2f, 0.22f), g.HasPhone ? new Color(0.4f, 0.85f, 1f) : new Color(0.25f, 0.25f, 0.28f));
            UiKit.Text(new Rect(ix + 164f, iy - 1f, 120f, 22f), g.HasPhone ? (g.HasSim ? "F12 телефон" : "нет SIM") : "нет телефона", 12, UiKit.Dim, TextAnchor.MiddleLeft);

            // статус ФСБ рядом с полосой HP
            int wanted = g.Wanted;
            string fsbText = g.Chased ? "ФСБ: ПРЕСЛЕДУЮТ" : (wanted > 0 ? "ФСБ: розыск " + wanted + "/4" : "ФСБ: спокойно");
            Color fsbColor = g.Chased ? new Color(1f, 0.35f, 0.35f)
                           : wanted > 0 ? new Color(1f, 0.7f, 0.35f)
                           : new Color(0.55f, 0.85f, 0.6f);
            UiKit.Fill(new Rect(x, y + 70f, 4f, 16f), fsbColor);
            UiKit.Text(new Rect(x + 10f, y + 68f, 270f, 20f), fsbText, 13, fsbColor, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        // ─────────────────────────────────────────────────────────── деньги и розыск

        void DrawMoneyAndWanted(Game g)
        {
            float w = 210f;
            float x = Screen.width - w - 18f;
            float y = 18f;
            UiKit.Fill(new Rect(x - 8f, y - 8f, w + 16f, 78f), new Color(0.04f, 0.05f, 0.07f, 0.55f));

            UiKit.Text(new Rect(x, y, w, 24f), g.Money.ToString("N0") + " ₽", 22, new Color(0.6f, 0.95f, 0.65f), TextAnchor.MiddleRight, FontStyle.Bold);
            UiKit.Text(new Rect(x, y + 24f, w, 18f), g.ClockString + "  ·  Атагинск", 13, UiKit.Dim, TextAnchor.MiddleRight);

            int wanted = g.Wanted;
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(x + w - 18f - i * 22f, y + 46f, 16f, 16f);
                UiKit.IconStar(r, i < wanted ? new Color(1f, 0.35f, 0.35f) : new Color(0.25f, 0.27f, 0.3f));
            }
            if (wanted > 0)
                UiKit.Text(new Rect(x, y + 44f, w - 96f, 18f), g.Chased ? "ПОГОНЯ ФСБ" : "розыск", 13, new Color(1f, 0.45f, 0.45f), TextAnchor.MiddleRight, FontStyle.Bold);
        }

        // ─────────────────────────────────────────────────────────── работа

        void DrawJob(Game g)
        {
            var jobs = g.Jobs;
            if (jobs == null || jobs.Kind == JobKind.None) return;

            float x = 18f, y = 132f, w = 380f;
            UiKit.Fill(new Rect(x - 6f, y - 6f, w + 12f, 74f), new Color(0.04f, 0.05f, 0.07f, 0.55f));
            UiKit.Fill(new Rect(x - 6f, y - 6f, 3f, 74f), jobs.Kind == JobKind.Taxi ? UiKit.Accent2 : UiKit.Accent);
            UiKit.Text(new Rect(x, y, w, 20f), jobs.Kind == JobKind.Taxi ? "РАБОТА: ТАКСИ" : "РАБОТА: АВТОБУС №7", 14, UiKit.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(x, y + 20f, w, 20f), jobs.ObjectiveLabel, 14, UiKit.TextColor, TextAnchor.MiddleLeft);

            if (jobs.Kind == JobKind.Bus && jobs.Boarding)
            {
                UiKit.Bar(new Rect(x, y + 44f, 260f, 10f), jobs.BoardingProgress, UiKit.Ok, new Color(0f, 0f, 0f, 0.6f));
                UiKit.Text(new Rect(x + 270f, y + 38f, 110f, 20f), "посадка...", 12, UiKit.Dim, TextAnchor.MiddleLeft);
            }
            else if (g.PlayerCar != null && jobs.HasObjective)
            {
                float d = Vector3.Distance(g.Player.transform.position, jobs.ObjectivePos);
                UiKit.Text(new Rect(x, y + 42f, 260f, 20f), "до цели: " + Mathf.RoundToInt(d) + " м", 13, UiKit.Dim, TextAnchor.MiddleLeft);
            }
        }

        // ─────────────────────────────────────────────────────────── спидометр

        void DrawSpeed(Game g)
        {
            var car = g.PlayerCar;
            if (car == null) return;

            float w = 190f;
            float x = Screen.width - w - 18f;
            float y = Screen.height - 108f;
            UiKit.Fill(new Rect(x, y, w, 90f), new Color(0.04f, 0.05f, 0.07f, 0.6f));

            UiKit.Text(new Rect(x, y + 4f, w - 12f, 44f), Mathf.RoundToInt(car.SpeedKph).ToString(), 40, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            UiKit.Text(new Rect(x + 12f, y + 16f, 60f, 24f), "км/ч", 14, UiKit.Dim, TextAnchor.MiddleLeft);
            UiKit.Text(new Rect(x + 12f, y + 44f, w - 24f, 18f), car.Profile.Name, 12, UiKit.Dim, TextAnchor.MiddleRight);
            UiKit.Text(new Rect(x + 12f, y + 62f, w - 24f, 18f), "[Shift] дрифт · [Space] тормоз", 11, new Color(0.55f, 0.6f, 0.66f), TextAnchor.MiddleLeft);
            if (car.InDrift && car.SpeedKph > 25f)
                UiKit.Text(new Rect(x - 120f, y + 60f, 110f, 22f), "ДРИФТ!", 16, UiKit.Accent2, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        // ─────────────────────────────────────────────────────────── мини-карта

        void DrawMinimap(Game g)
        {
            if (g.World == null || g.Player == null) return;

            float size = 205f;
            var r = new Rect(18f, Screen.height - size - 18f, size, size);
            UiKit.Fill(r, new Color(0.05f, 0.06f, 0.08f, 0.72f));
            UiKit.PanelBox(r, new Color(0f, 0f, 0f, 0f), new Color(0.30f, 0.35f, 0.42f, 0.95f));

            const float half = 200f;
            float sc = size / (half * 2f);
            System.Func<Vector3, Vector2> map = p =>
                new Vector2(r.x + (p.x + half) * sc, r.y + (half - p.z) * sc);

            float[] coords = { -100f, 0f, 100f };
            var roadColor = new Color(0.24f, 0.26f, 0.30f, 1f);
            for (int i = 0; i < coords.Length; i++)
            {
                Vector2 v = map(new Vector3(coords[i], 0f, 0f));
                UiKit.Fill(new Rect(v.x - 8f * sc, r.y + 1f, 16f * sc, size - 2f), roadColor);
                UiKit.Fill(new Rect(r.x + 1f, v.y - 8f * sc, size - 2f, 16f * sc), roadColor);
            }

            System.Action<Vector3, Color, float> dot = (p, c, rad) =>
            {
                Vector2 v = map(p);
                UiKit.Fill(new Rect(v.x - rad, v.y - rad, rad * 2f, rad * 2f), c);
            };

            dot(g.World.StationDoor, new Color(1f, 0.85f, 0.3f), 4.5f);   // вокзал
            dot(g.World.FsbDoor, new Color(0.95f, 0.35f, 0.35f), 4f);     // ФСБ
            dot(g.World.KpkDoor, new Color(0.7f, 0.35f, 0.35f), 3.5f);    // КПЗ
            dot(g.World.ShopDoor, new Color(0.35f, 0.9f, 0.55f), 3.5f);   // 24/7
            dot(g.World.DealerDoor, new Color(0.3f, 0.8f, 1f), 4f);       // AvtoDyadya
            dot(g.World.TuningPoint, new Color(1f, 0.75f, 0.25f), 3.5f);  // тюнинг
            dot(g.World.Hospital, new Color(0.95f, 0.95f, 0.95f), 3f);    // больница

            if (g.Jobs != null && g.Jobs.HasObjective)
            {
                float pulse = 3.5f + Mathf.Sin(Time.time * 5f) * 1.5f;
                dot(g.Jobs.ObjectivePos, new Color(0.25f, 0.95f, 1f), pulse);
            }

            if (g.Fsb != null && g.Wanted > 0)
            {
                var agents = g.Fsb.Agents;
                for (int i = 0; i < agents.Count; i++)
                    if (agents[i] != null) dot(agents[i].transform.position, new Color(1f, 0.25f, 0.25f), 2.5f);
            }

            Vector3 pp = g.Player.transform.position;
            Vector2 pv = map(pp);
            float yaw = (g.PlayerCar != null ? g.PlayerCar.transform.eulerAngles.y : g.Player.transform.eulerAngles.y) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Sin(yaw), -Mathf.Cos(yaw));
            UiKit.Fill(new Rect(pv.x + dir.x * 7f - 1.5f, pv.y + dir.y * 7f - 1.5f, 3f, 3f), Color.white);
            UiKit.Fill(new Rect(pv.x - 3f, pv.y - 3f, 6f, 6f), new Color(0.95f, 0.98f, 1f));

            UiKit.Text(new Rect(r.x, r.y - 20f, size, 18f), "АТАГИНСК · КАРТА", 12, UiKit.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(r.xMax - 20f, r.y + 3f, 16f, 16f), "С", 11, UiKit.Dim, TextAnchor.MiddleCenter);
        }

        // ─────────────────────────────────────────────────────────── подсказки

        void DrawPrompt(Game g)
        {
            if (string.IsNullOrEmpty(Prompt)) return;
            float w = Mathf.Min(620f, Screen.width - 80f);
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height - 120f, w, 34f);
            UiKit.Fill(r, new Color(0.03f, 0.04f, 0.06f, 0.8f));
            UiKit.Fill(new Rect(r.x, r.y, 3f, r.height), UiKit.Accent);
            UiKit.Text(r, Prompt, 15, UiKit.TextColor, TextAnchor.MiddleCenter);
        }

        void DrawIntro(Game g)
        {
            if (introTimer <= 0f) return;
            float a = Mathf.Clamp01(introTimer / 3f);
            float w = 640f;
            var r = new Rect((Screen.width - w) * 0.5f, 90f, w, 104f);
            UiKit.Fill(r, new Color(0.03f, 0.04f, 0.06f, 0.75f * a));
            UiKit.Text(new Rect(r.x, r.y + 12f, w, 30f), "АТАГИНСКИЙ РАЙОН", 24, new Color(0.9f, 0.95f, 1f, a), TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Text(new Rect(r.x, r.y + 44f, w, 22f), "Вокзал · такси · автобус №7 · ФСБ · КПЗ · 24/7 · AvtoDyadya", 14, new Color(0.75f, 0.82f, 0.9f, a), TextAnchor.MiddleCenter);
            UiKit.Text(new Rect(r.x, r.y + 70f, w, 22f), "F12 — телефон · E — действие · ЛКМ/F — удар · H — аптечка · M — маска", 13, new Color(0.65f, 0.72f, 0.8f, a), TextAnchor.MiddleCenter);
        }

        // ─────────────────────────────────────────────────────────── КПЗ

        void DrawJail(Game g)
        {
            if (g.Jail == null || !g.Jail.IsJailed) return;

            float w = 560f;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.28f, w, 210f);
            UiKit.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.25f));
            UiKit.PanelBox(r, new Color(0.05f, 0.06f, 0.08f, 0.94f), new Color(0.5f, 0.2f, 0.2f));
            UiKit.Text(new Rect(r.x, r.y + 16f, w, 30f), "КПЗ · ИЗОЛЯТОР", 22, new Color(0.95f, 0.45f, 0.45f), TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Text(new Rect(r.x, r.y + 52f, w, 46f), g.Jail.TimerText, 40, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Text(new Rect(r.x + 30f, r.y + 108f, w - 60f, 50f), g.Jail.Quote, 16, new Color(0.85f, 0.88f, 0.92f), TextAnchor.MiddleCenter);
            UiKit.Text(new Rect(r.x, r.y + 168f, w, 24f), "Подойдите к Вору и нажмите E — он даст совет", 14, UiKit.Dim, TextAnchor.MiddleCenter);
        }
    }
}
