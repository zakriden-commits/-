using UnityEngine;

/// <summary>A physical car display lot with a counter, lights and enterable cars.</summary>
public sealed class Showroom : MonoBehaviour
{
    public Transform Root { get; private set; }
    public Vector3 CounterPosition { get; private set; }

    public static Showroom Create(Transform parent, Vector3 center, WorldBuilder world)
    {
        var obj = new GameObject("AvtoDyadya_Showroom");
        obj.transform.SetParent(parent, false);
        obj.transform.position = center;
        Showroom showroom = obj.AddComponent<Showroom>();
        showroom.Build(world);
        return showroom;
    }

    private void Build(WorldBuilder world)
    {
        Root = transform;
        Material floor = LocationMaterials.Floor();
        Material metal = LocationMaterials.Metal();
        Material glass = LocationMaterials.Glass();
        Material wall = LocationMaterials.Concrete();

        MeshLib.Box("Showroom_floor", new Vector3(20f, 0.16f, 18f), new Vector3(0f, -0.08f, 0f), floor, Root, true);
        MeshLib.Box("Showroom_back_wall", new Vector3(20f, 4.2f, 0.25f), new Vector3(0f, 2.1f, 8.8f), wall, Root, true);
        MeshLib.Box("Showroom_left_wall", new Vector3(0.25f, 4.2f, 18f), new Vector3(-9.8f, 2.1f, 0f), wall, Root, true);
        MeshLib.Box("Showroom_right_wall", new Vector3(0.25f, 4.2f, 18f), new Vector3(9.8f, 2.1f, 0f), wall, Root, true);
        MeshLib.Box("Showroom_canopy", new Vector3(20f, 0.22f, 18f), new Vector3(0f, 4.25f, 0f), metal, Root);
        for (int i = -1; i <= 1; i++)
        {
            MeshLib.Cylinder("Showroom_column_" + i, 0.16f, 4.2f, new Vector3(i * 8.5f, 2.1f, -8.4f), metal, Root);
            MeshLib.Box("Showroom_glass_" + i, new Vector3(7.8f, 3.4f, 0.06f), new Vector3(i * 6.2f, 1.8f, -8.55f), glass, Root);
        }
        Art.Label("AVTO DYADYA", Root, new Vector3(0f, 3.55f, -8.68f), 64, Color.yellow);
        Art.Label("АВТОСАЛОН · ТЕСТ-ДРАЙВ · ПОКУПКА", Root, new Vector3(0f, 3.05f, -8.67f), 24, Color.white);

        Transform counter = new GameObject("Sales_counter").transform;
        counter.SetParent(Root, false);
        counter.localPosition = new Vector3(-6.8f, 0f, 5.8f);
        StraxMaterialLibrary.SpawnModel("Props/counter", counter);
        Transform chair = new GameObject("Sales_chair").transform;
        chair.SetParent(counter, false);
        chair.localPosition = new Vector3(1.2f, 0f, 0f);
        StraxMaterialLibrary.SpawnModel("Props/chair", chair);
        CounterPosition = Root.position + counter.localPosition;
        AddCounterInteraction(counter);

        Transform lamp = new GameObject("Showroom_lamp").transform;
        lamp.SetParent(Root, false);
        lamp.localPosition = new Vector3(0f, 1.9f, 0f);
        StraxMaterialLibrary.SpawnModel("Props/lamp", lamp);
        Light light = lamp.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.86f, 0.65f);
        light.intensity = 1.5f;
        light.range = 18f;
        light.shadows = LightShadows.None;

        CarStyle[] styles = { CarStyle.Sedan, CarStyle.Hatch, CarStyle.Sport, CarStyle.Suv, CarStyle.Pickup, CarStyle.Van };
        Vector3[] positions =
        {
            new Vector3(-5.5f, 0.08f, -3.5f), new Vector3(0f, 0.08f, -3.5f), new Vector3(5.5f, 0.08f, -3.5f),
            new Vector3(-5.5f, 0.08f, 2.5f), new Vector3(0f, 0.08f, 2.5f), new Vector3(5.5f, 0.08f, 2.5f)
        };
        for (int i = 0; i < styles.Length; i++)
        {
            MeshLib.Box("Display_platform_" + i, new Vector3(4.8f, 0.06f, 6.2f),
                new Vector3(positions[i].x, 0.03f, positions[i].z), metal, Root);
            CarControl car = world.SpawnCar(styles[i], Root.position + positions[i]);
            if (car != null)
            {
                car.transform.rotation = Quaternion.Euler(0f, i % 2 == 0 ? 0f : 180f, 0f);
                car.SetDisplayOnly(true);
            }
        }

        // A salesperson makes the location a place to visit rather than a menu.
        var seller = new GameObject("Salesperson");
        seller.transform.SetParent(Root, false);
        seller.transform.localPosition = new Vector3(-6.8f, 0.05f, 4.5f);
        Humanoid humanoid = seller.AddComponent<Humanoid>();
        humanoid.Variant = HumanoidVariant.TaxiDriver;
        humanoid.Build();
    }

    private void AddCounterInteraction(Transform counter)
    {
        Interact interact = counter.gameObject.AddComponent<Interact>();
        interact.Prompt = "E — каталог автосалона";
        interact.Radius = 3.2f;
        interact.Interacted += delegate
        {
            if (Game.I != null && Game.I.Phone != null)
            {
                Game.I.Phone.OpenShowroom();
            }
        };
    }
}
