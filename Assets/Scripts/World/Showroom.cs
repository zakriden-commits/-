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
        Material floor = LocationMaterials.AuthoredSurface("M_floor_D.jpg", Color.white, 5f, 5f);
        Material metal = LocationMaterials.Metal();
        Material glass = LocationMaterials.Glass();
        Material wall = LocationMaterials.AuthoredSurface("M_wall_D.jpg", new Color(0.82f, 0.84f, 0.86f, 1f), 4f, 4f);
        Material ceiling = LocationMaterials.AuthoredSurface("M_ceiling_D.png", Color.white, 5f, 5f);

        MeshLib.Box("Showroom_floor", new Vector3(20f, 0.16f, 18f), new Vector3(0f, -0.08f, 0f), floor, Root, true);
        MeshLib.Box("Showroom_back_wall", new Vector3(20f, 4.2f, 0.25f), new Vector3(0f, 2.1f, 8.8f), wall, Root, true);
        MeshLib.Box("Showroom_left_wall", new Vector3(0.25f, 4.2f, 18f), new Vector3(-9.8f, 2.1f, 0f), wall, Root, true);
        MeshLib.Box("Showroom_right_wall", new Vector3(0.25f, 4.2f, 18f), new Vector3(9.8f, 2.1f, 0f), wall, Root, true);
        MeshLib.Box("Showroom_canopy", new Vector3(20f, 0.22f, 18f), new Vector3(0f, 4.25f, 0f), metal, Root);
        MeshLib.Box("Showroom_ceiling", new Vector3(19.5f, 0.08f, 17.5f), new Vector3(0f, 4.1f, 0f), ceiling, Root);
        for (int i = -1; i <= 1; i++)
        {
            MeshLib.Cylinder("Showroom_column_" + i, 0.16f, 4.2f, new Vector3(i * 8.5f, 2.1f, -8.4f), metal, Root);
            MeshLib.Box("Showroom_glass_" + i, new Vector3(7.8f, 3.4f, 0.06f), new Vector3(i * 6.2f, 1.8f, -8.55f), glass, Root);
        }
        Art.Label("АВТОСАЛОН «АВТОДЯДЯ»", Root, new Vector3(0f, 3.55f, -8.68f), 64, Color.yellow);
        Art.Label("ОСМОТР · КАТАЛОГ · ПОКУПКА", Root, new Vector3(0f, 3.05f, -8.67f), 24, Color.white);
        Art.Label("ЗАЛ ВЫСТАВКИ", Root, new Vector3(0f, 2.55f, -8.66f), 20, Color.white);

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
        lamp.localPosition = new Vector3(0f, 3.85f, 0f);
        GameObject bulb = StraxMaterialLibrary.SpawnModel("Props/bulb", lamp);
        if (bulb != null)
        {
            bulb.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
        }
        Light light = lamp.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.86f, 0.65f);
        light.intensity = 1.5f;
        light.range = 18f;
        light.shadows = LightShadows.None;
        AddShowroomLight(new Vector3(-5f, 3.45f, 1.5f), 0.85f);
        AddShowroomLight(new Vector3(5f, 3.45f, 1.5f), 0.85f);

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

        // Authored furniture fills the showroom without blocking the display cars.
        LocationProps.Spawn(Root, "Props/sofa", new Vector3(7.5f, 0f, 6.8f), -90f, new Vector3(0.78f, 0.78f, 0.78f), true);
        LocationProps.Spawn(Root, "Props/table", new Vector3(3.5f, 0f, 7f), 0f, new Vector3(0.55f, 0.78f, 0.65f), true);
        LocationProps.Spawn(Root, "Props/chair", new Vector3(3.5f, 0f, 5.9f), 180f, new Vector3(0.7f, 0.7f, 0.7f), true);
        LocationProps.Spawn(Root, "Props/book", new Vector3(3.5f, 0.75f, 7f), 25f, Vector3.one, false);
        LocationProps.Spawn(Root, "Props/bookcase", new Vector3(-9.25f, 0f, 3.5f), 90f, Vector3.one, true);
        LocationProps.Spawn(Root, "Props/shelves", new Vector3(-9.25f, 0f, -1.5f), 90f, Vector3.one, true);
        LocationProps.Spawn(Root, "Props/wallshelf", new Vector3(0f, 1.4f, 8.55f), 180f, Vector3.one, false);
        LocationProps.Spawn(Root, "Props/radio", new Vector3(0f, 1.457f, 8.5f), 180f, new Vector3(0.62f, 0.62f, 0.62f), false);
        LocationProps.Spawn(Root, "Props/picture", new Vector3(-3f, 1.6f, 8.55f), 180f, new Vector3(0.75f, 0.75f, 0.75f), false);
        LocationProps.Spawn(Root, "Props/poster1", new Vector3(3f, 1.5f, 8.55f), 180f, new Vector3(1.15f, 1.15f, 1.15f), false);
        LocationProps.Spawn(Root, "Props/clock", new Vector3(0f, 2.3f, 8.55f), 180f, Vector3.one, false);
        LocationProps.Spawn(Root, "Props/plant", new Vector3(-3f, 0f, 7.6f), 0f, Vector3.one, true);
        LocationProps.Spawn(Root, "Props/plant", new Vector3(-9f, 0f, -6.8f), 0f, Vector3.one, true);
        LocationProps.Spawn(Root, "Props/plant", new Vector3(9f, 0f, -6.8f), 0f, Vector3.one, true);

        // A salesperson makes the location a place to visit rather than a menu.
        var seller = new GameObject("Salesperson");
        seller.transform.SetParent(Root, false);
        seller.transform.localPosition = new Vector3(-6.8f, 0.05f, 4.5f);
        Humanoid humanoid = seller.AddComponent<Humanoid>();
        humanoid.Variant = HumanoidVariant.TaxiDriver;
        humanoid.Build();
    }

    private void AddShowroomLight(Vector3 localPosition, float intensity)
    {
        var lightObject = new GameObject("Showroom_fill_light");
        lightObject.transform.SetParent(Root, false);
        lightObject.transform.localPosition = localPosition;
        Light fill = lightObject.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.color = new Color(1f, 0.91f, 0.76f);
        fill.intensity = intensity;
        fill.range = 12f;
        fill.shadows = LightShadows.None;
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
