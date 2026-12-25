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
        Material concrete = LocationMaterials.Concrete();
        Material floor = LocationMaterials.Floor();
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
        Transform bench = new GameObject("Cell_bench").transform;
        bench.SetParent(Root, false);
        bench.localPosition = new Vector3(0f, 0f, 1.8f);
        StraxMaterialLibrary.SpawnModel("Props/bench", bench);
        AddBoundsCollider(bench);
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

    private static void AddBoundsCollider(Transform root)
    {
        bool found = false;
        Bounds bounds = new Bounds(root.position, Vector3.zero);
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }
        if (!found)
        {
            return;
        }
        BoxCollider collider = root.gameObject.AddComponent<BoxCollider>();
        collider.center = root.InverseTransformPoint(bounds.center);
        collider.size = bounds.size;
    }
}
