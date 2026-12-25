using UnityEngine;

/// <summary>F12 phone with Russian tabs and server-less local purchases.</summary>
public sealed class PhoneUI : MonoBehaviour
{
    public bool Visible { get; private set; }
    private int tab;
    private Rect windowRect = new Rect(24f, 24f, 540f, 430f);

    public void Toggle()
    {
        Visible = !Visible;
    }

    public void Open()
    {
        Visible = true;
    }

    public void Close()
    {
        Visible = false;
    }

    public void OpenShowroom()
    {
        tab = 2;
        Visible = true;
    }

    private void Update()
    {
        // PlayerController owns F12 during normal play.  This fallback also
        // makes the phone usable in a bare test scene.
        if (Game.I != null && Game.I.Player == null && Input.GetKeyDown(KeyCode.F12))
        {
            Toggle();
        }
        if (Visible && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
    }

    private void OnGUI()
    {
        if (!Visible || Game.I == null)
        {
            return;
        }
        GUI.skin.font = Art.Font;
        windowRect = GUI.Window(9127, windowRect, DrawWindow, "Телефон");
    }

    private void DrawWindow(int id)
    {
        string[] tabs = { "Работы", "24/7", "AvtoDyadya", "Тюнинг", "ФСБ", "Заметки" };
        for (int i = 0; i < tabs.Length; i++)
        {
            if (UiKit.Button(tabs[i], new Rect(10f + i * 86f, 28f, 82f, 34f), 14))
            {
                tab = i;
            }
        }
        UiKit.Panel(new Rect(10f, 70f, 520f, 320f));
        switch (tab)
        {
            case 0:
                DrawJobs();
                break;
            case 1:
                Draw247();
                break;
            case 2:
                DrawShowroom();
                break;
            case 3:
                DrawTuning();
                break;
            case 4:
                DrawFsb();
                break;
            default:
                DrawNotes();
                break;
        }
        UiKit.Label("Баланс: " + Mathf.RoundToInt(Game.I.Money) + " руб.", new Rect(14f, 394f, 300f, 24f), 16, Color.yellow);
        GUI.DragWindow();
    }

    private void DrawJobs()
    {
        UiKit.Label("Работы такси и автобуса №7", new Rect(24f, 82f, 400f, 28f), 20);
        if (UiKit.Button("Заказ такси", new Rect(24f, 122f, 210f, 38f)) && Game.I.Jobs != null)
        {
            Game.I.Jobs.TakeTaxiJob();
        }
        if (UiKit.Button("Автобус №7", new Rect(250f, 122f, 210f, 38f)) && Game.I.Jobs != null)
        {
            Game.I.Jobs.TakeBusJob();
        }
        if (UiKit.Button("Отменить заказ", new Rect(24f, 174f, 210f, 38f)) && Game.I.Jobs != null)
        {
            Game.I.Jobs.CancelJob();
        }
        if (Game.I.Jobs != null)
        {
            UiKit.Label("Заказ: " + Game.I.Jobs.CurrentJob + "   Этап: " + Game.I.Jobs.Stage,
                new Rect(24f, 232f, 460f, 28f), 17);
            UiKit.Label("Пассажиры: " + Game.I.Jobs.Passengers, new Rect(24f, 264f, 460f, 28f), 17);
            UiKit.Label(Game.I.Jobs.GetObjective(), new Rect(24f, 302f, 480f, 56f), 16, Color.yellow);
        }
    }

    private void Draw247()
    {
        UiKit.Label("Круглосуточный сервис 24/7", new Rect(24f, 82f, 400f, 28f), 20);
        if (UiKit.Button("Обед — 100 руб.", new Rect(24f, 126f, 220f, 38f)))
        {
            Buy("Обед", 100f);
        }
        if (UiKit.Button("Заметка — 50 руб.", new Rect(260f, 126f, 220f, 38f)))
        {
            Buy("Заметка", 50f);
        }
        UiKit.Label("Покупки списываются с общего баланса.", new Rect(24f, 190f, 440f, 28f), 16);
    }

    private void DrawShowroom()
    {
        UiKit.Label("Автосалон AvtoDyadya — покупка машины", new Rect(24f, 82f, 450f, 28f), 20);
        if (UiKit.Button("Седан — 500 руб.", new Rect(24f, 122f, 230f, 38f)))
        {
            PurchaseCar(CarStyle.Sedan, 500f);
        }
        if (UiKit.Button("Спорткар — 900 руб.", new Rect(270f, 122f, 230f, 38f)))
        {
            PurchaseCar(CarStyle.Sport, 900f);
        }
        if (UiKit.Button("Внедорожник — 1100 руб.", new Rect(24f, 174f, 230f, 38f)))
        {
            PurchaseCar(CarStyle.Suv, 1100f);
        }
        if (UiKit.Button("Автобус — 1800 руб.", new Rect(270f, 174f, 230f, 38f)))
        {
            PurchaseCar(CarStyle.Bus, 1800f);
        }
        UiKit.Label("Купленная машина появится рядом. Подойдите и нажмите E.", new Rect(24f, 238f, 480f, 50f), 16);
        UiKit.Label("Выставочные машины доступны для осмотра; покупка — через каталог.", new Rect(24f, 296f, 480f, 28f), 16, Color.yellow);
    }

    private void PurchaseCar(CarStyle style, float price)
    {
        if (Game.I.World == null)
        {
            return;
        }
        Game.I.World.BuyCar(style, price);
    }

    private void DrawTuning()
    {
        UiKit.Label("Тюнинг текущей машины", new Rect(24f, 82f, 400f, 28f), 20);
        if (UiKit.Button("Двигатель — 300 руб.", new Rect(24f, 126f, 240f, 38f)))
        {
            if (Buy("Двигатель", 300f))
            {
                Tune(2f, 20f, 0f);
            }
        }
        if (UiKit.Button("Тормоза — 250 руб.", new Rect(280f, 126f, 240f, 38f)))
        {
            if (Buy("Тормоза", 250f))
            {
                Tune(0f, 0f, 4f);
            }
        }
        UiKit.Label("Shift — дрифт, Space — тормоз.", new Rect(24f, 190f, 440f, 28f), 16);
    }

    private void DrawFsb()
    {
        UiKit.Label("ФСБ и протокол", new Rect(24f, 82f, 400f, 28f), 20);
        if (UiKit.Button("Вызвать патруль", new Rect(24f, 126f, 220f, 38f)) && Game.I.Fsb != null)
        {
            Game.I.Fsb.StartChase();
        }
        if (UiKit.Button("Остановить машину (R)", new Rect(260f, 126f, 240f, 38f)) && Game.I.Fsb != null)
        {
            Notify.Show("Подъедите к патрулю, сбросьте скорость и нажмите R.");
            if (Game.I.Fsb != null)
            {
                Game.I.Fsb.TryStopVehicle();
            }
        }
        if (Game.I.Fsb != null)
        {
            UiKit.Label("Состояние: " + Game.I.Fsb.State, new Rect(24f, 188f, 440f, 28f), 17);
        }
    }

    private void DrawNotes()
    {
        UiKit.Label("Управление", new Rect(24f, 82f, 400f, 28f), 20);
        UiKit.Label("WASD — ходьба, Shift — бег\nE — действие / остановка / дверь\nQ — выйти из машины, R — протокол ФСБ\nF12 — телефон, ЛКМ — удар, RMB — камера\nSpace — тормоз, Shift — дрифт",
            new Rect(24f, 122f, 480f, 150f), 17);
        UiKit.Label("Вор по E даёт подсказки по ФСБ.", new Rect(24f, 290f, 440f, 28f), 16, Color.yellow);
    }

    private bool Buy(string item, float price)
    {
        if (Game.I == null || !Game.I.Spend(price))
        {
            return false;
        }
        Notify.Show(item + " куплен. Списано " + price + " руб.");
        return true;
    }

    private void Tune(float acceleration, float speed, float brakes)
    {
        if (Game.I.Player == null || Game.I.Player.CurrentVehicle == null)
        {
            Notify.Show("Сначала сядьте в машину.");
            return;
        }
        CarProfile profile = Game.I.Player.CurrentVehicle.Profile;
        profile.Acceleration += acceleration;
        profile.MaxSpeedKph += speed;
        profile.BrakeForce += brakes;
        Notify.Show("Тюнинг применён к текущей машине.");
    }
}
