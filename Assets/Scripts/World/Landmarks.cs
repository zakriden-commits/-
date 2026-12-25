using UnityEngine;

public static class Landmarks
{
    public static void Build(Transform parent)
    {
        Props.CreateBuilding(parent, "building1", new Vector3(-15f, 0f, -10f), 13f);
        Props.CreateBuilding(parent, "building2", new Vector3(15f, 0f, -14f), 12f);
        Props.CreateBuilding(parent, "building3", new Vector3(-15f, 0f, 15f), 11f);

        CreatePoint(parent, "Атагинский вокзал", new Vector3(0f, 0f, -17f), "Добро пожаловать на Атагинский вокзал.");
        CreatePoint(parent, "Автосалон AvtoDyadya", new Vector3(14f, 0f, 25f), "Автосалон AvtoDyadya. F12 → автосалон.");
        CreatePoint(parent, "КПЗ", new Vector3(-15f, 0f, 21f), "КПЗ. При arrest время идёт три минуты.");

        Props.CreateStop(parent, new Vector3(-5f, 0f, -5f), "Автобус №7");
        Props.CreateStop(parent, new Vector3(5f, 0f, 5f), "Такси");
        Props.CreateLamp(parent, new Vector3(-4f, 0f, 10f));
        Props.CreateLamp(parent, new Vector3(4f, 0f, -10f));
        Props.CreateLamp(parent, new Vector3(-4f, 0f, -20f));
    }

    private static void CreatePoint(Transform parent, string title, Vector3 position, string message)
    {
        var point = new GameObject(title);
        point.transform.SetParent(parent, false);
        point.transform.position = position;
        Marker marker = point.AddComponent<Marker>();
        marker.Text = title;
        marker.Radius = 2.5f;
        Interact interact = point.AddComponent<Interact>();
        interact.Prompt = title;
        interact.Radius = 2.5f;
        interact.Interacted += delegate { Notify.Show(message); };
    }
}
