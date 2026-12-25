using UnityEngine;

/// <summary>Physical КПЗ set: concrete cell, bars, bench and an interaction point.</summary>
public sealed class JailLocation : MonoBehaviour
{
    public Transform Root { get; private set; }
    public Vector3 CellPosition { get; private set; }
    public Vector3 ExitPosition { get; private set; }

    public static JailLocation Create(Transform parent, Vector3 center)
    {
        var obj = new GameObject("KPZ_Location");
        obj.transform.SetParent(parent, false);
        obj.transform.position = center;
        JailLocation location = obj.AddComponent<JailLocation>();
        location.Build();
        return location;
    }

    private void Build()
    {
        Root = transform;
        Material concrete = LocationMaterials.AuthoredSurface("M_bathwall_D.jpg", new Color(0.72f, 0.75f, 0.76f, 1f), 3f, 3f);
        Material floor = LocationMaterials.AuthoredSurface("M_bathfloor_D.jpg", Color.white, 4f, 4f);
        Material metal = LocationMaterials.Metal();
        MeshLib.Box("Cell_floor", new Vector3(8f, 0.16f, 7f), new Vector3(0f, -0.08f, 0f), floor, Root, true);
        MeshLib.Box("Cell_back", new Vector3(8f, 3.2f, 0.22f), new Vector3(0f, 1.6f, 3.4f), concrete, Root, true);
        MeshLib.Box("Cell_left", new Vector3(0.22f, 3.2f, 7f), new Vector3(-3.9f, 1.6f, 0f), concrete, Root, true);
        MeshLib.Box("Cell_right", new Vector3(0.22f, 3.2f, 7f), new Vector3(3.9f, 1.6f, 0f), concrete, Root, true);
        MeshLib.Box("Cell_ceiling", new Vector3(8f, 0.18f, 7f), new Vector3(0f, 3.2f, 0f), concrete, Root);
        for (int i = -3; i <= 3; i++)
        {
            MeshLib.Cylinder("Cell_bar_" + i, 0.045f, 3.1f, new Vector3(i * 1.05f, 1.55f, -3.35f), metal, Root);
        }
        MeshLib.Box("Cell_bar_top", new Vector3(7.5f, 0.09f, 0.09f), new Vector3(0f, 3.05f, -3.35f), metal, Root);
        MeshLib.Box("Cell_bar_bottom", new Vector3(7.5f, 0.09f, 0.09f), new Vector3(0f, 0.15f, -3.35f), metal, Root);
        var frontCollision = new GameObject("Cell_front_collision");
        frontCollision.transform.SetParent(Root, false);
        frontCollision.transform.localPosition = new Vector3(0f, 1.6f, -3.35f);
        BoxCollider frontCollider = frontCollision.AddComponent<BoxCollider>();
        frontCollider.size = new Vector3(8f, 3.2f, 0.16f);
        // Furnish the cell with the same authored props used by the apartment.
        // The props are physical set dressing, not empty-room placeholders.
        SpawnProp("Props/darkbench", new Vector3(0f, 0f, 2.65f), 180f, Vector3.one, true);
        SpawnProp("Props/blanket", new Vector3(0f, 0.55f, 2.65f), 180f, new Vector3(0.95f, 1f, 0.95f), false);
        SpawnProp("Props/pillow", new Vector3(-0.65f, 0.5f, 2.65f), 180f, new Vector3(0.9f, 0.9f, 0.9f), false);
        SpawnProp("Props/toilet", new Vector3(3f, 0f, 2.45f), 180f, Vector3.one, true);
        SpawnProp("Props/sink", new Vector3(-3.1f, 0f, 2.65f), 180f, Vector3.one, true);
        SpawnProp("Props/table", new Vector3(-2.4f, 0f, -1.4f), 0f, new Vector3(0.65f, 0.78f, 0.65f), true);
        SpawnProp("Props/chair", new Vector3(-2.4f, 0f, -0.65f), 0f, new Vector3(0.7f, 0.7f, 0.7f), true);
        SpawnProp("Props/bowl", new Vector3(-2.4f, 0.75f, -1.4f), 0f, new Vector3(0.9f, 0.9f, 0.9f), false);
        SpawnProp("Props/spoon", new Vector3(-2.15f, 0.75f, -1.3f), 40f, new Vector3(0.9f, 0.9f, 0.9f), false);
        SpawnProp("Props/board", new Vector3(0f, 1.65f, 3.25f), 0f, Vector3.one, false);
        SpawnProp("Props/clock", new Vector3(-2.8f, 1.8f, 3.25f), 0f, Vector3.one, false);
        GameObject bulb = SpawnProp("Props/bulb", new Vector3(0f, 2.9f, 0f), 0f, new Vector3(1.2f, 1.2f, 1.2f), false);
        if (bulb != null)
        {
            bulb.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
        }
        CellPosition = Root.position + new Vector3(0f, 0.1f, 0.8f);
        ExitPosition = Root.position + new Vector3(0f, 0.1f, -5.2f);

        var door = new GameObject("Cell_door_interaction");
        door.transform.SetParent(Root, false);
        door.transform.localPosition = new Vector3(0f, 1f, -3.35f);
        Interact interact = door.AddComponent<Interact>();
        interact.Prompt = "E — КПЗ / статус";
        interact.Radius = 5f;
        interact.Interacted += delegate
        {
            if (Game.I != null && Game.I.Jail != null)
            {
                Notify.Show(Game.I.Jail.IsJailed
                    ? "Вы в КПЗ. Остаток срока: " + Mathf.CeilToInt(Game.I.Jail.RemainingSeconds) + " с."
                    : "КПЗ. Здесь содержат нарушителей после протокола ФСБ.");
            }
        };
        Art.Label("КПЗ", Root, new Vector3(0f, 2.7f, -3.48f), 48, Color.white);
        Light light = new GameObject("Cell_light").AddComponent<Light>();
        light.transform.SetParent(Root, false);
        light.transform.localPosition = new Vector3(0f, 2.8f, 0f);
        light.type = LightType.Point;
        light.color = new Color(0.75f, 0.82f, 1f);
        light.intensity = 1.1f;
        light.range = 8f;
        light.shadows = LightShadows.None;
    }

    private GameObject SpawnProp(string key, Vector3 localPosition, float yaw, Vector3 scale, bool addCollider)
    {
        return LocationProps.Spawn(Root, key, localPosition, yaw, scale, addCollider);
    }
}
