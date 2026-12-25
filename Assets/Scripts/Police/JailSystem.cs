using UnityEngine;

namespace Ataginsk
{
    /// <summary>КПЗ: 3 минуты, цитаты на экране, Вор в загоне с советами (E).</summary>
    public class JailSystem : MonoBehaviour
    {
        public bool IsJailed;
        public float EndTime;
        public float Duration = 180f;
        public string Quote = "";
        public string TimerText = "";

        WorldData world;
        int quoteIndex;
        float quoteTimer;
        GameObject thief;
        string[] quotes =
        {
            "«Свобода — это когда за тобой никто не бежит.»",
            "«Каждый раз, когда бьёшь сотрудника, где-то грустит адвокат.»",
            "«Тише едешь — дальше будешь. Особенно в КПЗ.»",
            "«Не дрифти у поста ФСБ. Просто не надо.»",
            "«Три минуты — не срок. Срок — это когда тебя ждут дома.»",
            "«Маску надел — на треть меньше проблем. Проверено.»"
        };

        string[] thiefTips =
        {
            "Вор: «ФСБ прощает один раз. Второй — и бегут. Третий — вот эта койка.»",
            "Вор: «Хочешь уехать — бери задний привод. Skyline R34 или Supra MK4, они в салоне.»",
            "Вор: «Cybertruck тяжёлый, но ФСБ его не догонит на прямой. Дорого, зато надёжно.»",
            "Вор: «Дрифт — это Shift. Просто держи обороты и не бросай газ резко.»",
            "Вор: «Если ФСБ на хвосте — уходи к вокзалу и в переулки за платформой.»",
            "Вор: «В 24/7 купи маску. С ней розыск растёт в два раза медленнее.»",
            "Вор: «Телефон без симки — просто кирпич. Симка тоже в 24/7, три сотни.»",
            "Вор: «Не бей людей при сотрудниках. Бей, когда никто не смотрит. Шутка. Не бей.»"
        };

        public void Setup(WorldData w)
        {
            world = w;

            // невидимая стена решётки, чтобы из камеры не выйти
            var barWall = new GameObject("CellBarsCollider");
            barWall.transform.position = new Vector3(-50f, 2.4f, 24f);
            var bc = barWall.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.3f, 4.8f, 9.2f);

            // Вор в камере
            var h = Humanoid.Build(null, new Vector3(-57f, 0.3f, 21.5f), Outfit.Thief, 555);
            h.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            thief = h.gameObject;
            InteractPoint.Add(null, new Vector3(-57f, 1.2f, 21.5f), "E — поговорить с Вором", () =>
            {
                if (Game.I.Notify != null)
                    Game.I.Notify.Say("Вор", thiefTips[Random.Range(0, thiefTips.Length)].Replace("Вор: «", "").TrimEnd('»'), 5f);
            }, 2.6f);
        }

        public void SendToJail()
        {
            var g = Game.I;
            if (g == null || world == null) return;

            IsJailed = true;
            g.InJail = true;
            g.ClearWanted();
            EndTime = Time.time + Duration;
            quoteIndex = 0;
            quoteTimer = 0f;
            Quote = quotes[0];

            if (g.Player != null)
            {
                if (g.Player.InCar) g.Player.ExitCar(true);
                if (g.Player.Cc != null) g.Player.Cc.enabled = true;
                if (g.Player.Body != null) g.Player.Body.SetVisible(true);
                g.Player.Teleport(world.KpkCell);
            }
            g.Notify.Show("Вы в КПЗ. Срок: 3 минуты. Поговорите с Вором — он подскажет.", 4.5f, new Color(0.9f, 0.9f, 1f));
            if (g.Hud != null) g.Hud.Prompt = "";
        }

        public void Release()
        {
            var g = Game.I;
            if (g == null) return;
            IsJailed = false;
            g.InJail = false;
            g.ClearWanted();

            if (g.Player != null && world != null) g.Player.Teleport(world.KpkRelease);
            Sound.PlaySfx(Sfx.Door, 0.6f);

            int fine = Mathf.Min(g.Money, 1500);
            g.Money -= fine;
            g.Notify.Show("Вы вышли из КПЗ. Штраф: " + fine + " ₽", 4f, UiKit.Ok);
            if (g.Hud != null) g.Hud.FadeTo(0f);
        }

        void Update()
        {
            if (!IsJailed) { TimerText = ""; return; }

            float left = Mathf.Max(0f, EndTime - Time.time);
            int m = Mathf.FloorToInt(left / 60f);
            int s = Mathf.FloorToInt(left % 60f);
            TimerText = m + ":" + (s < 10 ? "0" : "") + s;
            Quote = quotes[Mathf.Clamp(quoteIndex, 0, quotes.Length - 1)];

            quoteTimer += Time.deltaTime;
            if (quoteTimer > 18f)
            {
                quoteTimer = 0f;
                quoteIndex = (quoteIndex + 1) % quotes.Length;
            }

            if (left <= 0f) Release();
        }
    }
}
