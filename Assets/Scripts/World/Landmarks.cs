using UnityEngine;

public static class Landmarks
{
    public static void Build(Transform parent)
    {
        // These are the realistic external building modules, not cube
        // fallbacks.  The apartment and the two service interiors are built
        // separately by WorldBuilder.
        Props.CreateBuilding(parent, "building1", new Vector3(-15f, 0f, -10f), 13f);
        Props.CreateBuilding(parent, "building2", new Vector3(15f, 0f, -14f), 12f);
        Props.CreateBuilding(parent, "building3", new Vector3(-15f, 0f, 15f), 11f);

        CreatePoint(parent, "Атагинский вокзал", new Vector3(0f, 0f, -17f), delegate
        {
            if (Game.I != null && Game.I.Jobs != null)
            {
                Game.I.Jobs.StationInteraction();
            }
        });
        CreatePoint(parent, "Автосалон AvtoDyadya", new Vector3(18f, 0f, 20f), delegate
        {
            if (Game.I != null && Game.I.Phone != null)
            {
                Game.I.Phone.OpenShowroom();
            }
        });
        CreatePoint(parent, "КПЗ", new Vector3(-15f, 0f, 35f), delegate
        {
            Notify.Show(Game.I != null && Game.I.Jail != null && Game.I.Jail.IsJailed
                ? "Вы находитесь в КПЗ. Дождитесь окончания срока."
                : "КПЗ. Сюда отправляют после протокола ФСБ.");
        });
        GameObject busStop = Props.CreateStop(parent, new Vector3(-5f, 0f, -5f), "Автобус №7");
        AddStopInteraction(busStop, JobType.Bus7);
        GameObject taxiStop = Props.CreateStop(parent, new Vector3(5f, 0f, 5f), "Такси");
        AddStopInteraction(taxiStop, JobType.Taxi);
        Props.CreateLamp(parent, new Vector3(-4f, 0f, 10f));
        Props.CreateLamp(parent, new Vector3(4f, 0f, -10f));
        Props.CreateLamp(parent, new Vector3(-4f, 0f, -20f));
    }

    private static void AddStopInteraction(GameObject stop, JobType type)
    {
        if (stop == null)
        {
            return;
        }
        Interact interact = stop.AddComponent<Interact>();
        interact.Prompt = type == JobType.Taxi ? "E — остановка такси" : "E — остановка автобуса №7";
        interact.Radius = 3.5f;
        interact.Interacted += delegate(PlayerController player)
        {
            if (Game.I != null && Game.I.Jobs != null)
            {
                Game.I.Jobs.StopInteraction(type, player);
            }
        };
    }

    private static void CreatePoint(Transform parent, string title, Vector3 position, System.Action action)
    {
        var point = new GameObject(title);
        point.transform.SetParent(parent, false);
        point.transform.position = position;
        Marker marker = point.AddComponent<Marker>();
        marker.Text = title;
        marker.Radius = 2.5f;
        Interact interact = point.AddComponent<Interact>();
        interact.Prompt = title;
        interact.Radius = 3f;
        interact.Interacted += delegate { action(); };
    }
}
