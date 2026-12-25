using UnityEngine;

namespace Ataginsk
{
    /// <summary>
    /// Телефон (F12): работы, магазин 24/7 (телефон, SIM, аптечка, маска),
    /// автосалон AvtoDyadya, тюнинг, статус ФСБ и заметки. Работает только при наличии телефона и SIM.
    /// </summary>
    public class PhoneUI : MonoBehaviour
    {
        enum App { Home, Jobs, Shop, Dealer, Tuning, Fsb, Notes }

        public bool IsOpen;
        App screen = App.Home;
        float scroll;
        int spawnCounter;

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            var g = Game.I;
            if (g == null || g.Cinematic || g.InJail) return;
            IsOpen = true;
            screen = App.Home;
            scroll = 0f;
        }

        public void Close() { IsOpen = false; }

        /// <summary>Касса 24/7 открывается и без телефона — иначе телефон не купить.</summary>
        public void OpenShop()
        {
            var g = Game.I;
            if (g == null || g.Cinematic || g.InJail) return;
            IsOpen = true;
            screen = App.Shop;
            scroll = 0f;
        }
        public void OpenDealer() { OpenApp(App.Dealer); }
        public void OpenTuning() { OpenApp(App.Tuning); }
        public void OpenJobs() { OpenApp(App.Jobs); }

        void OpenApp(App s)
        {
            var g = Game.I;
            if (g == null) return;
            if (!g.HasPhone)
            {
                g.Notify.Show("Телефона нет. Купи в магазине 24/7", 3.5f, UiKit.Accent2);
                return;
            }
            if (!g.HasSim)
            {
                g.Notify.Show("В телефоне нет SIM-карты. Купи в 24/7", 3.5f, UiKit.Accent2);
                return;
            }
            if (g.Cinematic || g.InJail) return;
            IsOpen = true;
            screen = s;
            scroll = 0f;
        }

        // ─────────────────────────────────────────────────────────── отрисовка

