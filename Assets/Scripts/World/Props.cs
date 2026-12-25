using UnityEngine;

public static class Props
{
    public static GameObject CreateBuilding(Transform parent, string key, Vector3 position, float length = 12f)
    {
        // Building FBX files are uniformly scaled by the pipeline to their
        // 3/4/5-floor heights.  Do not distort their footprint with a second,
        // independent scale here.
        GameObject model = ModelLibrary.Spawn(key, parent, position, 0f, null, true);
        if (model != null)
        {
            AddBuildingCollider(model);
            return model;
        }

        // Do not replace a missing authored building with a gray cube.  A
        // missing import is an error the Unity validator must report; the
        // shipped project contains the real FBX modules.
        Debug.LogError("Realistic building model is missing: " + key + ".fbx");
        return null;
    }

    public static GameObject CreateLamp(Transform parent, Vector3 position)
    {
        var root = new GameObject("Street_lamp");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        MeshLib.Cylinder("Pole", 0.07f, 4.5f, new Vector3(0f, 2.25f, 0f), LocationMaterials.Metal(), root.transform);
        GameObject bulb = MeshLib.Sphere("Lamp", 0.18f, new Vector3(0f, 4.5f, 0f), Art.Solid(Color.yellow), root.transform);
        Light light = bulb.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.82f, 0.48f);
        light.intensity = 1.1f;
        light.range = 12f;
        light.shadows = LightShadows.None;
        return root;
    }

    public static GameObject CreateStop(Transform parent, Vector3 position, string title)
    {
        var root = new GameObject("Stop_" + title);
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        MeshLib.Cylinder("Sign_pole", 0.045f, 2.8f, new Vector3(0f, 1.4f, 0f), LocationMaterials.Metal(), root.transform);
        MeshLib.Box("Sign", new Vector3(1.25f, 0.55f, 0.08f), new Vector3(0f, 2.65f, 0f), LocationMaterials.Surface("sign", Color.yellow), root.transform);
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
