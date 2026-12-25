using System.Collections.Generic;
using UnityEngine;

/// <summary>Builds the playable district entirely in code at Play.</summary>
public sealed class WorldBuilder : MonoBehaviour
{
    public PlayerController Player { get; private set; }
    public WorldData Data { get; private set; }
    public Transform Root { get; private set; }
    public List<CarControl> Cars = new List<CarControl>();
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
        CreateShowroom();
        Player = PlayerController.Create(Root, Data.PlayerSpawn);
        CreatePedestrians();
    }

    public CarControl SpawnCar(CarStyle style, Vector3 position)
    {
        CarControl car = CarControl.Create(CarProfile.Create(style), Root, position);
        Cars.Add(car);
        return car;
    }

    private void CreateGround()
    {
        MeshLib.Box("Ground", new Vector3(180f, 0.2f, 180f), new Vector3(0f, -0.1f, 0f),
            Art.Solid(new Color(0.20f, 0.23f, 0.20f, 1f)), Root, true);
        MeshLib.Box("Road", new Vector3(10f, 0.025f, 160f), new Vector3(0f, 0.012f, 0f),
            Art.Solid(new Color(0.075f, 0.08f, 0.09f, 1f)), Root);
        MeshLib.Box("Sidewalk_left", new Vector3(2f, 0.12f, 160f), new Vector3(-6f, 0.06f, 0f),
            Art.Solid(new Color(0.38f, 0.38f, 0.36f, 1f)), Root);
        MeshLib.Box("Sidewalk_right", new Vector3(2f, 0.12f, 160f), new Vector3(6f, 0.06f, 0f),
            Art.Solid(new Color(0.38f, 0.38f, 0.36f, 1f)), Root);
    }

    private void CreateShowroom()
    {
        CarStyle[] styles =
        {
            CarStyle.Sedan, CarStyle.Hatch, CarStyle.Sport, CarStyle.Suv, CarStyle.Pickup,
            CarStyle.Van, CarStyle.Bus, CarStyle.Cyber, CarStyle.Police, CarStyle.Sedan
        };
        for (int i = 0; i < styles.Length; i++)
        {
            // The longest FBX body is the 10.5 m bus.  Keep rows farther
            // apart than that instead of letting showroom rigidbodies overlap.
            float x = Data.ShowroomCenter.x - 3f + (i % 2) * 6f;
            float z = Data.ShowroomCenter.z + (i / 2) * 13f;
            SpawnCar(styles[i], new Vector3(x, 0.08f, z));
        }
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
}