        void OnGUI()
        {
            var g = Game.I;
            if (g == null || !IsOpen) return;
            UiKit.Begin();

            float k = Mathf.Clamp(Mathf.Min(Screen.height / 780f, Screen.width / 1300f), 0.65f, 1.1f);
            float w = 400f * k;
            float h = 690f * k;
            var phone = new Rect(Screen.width - w - 30f * k, (Screen.height - h) * 0.5f, w, h);

            // тень и корпус
            UiKit.Shadow(phone, 10f, 0.25f);
            UiKit.PanelBox(phone, new Color(0.07f, 0.08f, 0.10f, 0.98f), new Color(0.22f, 0.25f, 0.3f));

            // экран
            var screenRect = new Rect(phone.x + 10f * k, phone.y + 10f * k, phone.width - 20f * k, phone.height - 20f * k);
            UiKit.Fill(screenRect, new Color(0.10f, 0.12f, 0.15f, 1f));

            DrawStatusBar(screenRect, k, g);

            var content = new Rect(screenRect.x + 12f * k, screenRect.y + 54f * k, screenRect.width - 24f * k, screenRect.height - 100f * k);

            if (!g.HasPhone && screen != App.Shop)
            {
                UiKit.Text(new Rect(content.x, content.y + 120f * k, content.width, 34f * k), "ТЕЛЕФОНА НЕТ", (int)(20f * k), UiKit.Dim, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Text(new Rect(content.x, content.y + 160f * k, content.width, 60f * k), "Телефон «Атагинск-М» продаётся в магазине 24/7 за 800 ₽", (int)(13f * k), UiKit.Dim, TextAnchor.MiddleCenter);
                return;
            }

            if (g.HasPhone && !g.HasSim && screen != App.Shop && screen != App.Notes)
            {
                DrawNoSim(content, k);
            }
            else
            {
                switch (screen)
                {
                    case App.Home: DrawHome(content, k, g); break;
                    case App.Jobs: DrawJobs(content, k, g); break;
                    case App.Shop: DrawShop(content, k, g); break;
                    case App.Dealer: DrawDealer(content, k, g); break;
                    case App.Tuning: DrawTuning(content, k, g); break;
                    case App.Fsb: DrawFsb(content, k, g); break;
                    case App.Notes: DrawNotes(content, k, g); break;
                }
            }

            // нижняя панель
            var footer = new Rect(screenRect.x + 12f * k, screenRect.yMax - 42f * k, screenRect.width - 24f * k, 30f * k);
            if (screen != App.Home)
            {
                if (UiKit.Btn(new Rect(footer.x, footer.y, 90f * k, footer.height), "◀ назад", (int)(14f * k)))
                {
                    screen = App.Home;
                }
            }
            UiKit.Text(new Rect(footer.x + (screen != App.Home ? 100f * k : 0f), footer.y, footer.width - 110f * k, footer.height),
                       "F12 — закрыть", (int)(12f * k), UiKit.Dim, TextAnchor.MiddleRight);
        }

        void DrawStatusBar(Rect r, float k, Game g)
        {
            UiKit.Text(new Rect(r.x + 14f * k, r.y + 6f * k, 160f * k, 26f * k), "АТАГИНСК", (int)(17f * k), UiKit.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(r.x + r.width - 190f * k, r.y + 6f * k, 100f * k, 26f * k), g.ClockString, (int)(15f * k), UiKit.TextColor, TextAnchor.MiddleRight);
            UiKit.Text(new Rect(r.x + r.width - 86f * k, r.y + 6f * k, 72f * k, 26f * k), g.HasSim ? (g.Wanted > 0 ? "ФСБ " + g.Wanted : "SIM ✓") : "нет SIM",
                       (int)(12f * k), g.HasSim ? (g.Wanted > 0 ? new Color(1f, 0.5f, 0.5f) : UiKit.Ok) : UiKit.Danger, TextAnchor.MiddleRight);
            UiKit.Fill(new Rect(r.x + 10f * k, r.y + 36f * k, r.width - 20f * k, 1.5f), new Color(0.3f, 0.35f, 0.42f, 0.8f));
        }

        void DrawNoSim(Rect r, float k)
        {
            UiKit.Text(r, "НЕТ SIM-КАРТЫ", (int)(20f * k), UiKit.Danger, TextAnchor.MiddleCenter, FontStyle.Bold);
            var b = new Rect(r.center.x - 90f * k, r.center.y, 180f * k, 36f * k);
            if (UiKit.Btn(b, "Купить SIM — 300 ₽", (int)(13f * k))) BuyItem(ItemKind.Sim, k);
            UiKit.Text(new Rect(r.x, r.center.y + 50f * k, r.width, 40f * k), "SIM-карта нужна для звонков, работ и заказов", (int)(12f * k), UiKit.Dim, TextAnchor.MiddleCenter);
        }

        // ─────────────────────────────────────────────────────────── главный экран

        void DrawHome(Rect r, float k, Game g)
        {
            float gap = 12f * k;
            float cw = (r.width - gap) * 0.5f;
            float ch = 86f * k;

            if (Tile(new Rect(r.x, r.y, cw, ch), 0, "Работа", g.Jobs.Kind == JobKind.None ? "такси, автобус" : "смена идёт", UiKit.Accent2, k))
                screen = App.Jobs;
            if (Tile(new Rect(r.x + cw + gap, r.y, cw, ch), 1, "Магазин 24/7", "телефон, SIM, аптечка", new Color(0.25f, 0.85f, 0.5f), k))
                screen = App.Shop;

            float y2 = r.y + ch + gap;
            if (Tile(new Rect(r.x, y2, cw, ch), 2, "AvtoDyadya", "автосалон", UiKit.Accent, k))
                screen = App.Dealer;
            if (Tile(new Rect(r.x + cw + gap, y2, cw, ch), 3, "Тюнинг", "покраска, мотор", new Color(1f, 0.75f, 0.25f), k))
                screen = App.Tuning;

            float y3 = y2 + ch + gap;
            if (Tile(new Rect(r.x, y3, cw, ch), 4, "ФСБ", g.Wanted > 0 ? "розыск " + g.Wanted : "спокойно", new Color(1f, 0.4f, 0.4f), k))
                screen = App.Fsb;
            if (Tile(new Rect(r.x + cw + gap, y3, cw, ch), 5, "Заметки", "подсказки", new Color(0.75f, 0.78f, 0.85f), k))
                screen = App.Notes;

            // карточка игрока
            var card = new Rect(r.x, y3 + ch + gap * 1.5f, r.width, 96f * k);
            UiKit.PanelBox(card, new Color(0.13f, 0.16f, 0.2f), new Color(0.25f, 0.3f, 0.36f));
            UiKit.Text(new Rect(card.x + 12f * k, card.y + 8f * k, card.width - 24f * k, 22f * k), "ДЯДЯ ЗАХАР · АТАГИНСК", (int)(13f * k), UiKit.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(card.x + 12f * k, card.y + 32f * k, card.width - 24f * k, 26f * k), g.Money.ToString("N0") + " ₽", (int)(22f * k), new Color(0.6f, 0.95f, 0.65f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(card.x + 12f * k, card.y + 60f * k, card.width - 24f * k, 24f * k),
                       "HP " + Mathf.RoundToInt(g.Health) + " · аптечек " + g.Medkits + " · " + (g.HasMask ? (g.MaskOn ? "в маске" : "маска есть") : "без маски"),
                       (int)(12f * k), UiKit.Dim, TextAnchor.MiddleLeft);
        }

        bool Tile(Rect r, int icon, string title, string sub, Color accent, float k)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            UiKit.PanelBox(r, hover ? new Color(0.20f, 0.25f, 0.31f) : new Color(0.14f, 0.17f, 0.21f), accent * 0.85f);
            UiKit.Fill(new Rect(r.x, r.y, 3f * k, r.height), accent);
            DrawIcon(icon, new Rect(r.x + 12f * k, r.y + 14f * k, 26f * k, 26f * k), accent);
            UiKit.Text(new Rect(r.x + 46f * k, r.y + 12f * k, r.width - 54f * k, 24f * k), title, (int)(15f * k), UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(r.x + 46f * k, r.y + 36f * k, r.width - 54f * k, 24f * k), sub, (int)(11.5f * k), UiKit.Dim, TextAnchor.MiddleLeft);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void DrawIcon(int kind, Rect r, Color c)
        {
            switch (kind)
            {
                case 0: UiKit.IconCar(r, c); break;
                case 1: UiKit.IconShop(r, c); break;
                case 2: UiKit.IconCar(r, c); break;
                case 3: UiKit.IconWrench(r, c); break;
                case 4: UiKit.IconStar(r, c); break;
                default: UiKit.IconPhone(r, c, UiKit.PanelLight); break;
            }
        }

        // ─────────────────────────────────────────────────────────── работы

        void DrawJobs(Rect r, float k, Game g)
        {
            UiKit.Text(new Rect(r.x, r.y, r.width, 26f * k), "РАБОТЫ В РАЙОНЕ", (int)(16f * k), UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);

            var card1 = new Rect(r.x, r.y + 34f * k, r.width, 104f * k);
            UiKit.PanelBox(card1, new Color(0.14f, 0.17f, 0.21f), new Color(0.95f, 0.8f, 0.25f));
            UiKit.Text(new Rect(card1.x + 12f * k, card1.y + 10f * k, card1.width - 24f * k, 24f * k), "ТАКСИ «АТАГИНСК»", (int)(14f * k), UiKit.Accent2, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(card1.x + 12f * k, card1.y + 34f * k, card1.width - 24f * k, 40f * k), "Заказы по точкам. Такси стоит на стоянке у вокзала. За поездку 350 ₽ + 9 ₽/м.", (int)(11.5f * k), UiKit.Dim, TextAnchor.MiddleLeft);
            if (UiKit.Btn(new Rect(card1.x + 12f * k, card1.y + 70f * k, (card1.width - 30f * k) * 0.5f, 26f * k), "Начать", (int)(13f * k), g.Jobs.Kind == JobKind.Taxi))
                g.Jobs.StartTaxi();
            if (UiKit.Btn(new Rect(card1.x + 12f * k + (card1.width - 30f * k) * 0.5f + 6f * k, card1.y + 70f * k, (card1.width - 30f * k) * 0.5f, 26f * k), "Отменить", (int)(13f * k), false))
                g.Jobs.CancelJob();

            var card2 = new Rect(r.x, r.y + 148f * k, r.width, 118f * k);
            UiKit.PanelBox(card2, new Color(0.14f, 0.17f, 0.21f), new Color(0.25f, 0.8f, 0.95f));
            UiKit.Text(new Rect(card2.x + 12f * k, card2.y + 10f * k, card2.width - 24f * k, 24f * k), "АВТОБУС №7", (int)(14f * k), UiKit.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(card2.x + 12f * k, card2.y + 34f * k, card2.width - 24f * k, 56f * k), "Маршрут по 6 остановкам: вокзал, Ленина, ФСБ, 24/7, AvtoDyadya, КПЗ. Остановитесь и ждите посадку. 150 ₽ за остановку + 30 ₽ за пассажира.", (int)(11.5f * k), UiKit.Dim, TextAnchor.MiddleLeft);
            if (UiKit.Btn(new Rect(card2.x + 12f * k, card2.y + 88f * k, (card2.width - 30f * k) * 0.5f, 26f * k), "Начать", (int)(13f * k), g.Jobs.Kind == JobKind.Bus))
                g.Jobs.StartBus();
            if (UiKit.Btn(new Rect(card2.x + 12f * k + (card2.width - 30f * k) * 0.5f + 6f * k, card2.y + 88f * k, (card2.width - 30f * k) * 0.5f, 26f * k), "Отменить", (int)(13f * k), false))
                g.Jobs.CancelJob();

            var info = new Rect(r.x, r.y + 276f * k, r.width, 90f * k);
            UiKit.PanelBox(info, new Color(0.12f, 0.14f, 0.18f), new Color(0.24f, 0.28f, 0.34f));
            string status = g.Jobs.Kind == JobKind.None ? "Смена не начата" : g.Jobs.StatusLine;
            UiKit.Text(new Rect(info.x + 12f * k, info.y + 8f * k, info.width - 24f * k, 20f * k), "СТАТУС", (int)(11f * k), UiKit.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(info.x + 12f * k, info.y + 28f * k, info.width - 24f * k, 50f * k), status, (int)(12f * k), UiKit.TextColor, TextAnchor.MiddleLeft);
        }

        // ─────────────────────────────────────────────────────────── магазин

        enum ItemKind { Phone, Sim, Medkit, Mask }

        void DrawShop(Rect r, float k, Game g)
        {
            UiKit.Text(new Rect(r.x, r.y, r.width, 24f * k), g.HasPhone ? "МАГАЗИН 24/7" : "КАССА 24/7", (int)(16f * k), UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(r.x, r.y + 22f * k, r.width, 18f * k), "Доставка по району — 30 секунд", (int)(11f * k), UiKit.Dim, TextAnchor.MiddleLeft);

            float y = r.y + 48f * k;
            float hgt = 64f * k;
            ItemRow(new Rect(r.x, y, r.width, hgt), k, "Телефон «Атагинск-М»", "Рабочий телефон с приложениями", 800, ItemKind.Phone, g.HasPhone ? "куплен" : "800 ₽", g.HasPhone, 1);
            ItemRow(new Rect(r.x, y + hgt + 8f * k, r.width, hgt), k, "SIM-карта", "Без неё телефон не работает", 300, ItemKind.Sim, g.HasSim ? "вставлена" : "300 ₽", g.HasSim, 2);
            ItemRow(new Rect(r.x, y + (hgt + 8f * k) * 2f, r.width, hgt), k, "Аптечка", "Восстанавливает 50 HP (клавиша H)", 500, ItemKind.Medkit, "500 ₽ · есть " + g.Medkits, false, 3);
            ItemRow(new Rect(r.x, y + (hgt + 8f * k) * 3f, r.width, hgt), k, "Маска", "Снижает рост розыска (клавиша M)", 700, ItemKind.Mask, g.HasMask ? "куплена" : "700 ₽", g.HasMask, 4);
        }

        void ItemRow(Rect r, float k, string title, string sub, int price, ItemKind kind, string right, bool owned, int icon)
        {
            UiKit.PanelBox(r, new Color(0.14f, 0.17f, 0.21f), new Color(0.26f, 0.31f, 0.37f));
            var ir = new Rect(r.x + 10f * k, r.y + 14f * k, 32f * k, 32f * k);
            switch (icon)
            {
                case 1: UiKit.IconPhone(ir, new Color(0.35f, 0.4f, 0.46f), new Color(0.4f, 0.85f, 1f)); break;
                case 2: UiKit.IconSim(ir, new Color(0.7f, 0.78f, 0.85f)); break;
                case 3: UiKit.IconMedkit(ir, new Color(0.92f, 0.96f, 0.96f)); break;
                default: UiKit.IconMask(ir, new Color(0.35f, 0.38f, 0.42f)); break;
            }
            UiKit.Text(new Rect(r.x + 52f * k, r.y + 8f * k, r.width - 190f * k, 22f * k), title, (int)(13.5f * k), UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(r.x + 52f * k, r.y + 30f * k, r.width - 190f * k, 28f * k), sub, (int)(11f * k), UiKit.Dim, TextAnchor.MiddleLeft);

            var br = new Rect(r.xMax - 132f * k, r.y + 16f * k, 120f * k, 32f * k);
            if (owned)
            {
                UiKit.PanelBox(br, new Color(0.15f, 0.22f, 0.18f), new Color(0.3f, 0.55f, 0.35f));
                UiKit.Text(br, right, (int)(12f * k), UiKit.Ok, TextAnchor.MiddleCenter);
            }
            else if (UiKit.Btn(br, right, (int)(12f * k)))
            {
                BuyItem(kind, k);
            }
        }

        void BuyItem(ItemKind kind, float k)
        {
            var g = Game.I;
            if (g == null) return;
            switch (kind)
            {
                case ItemKind.Phone:
                    if (g.HasPhone) return;
                    if (g.Spend(800, "телефон")) { g.HasPhone = true; g.Notify.Show("Телефон куплен. Теперь нужна SIM-карта", 3.5f, UiKit.Ok); }
                    break;
                case ItemKind.Sim:
                    if (g.HasSim) return;
                    if (!g.HasPhone) { g.Notify.Show("Сначала купи телефон", 3f, UiKit.Accent2); return; }
                    if (g.Spend(300, "SIM-карта")) { g.HasSim = true; g.Notify.Show("SIM-карта вставлена. Все приложения доступны", 3.5f, UiKit.Ok); }
                    break;
                case ItemKind.Medkit:
                    if (g.Spend(500, "аптечка")) g.Medkits++;
                    break;
                case ItemKind.Mask:
                    if (g.HasMask) return;
                    if (g.Spend(700, "маска")) { g.HasMask = true; g.Notify.Show("Маска куплена. Надень её на M", 3.5f, UiKit.Ok); }
                    break;
            }
        }

        // ─────────────────────────────────────────────────────────── автосалон

        void DrawDealer(Rect r, float k, Game g)
        {
            UiKit.Text(new Rect(r.x, r.y, r.width, 26f * k), "AvtoDyadya", (int)(18f * k), UiKit.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(r.x, r.y + 24f * k, r.width, 18f * k), "машины с реальной физикой · от дешёвых к дорогим", (int)(10.5f * k), UiKit.Dim, TextAnchor.MiddleLeft);

            var list = CarCatalog.Dealer;
            float top = r.y + 50f * k;
            float rowH = 60f * k;
            var area = new Rect(r.x, top, r.width, r.height - (top - r.y) - 10f * k);

            float total = list.Count * (rowH + 6f * k);
            scroll = Mathf.Clamp(scroll, 0f, Mathf.Max(0f, total - area.height));
            scroll -= Input.mouseScrollDelta.y * 30f * k;
            scroll = Mathf.Clamp(scroll, 0f, Mathf.Max(0f, total - area.height));

            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                float y = top + i * (rowH + 6f * k) - scroll;
                if (y + rowH < top - 2f || y > area.yMax) continue;
                var row = new Rect(r.x, y, r.width - 14f * k, rowH);
                bool canBuy = g.Money >= p.Price;
                UiKit.PanelBox(row, new Color(0.14f, 0.17f, 0.21f), canBuy ? new Color(0.26f, 0.31f, 0.37f) : new Color(0.2f, 0.22f, 0.24f));
                UiKit.Fill(new Rect(row.x, row.y, 3f * k, row.height), p.Color);
                UiKit.Text(new Rect(row.x + 12f * k, row.y + 6f * k, row.width - 130f * k, 22f * k), p.Name, (int)(13.5f * k), UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiKit.Text(new Rect(row.x + 12f * k, row.y + 28f * k, row.width - 130f * k, 24f * k),
                           p.TopSpeed + " км/ч · " + p.Mass + " кг · " + DriveName(p.Drive), (int)(11f * k), UiKit.Dim, TextAnchor.MiddleLeft);
                var br = new Rect(row.xMax - 112f * k, row.y + 14f * k, 104f * k, rowH - 28f * k);
                if (UiKit.Btn(br, p.Price.ToString("N0") + " ₽", (int)(12f * k), false, canBuy))
                    BuyCar(p);
            }
            // полоса прокрутки
            if (total > area.height)
                UiKit.Fill(new Rect(r.xMax - 8f * k, area.y + (scroll / total) * area.height, 6f * k, Mathf.Max(24f * k, area.height * (area.height / total))), new Color(0.4f, 0.45f, 0.5f, 0.8f));
        }

        static string DriveName(int d)
        {
            if (d == 1) return "полный привод";
            if (d == 2) return "передний привод";
            return "задний привод";
        }

        void BuyCar(CarProfile p)
        {
            var g = Game.I;
            if (g == null || g.World == null) return;
            if (!g.Spend(p.Price, p.Name)) return;

            int idx = spawnCounter++ % 8;
            Vector3 pos = g.World.DealerParking + new Vector3(-21f + idx * 6f, 0.2f, 2f);
            var car = CarControl.Spawn(p, pos, Quaternion.Euler(0f, 180f, 0f), g.World.Root);
            g.Notify.Show("Куплено: " + p.Name + ". Машина на парковке AvtoDyadya", 4.5f, UiKit.Ok);
        }

        // ─────────────────────────────────────────────────────────── тюнинг

        void DrawTuning(Rect r, float k, Game g)
        {
            UiKit.Text(new Rect(r.x, r.y, r.width, 26f * k), "AvtoDyadya TUNING", (int)(16f * k), new Color(1f, 0.78f, 0.25f), TextAnchor.MiddleLeft, FontStyle.Bold);

            var car = g.PlayerCar;
            bool near = g.World != null && g.Player != null &&
                        Vector3.Distance(g.Player.transform.position, g.World.TuningPoint) < 34f;

            if (car == null)
            {
                UiKit.Text(new Rect(r.x, r.y + 60f * k, r.width, 60f * k), "Сядьте в машину и подъедьте к AvtoDyadya Tuning", (int)(13f * k), UiKit.Dim, TextAnchor.MiddleLeft);
                return;
            }
            if (!near)
            {
                UiKit.Text(new Rect(r.x, r.y + 40f * k, r.width, 40f * k), "Подъедьте ближе к тюнингу (жёлтая вывеска на юге района)", (int)(12f * k), UiKit.Accent2, TextAnchor.MiddleLeft);
            }

            var info = new Rect(r.x, r.y + 34f * k, r.width, 76f * k);
            UiKit.PanelBox(info, new Color(0.14f, 0.17f, 0.21f), new Color(0.3f, 0.34f, 0.4f));
            UiKit.Text(new Rect(info.x + 12f * k, info.y + 8f * k, info.width - 24f * k, 22f * k), car.Profile.Name, (int)(13.5f * k), UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(info.x + 12f * k, info.y + 32f * k, info.width - 24f * k, 36f * k),
                       "мотор x" + car.Profile.PowerMul.ToString("F2") + " · сцепление x" + car.Profile.GripMul.ToString("F2") + " · уровень " + car.Profile.TuneLevel,
                       (int)(11.5f * k), UiKit.Dim, TextAnchor.MiddleLeft);

            float y = r.y + 122f * k;
            float bw = r.width - 12f * k;
            float bh = 40f * k;

            if (UiKit.Btn(new Rect(r.x, y, bw, bh), "Покрасить — 800 ₽", (int)(13f * k), false, near))
                TunePaint(car);
            if (UiKit.Btn(new Rect(r.x, y + bh + 8f * k, bw, bh), "Двигатель + (" + (car.Profile.TuneLevel >= 3 ? "макс" : "1500 ₽") + ")", (int)(13f * k), false, near && car.Profile.TuneLevel < 3))
                TuneEngine(car);
            if (UiKit.Btn(new Rect(r.x, y + (bh + 8f * k) * 2f, bw, bh), "Сцепление + (1200 ₽)", (int)(13f * k), false, near))
                TuneGrip(car);
            if (UiKit.Btn(new Rect(r.x, y + (bh + 8f * k) * 3f, bw, bh), "Ремонт кузова — 400 ₽", (int)(13f * k), false, near))
                TuneRepair(car);
        }

        void TunePaint(CarControl car)
        {
            var g = Game.I;
            if (!g.Spend(800, "покраска")) return;
            Color[] palette =
            {
                new Color(0.85f, 0.15f, 0.15f), new Color(0.15f, 0.35f, 0.8f), new Color(0.1f, 0.1f, 0.12f),
                new Color(0.9f, 0.9f, 0.92f), new Color(0.95f, 0.75f, 0.15f), new Color(0.2f, 0.7f, 0.45f),
                new Color(0.6f, 0.25f, 0.75f), new Color(0.25f, 0.75f, 0.85f)
            };
            car.Profile.Color = palette[Random.Range(0, palette.Length)];
            car.Profile.TuneLevel++;
            RebuildVisual(car);
            g.Notify.Show("Машина покрашена", 2.5f, UiKit.Ok);
        }

        void TuneEngine(CarControl car)
        {
            var g = Game.I;
            if (car.Profile.TuneLevel >= 3) { g.Notify.Show("Двигатель уже на максимуме", 2.5f); return; }
            if (!g.Spend(1500, "тюнинг двигателя")) return;
            car.Profile.PowerMul += 0.18f;
            car.Profile.TuneLevel++;
            g.Notify.Show("Двигатель форсирован: мощность x" + car.Profile.PowerMul.ToString("F2"), 3f, UiKit.Ok);
        }

        void TuneGrip(CarControl car)
        {
            var g = Game.I;
            if (!g.Spend(1200, "тюнинг сцепления")) return;
            car.Profile.GripMul += 0.09f;
            g.Notify.Show("Сцепление улучшено: x" + car.Profile.GripMul.ToString("F2"), 3f, UiKit.Ok);
        }

        void TuneRepair(CarControl car)
        {
            var g = Game.I;
            if (!g.Spend(400, "ремонт")) return;
            car.EngineHealth = 100f;
            g.Notify.Show("Кузов отремонтирован", 2.5f, UiKit.Ok);
        }

        void RebuildVisual(CarControl car)
        {
            if (car == null || car.Visual == null) return;
            var old = car.Visual.gameObject;
            Object.Destroy(old);
            car.Visual = CarVisual.Build(car.transform, car.Profile);
            if (car.PlayerDriven && car.Visual.DriverDummy != null) car.Visual.DriverDummy.SetActive(true);
        }

        // ─────────────────────────────────────────────────────────── ФСБ и заметки

        void DrawFsb(Rect r, float k, Game g)
        {
            UiKit.Text(new Rect(r.x, r.y, r.width, 26f * k), "ФСБ · РОЗЫСК", (int)(16f * k), new Color(1f, 0.45f, 0.45f), TextAnchor.MiddleLeft, FontStyle.Bold);

            var card = new Rect(r.x, r.y + 34f * k, r.width, 96f * k);
            UiKit.PanelBox(card, new Color(0.16f, 0.12f, 0.13f), new Color(0.55f, 0.22f, 0.22f));
            UiKit.Text(new Rect(card.x + 12f * k, card.y + 10f * k, card.width - 24f * k, 26f * k),
                       g.Chased ? "ВАС ПРЕСЛЕДУЮТ" : (g.Wanted > 0 ? "РОЗЫСК " + g.Wanted : "ЧИСТ"),
                       (int)(16f * k), g.Wanted > 0 ? new Color(1f, 0.5f, 0.5f) : UiKit.Ok, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Text(new Rect(card.x + 12f * k, card.y + 40f * k, card.width - 24f * k, 48f * k),
                       "Уровень: " + g.Heat.ToString("F1") + " / 4. Первое нарушение прощают, дальше — погоня.", (int)(11.5f * k), UiKit.Dim, TextAnchor.MiddleLeft);

            float y = card.yMax + 14f * k;
            string[] tips =
            {
                "• Не бей людей дважды — второй раз уже погоня.",
                "• Маска (M) замедляет рост розыска.",
                "• Уедешь далеко — ФСБ теряет след через 15 секунд.",
                "• В машине ФСБ остановит тебя и вытащит через окно.",
                "• Из КПЗ выходишь через 3 минуты, штраф 1500 ₽."
            };
            for (int i = 0; i < tips.Length; i++)
                UiKit.Text(new Rect(r.x + 4f * k, y + i * 30f * k, r.width - 8f * k, 28f * k), tips[i], (int)(12f * k), UiKit.TextColor, TextAnchor.MiddleLeft);
        }

        void DrawNotes(Rect r, float k, Game g)
        {
            UiKit.Text(new Rect(r.x, r.y, r.width, 26f * k), "ЗАМЕТКИ", (int)(16f * k), UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            string[] lines =
            {
                "WASD — движение, Shift — бег",
                "Space — прыжок / ручник в машине",
                "Shift в машине — дрифт",
                "E — сесть в машину, действие, выйти",
                "ЛКМ / F — удар, H — аптечка",
                "M — маска, F12 — телефон",
                "",
                "Работы: такси и автобус у вокзала",
                "Магазин: 24/7 (юго-восток района)",
                "Автосалон: AvtoDyadya (юго-запад)",
                "Тюнинг: рядом с 24/7",
                "ФСБ и КПЗ: северо-запад",
                "",
                "Совет: сначала купи телефон и SIM —",
                "без них F12 не работает."
            };
            for (int i = 0; i < lines.Length; i++)
                UiKit.Text(new Rect(r.x + 4f * k, r.y + 34f * k + i * 26f * k, r.width - 8f * k, 24f * k), lines[i], (int)(12f * k), i < 6 ? UiKit.TextColor : UiKit.Dim, TextAnchor.MiddleLeft);
        }
    }
}
