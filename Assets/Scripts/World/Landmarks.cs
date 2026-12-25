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
        Props.CreateLamp(parent, new Vector3(4f, 0f, 25f));
        Props.CreateLamp(parent, new Vector3(-4f, 0f, 35f));
        Props.CreateLamp(parent, new Vector3(4f, 0f, -35f));
        CreateStation(parent);
        CreateStopFurniture(parent);
    }

    private static void CreateStation(Transform parent)
    {
        Material metal = LocationMaterials.Metal();
        Material wood = LocationMaterials.Surface("wood", Color.white, 2f, 2f);
        MeshLib.Box("Station_canopy", new Vector3(12f, 0.18f, 5f), new Vector3(0f, 3.25f, -17f), metal, parent);
        MeshLib.Box("Station_canopy_trim", new Vector3(12.2f, 0.12f, 0.16f), new Vector3(0f, 3.12f, -19.45f), wood, parent);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                MeshLib.Cylinder("Station_column_" + x + "_" + z, 0.09f, 3.15f,
                    new Vector3(x * 5.5f, 1.575f, -17f + z * 2f), metal, parent);
            }
        }
        LocationProps.Spawn(parent, "Props/bench", new Vector3(-6.7f, 0f, -17f), 90f, Vector3.one, true);
        LocationProps.Spawn(parent, "Props/bench", new Vector3(6.7f, 0f, -17f), -90f, Vector3.one, true);
        LocationProps.Spawn(parent, "Props/crate", new Vector3(-8f, 0f, -21f), 20f, Vector3.one, true);
        LocationProps.Spawn(parent, "Props/crate", new Vector3(8f, 0f, -21f), -15f, Vector3.one, true);
        LocationProps.Spawn(parent, "Props/plant", new Vector3(-8f, 0f, -13f), 0f, Vector3.one, true);
        LocationProps.Spawn(parent, "Props/plant", new Vector3(8f, 0f, -13f), 0f, Vector3.one, true);
        Art.Label("АТАГИНСКИЙ ВОКЗАЛ", parent, new Vector3(0f, 2.75f, -19.56f), 36, Color.yellow);
        Art.Label("ПРИБЫТИЕ · ОТПРАВЛЕНИЕ", parent, new Vector3(0f, 2.35f, -19.55f), 20, Color.white);
        GameObject stationBulb = LocationProps.Spawn(parent, "Props/bulb", new Vector3(0f, 3.05f, -17f), 0f, new Vector3(1.2f, 1.2f, 1.2f), false);
        if (stationBulb != null)
        {
            stationBulb.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
        }
    }

    private static void CreateStopFurniture(Transform parent)
    {
        CreateStopCanopy(parent, "Bus", new Vector3(-6.5f, 0f, -5f));
        CreateStopCanopy(parent, "Taxi", new Vector3(6.5f, 0f, 5f));
        LocationProps.Spawn(parent, "Props/bench", new Vector3(-6.7f, 0f, -5f), 90f, Vector3.one, true);
        LocationProps.Spawn(parent, "Props/bench", new Vector3(6.7f, 0f, 5f), -90f, Vector3.one, true);
        LocationProps.Spawn(parent, "Props/plant", new Vector3(-8f, 0f, -7.5f), 0f, Vector3.one, true);
        LocationProps.Spawn(parent, "Props/plant", new Vector3(8f, 0f, 7.5f), 0f, Vector3.one, true);
    }

    private static void CreateStopCanopy(Transform parent, string name, Vector3 center)
    {
        MeshLib.Box(name + "_canopy", new Vector3(3.2f, 0.14f, 3.2f),
            center + new Vector3(0f, 2.8f, 0f), LocationMaterials.Metal(), parent);
        MeshLib.Cylinder(name + "_column", 0.07f, 2.75f,
            center + new Vector3(center.x < 0f ? -1.35f : 1.35f, 1.375f, 0f), LocationMaterials.Metal(), parent);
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
