using UnityEngine;

public static class Props
{
    public static GameObject CreateBuilding(Transform parent, string key, Vector3 position, float length = 12f)
    {
        // Building FBX files are uniformly scaled by the pipeline to their
        // 3/4/5-floor heights.  Do not distort their footprint by forcing a
        // second, independent Z scale here; length is used by the fallback.
        GameObject model = ModelLibrary.Spawn(key, parent, position, 0f, null, true);
        if (model != null)
        {
            AddBuildingCollider(model);
            return model;
        }

        var root = new GameObject(key + "_fallback");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        Material wall = Art.Solid(new Color(0.42f, 0.45f, 0.48f, 1f));
        Material window = Art.Solid(new Color(0.08f, 0.16f, 0.24f, 1f));
        MeshLib.Box("Facade", new Vector3(length * 0.72f, 12f, length), Vector3.up * 6f, wall, root.transform, true);
        for (int floor = 0; floor < 4; floor++)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                MeshLib.Box("Window", new Vector3(0.08f, 1.25f, 1.5f),
                    new Vector3(side * length * 0.37f, 2f + floor * 2.7f, 0f), window, root.transform);
            }
        }
        MeshLib.Box("Roof", new Vector3(length * 0.78f, 0.35f, length * 1.05f),
            new Vector3(0f, 12.1f, 0f), Art.Solid(new Color(0.25f, 0.25f, 0.25f, 1f)), root.transform);
        return root;
    }

    public static GameObject CreateLamp(Transform parent, Vector3 position)
    {
        var root = new GameObject("Street_lamp");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        MeshLib.Cylinder("Pole", 0.07f, 4.5f, new Vector3(0f, 2.25f, 0f), Art.Solid(new Color(0.25f, 0.25f, 0.25f, 1f)), root.transform);
        MeshLib.Sphere("Lamp", 0.18f, new Vector3(0f, 4.5f, 0f), Art.Solid(Color.yellow), root.transform);
        return root;
    }

    public static GameObject CreateStop(Transform parent, Vector3 position, string title)
    {
        var root = new GameObject("Stop_" + title);
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        MeshLib.Cylinder("Sign_pole", 0.045f, 2.8f, new Vector3(0f, 1.4f, 0f), Art.Solid(Color.gray), root.transform);
        MeshLib.Box("Sign", new Vector3(1.25f, 0.55f, 0.08f), new Vector3(0f, 2.65f, 0f), Art.Solid(Color.yellow), root.transform);
        Art.Label(title, root.transform, new Vector3(0f, 2.65f, 0.06f), 24, Color.black);
        return root;
    }

    private static void AddBuildingCollider(GameObject root)
    {
        if (root.GetComponent<Collider>() != null)
        {
            return;
        }
        bool found = false;
        Bounds bounds = new Bounds(root.transform.position, Vector3.zero);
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
        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.center = root.transform.InverseTransformPoint(bounds.center);
        collider.size = bounds.size;
    }
}
