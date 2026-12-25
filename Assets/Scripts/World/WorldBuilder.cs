using System.Collections.Generic;
using UnityEngine;

/// <summary>Builds the playable district and its physical locations at Play.</summary>
public sealed class WorldBuilder : MonoBehaviour
{
    public PlayerController Player { get; private set; }
    public WorldData Data { get; private set; }
    public Transform Root { get; private set; }
    public StraxHouse Home { get; private set; }
    public Showroom Showroom { get; private set; }
    public JailLocation JailLocation { get; private set; }
    public List<CarControl> Cars = new List<CarControl>();
    public List<CarControl> OwnedCars = new List<CarControl>();
    public List<Pedestrian> Pedestrians = new List<Pedestrian>();

    private bool built;

    public void Build(Transform parent)
    {
        if (built)
        {
            return;
        }
        built = true;
        Data = WorldData.CreateDefault();
        var root = new GameObject("Ataginsk_World");
        root.transform.SetParent(parent, false);
        Root = root.transform;

        CreateGround();
        Landmarks.Build(Root);
        Home = StraxHouse.Create(Root, Data.HomePosition, Data.HomeYaw);
        Showroom = Showroom.Create(Root, Data.ShowroomCenter, this);
        JailLocation = JailLocation.Create(Root, Data.JailCenter);
        Player = PlayerController.Create(Root, Data.PlayerSpawn);
        CreateLighting();
        CreatePedestrians();
        CreateTraffic();
    }

    public CarControl SpawnCar(CarStyle style, Vector3 position)
    {
        CarControl car = CarControl.Create(CarProfile.Create(style), Root, position);
        if (car != null)
        {
            Cars.Add(car);
        }
        return car;
    }

    public CarControl BuyCar(CarStyle style, float price)
    {
        if (Game.I == null || !Game.I.Spend(price))
        {
            return null;
        }
        Vector3 position = Player != null
            ? Player.transform.position + Player.transform.forward * 5f + Vector3.up * 0.1f
            : Data.ShowroomCenter + new Vector3(0f, 0.1f, -11f);
        CarControl car = SpawnCar(style, position);
        if (car != null)
        {
            OwnedCars.Add(car);
            Notify.Show("Автомобиль куплен. Подойдите к нему и нажмите E.");
        }
        return car;
    }

    private void CreateLighting()
    {
        var sunObject = new GameObject("District_sun");
        sunObject.transform.SetParent(Root, false);
        sunObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.91f, 0.76f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        RenderSettings.ambientLight = new Color(0.34f, 0.38f, 0.46f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.48f, 0.58f, 0.68f);
        RenderSettings.fogDensity = 0.002f;
        Camera camera = Camera.main;
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.48f, 0.58f, 0.68f);
            camera.farClipPlane = 300f;
        }
    }

    private void CreateGround()
    {
        MeshLib.Box("Ground", new Vector3(180f, 0.2f, 180f), new Vector3(0f, -0.1f, 0f),
            LocationMaterials.Surface("concrete", new Color(0.20f, 0.23f, 0.20f, 1f), 30f, 30f), Root, true);
        MeshLib.Box("Road", new Vector3(10f, 0.025f, 160f), new Vector3(0f, 0.012f, 0f),
            LocationMaterials.Surface("asphalt", new Color(0.075f, 0.08f, 0.09f, 1f), 3f, 40f), Root);
        MeshLib.Box("Sidewalk_left", new Vector3(2f, 0.12f, 160f), new Vector3(-6f, 0.06f, 0f),
            LocationMaterials.Surface("concrete", new Color(0.38f, 0.38f, 0.36f, 1f), 2f, 40f), Root, true);
        MeshLib.Box("Sidewalk_right", new Vector3(2f, 0.12f, 160f), new Vector3(6f, 0.06f, 0f),
            LocationMaterials.Surface("concrete", new Color(0.38f, 0.38f, 0.36f, 1f), 2f, 40f), Root, true);
        Material paint = Art.Solid(Color.white);
        for (int z = -70; z <= 70; z += 8)
        {
            MeshLib.Box("Road_mark_" + z, new Vector3(0.12f, 0.012f, 3.5f), new Vector3(0f, 0.03f, z), paint, Root);
        }
        // A paved connection makes the apartment reachable on foot from the
        // sidewalk instead of leaving it isolated in the grass.
        MeshLib.Box("Home_walkway", new Vector3(20f, 0.04f, 2.2f), new Vector3(-17f, 0.03f, -5.2f),
            LocationMaterials.Surface("concrete", new Color(0.38f, 0.38f, 0.36f, 1f), 8f, 1f), Root);
    }

    private void CreatePedestrians()
    {
        HumanoidVariant[] variants =
        {
            HumanoidVariant.Civilian, HumanoidVariant.TaxiDriver,
            HumanoidVariant.BusDriver, HumanoidVariant.Fsb
        };
        for (int i = 0; i < Data.PedestrianSpawns.Count; i++)
        {
            Pedestrian pedestrian = Pedestrian.Create(variants[i % variants.Length], Root, Data.PedestrianSpawns[i]);
            Pedestrians.Add(pedestrian);
        }
    }

    private void CreateTraffic()
    {
        // A few physical AI cars use the same WheelCollider controller as the
        // player, so traffic and pursuit do not become a separate fake system.
        CarControl taxi = SpawnCar(CarStyle.Sedan, new Vector3(-2.5f, 0.1f, -28f));
        if (taxi != null)
        {
            CarAI ai = taxi.gameObject.AddComponent<CarAI>();
            ai.CruiseSpeed = 32f;
            ai.Waypoints.Add(new Vector3(-2.5f, 0.1f, 65f));
            ai.Waypoints.Add(new Vector3(-2.5f, 0.1f, -65f));
        }
        CarControl bus = SpawnCar(CarStyle.Bus, new Vector3(2.5f, 0.1f, 35f));
        if (bus != null)
        {
            CarAI ai = bus.gameObject.AddComponent<CarAI>();
            ai.CruiseSpeed = 28f;
            ai.Waypoints.Add(new Vector3(2.5f, 0.1f, -65f));
            ai.Waypoints.Add(new Vector3(2.5f, 0.1f, 65f));
        }
    }
}
