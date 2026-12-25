using UnityEngine;

/// <summary>Immediate-mode HUD using only Unity's built-in GUI and Arial.</summary>
public sealed class Hud : MonoBehaviour
{
    private string message;
    private float messageTime;
    private Texture2D dot;
    private Texture2D playerDot;

    private void Awake()
    {
        dot = Tex.Solid(Color.yellow, 8);
        playerDot = Tex.Solid(Color.cyan, 8);
    }

    private void OnEnable()
    {
        Notify.Message += OnMessage;
    }

    private void OnDisable()
    {
        Notify.Message -= OnMessage;
    }

    private void OnMessage(string text)
    {
        message = text;
        messageTime = 5f;
    }

    private void Update()
    {
        messageTime = Mathf.Max(0f, messageTime - Time.deltaTime);
    }

    private void OnGUI()
    {
        if (Game.I == null)
        {
            return;
        }
        GUI.skin.font = Art.Font;
        UiKit.Panel(new Rect(12f, 12f, 260f, 76f));
        UiKit.Label("HP: " + Mathf.RoundToInt(Game.I.HP), new Rect(24f, 20f, 110f, 26f), 20, Color.green);
        UiKit.Label("Деньги: " + Mathf.RoundToInt(Game.I.Money) + " руб.", new Rect(24f, 50f, 230f, 26f), 18, Color.yellow);

        PlayerController player = Game.I.Player;
        if (player != null && player.CurrentVehicle != null)
        {
            UiKit.Panel(new Rect(Screen.width - 220f, 12f, 208f, 48f));
            UiKit.Label("Скорость: " + Mathf.RoundToInt(player.CurrentVehicle.SpeedKph) + " км/ч",
                new Rect(Screen.width - 208f, 22f, 185f, 28f), 18, Color.white);
        }

        if (Game.I.Jobs != null && Game.I.Jobs.CurrentJob != JobType.None)
        {
            UiKit.Panel(new Rect(12f, 96f, 390f, 60f));
            UiKit.Label("ЗАКАЗ: " + Game.I.Jobs.GetObjective(), new Rect(24f, 106f, 360f, 48f), 16, Color.yellow);
        }
        if (Game.I.Fsb != null && Game.I.Fsb.WantedLevel > 0)
        {
            UiKit.Label("ФСБ: уровень розыска " + Game.I.Fsb.WantedLevel + "   " + Game.I.Fsb.State,
                new Rect(12f, 154f, 390f, 28f), 16, Color.red);
        }
        if (player != null && player.FocusedInteract != null)
        {
            UiKit.Panel(new Rect(Screen.width * 0.5f - 220f, Screen.height - 116f, 440f, 34f));
            UiKit.Label(player.FocusedInteract.Prompt, new Rect(Screen.width * 0.5f - 208f, Screen.height - 108f, 416f, 24f), 17, Color.white);
        }
        DrawMinimap(player);
        if (messageTime > 0f && !string.IsNullOrEmpty(message))
        {
            UiKit.Panel(new Rect(Screen.width * 0.5f - 300f, Screen.height - 74f, 600f, 52f));
            UiKit.Label(message, new Rect(Screen.width * 0.5f - 288f, Screen.height - 64f, 576f, 34f), 18, Color.white);
        }
        UiKit.Label("WASD — движение   E — действие   Q — выйти из авто   R — протокол ФСБ   F12 — телефон   RMB — камера",
            new Rect(12f, Screen.height - 30f, 980f, 24f), 15, Color.white);
    }

    private void DrawMinimap(PlayerController player)
    {
        if (player == null)
        {
            return;
        }
        Rect map = new Rect(Screen.width - 178f, Screen.height - 178f, 166f, 166f);
        UiKit.Panel(map);
        Vector2 center = new Vector2(map.center.x, map.center.y);
        if (Game.I.World != null)
        {
            foreach (CarControl car in Game.I.World.Cars)
            {
                if (car == null)
                {
                    continue;
                }
                Vector2 point = MapPoint(center, player.transform.position, car.transform.position);
                GUI.DrawTexture(new Rect(point.x - 3f, point.y - 3f, 6f, 6f), dot);
            }
        }
        GUI.DrawTexture(new Rect(center.x - 4f, center.y - 4f, 8f, 8f), playerDot);
        UiKit.Label("мини-карта", new Rect(map.x + 8f, map.y + 5f, 120f, 20f), 13, Color.white);
    }

    private static Vector2 MapPoint(Vector2 center, Vector3 player, Vector3 target)
    {
        Vector3 delta = target - player;
        return center + new Vector2(delta.x, delta.z) * 1.4f;
    }
}
