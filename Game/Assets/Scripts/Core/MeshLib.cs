using UnityEngine;

/// <summary>Small primitive factory used only for fallbacks and gameplay markers.</summary>
public static class MeshLib
{
    public static GameObject Box(string name, Vector3 size, Vector3 localPos, Material material,
        Transform parent = null, bool addCollider = false)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = size;
        SetMaterial(obj, material);
        RemoveCollider(obj, addCollider);
        return obj;
    }

    public static GameObject Cylinder(string name, float radius, float height, Vector3 localPos,
        Material material, Transform parent = null, int segments = 16)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        // Unity's cylinder is two units high at scale 1 (diameter is one).
        obj.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
        SetMaterial(obj, material);
        RemoveCollider(obj, false);
        return obj;
    }

    public static GameObject Sphere(string name, float radius, Vector3 localPos, Material material, Transform parent = null)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = Vector3.one * (radius * 2f);
        SetMaterial(obj, material);
        RemoveCollider(obj, false);
        return obj;
    }

    public static GameObject Capsule(string name, float radius, float height, Vector3 localPos,
        Material material, Transform parent = null)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        // Unity's capsule is also two units high at scale 1.  Treat height as
        // the requested total height, including its hemispherical caps.
        obj.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
        SetMaterial(obj, material);
        RemoveCollider(obj, false);
        return obj;
    }

    private static void SetMaterial(GameObject obj, Material material)
    {
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null && material != null)
        {
            renderer.sharedMaterial = material;
        }
    }

    private static void RemoveCollider(GameObject obj, bool keep)
    {
        Collider collider = obj.GetComponent<Collider>();
        if (collider == null || keep)
        {
            return;
        }
        if (Application.isPlaying)
        {
            Object.Destroy(collider);
        }
        else
        {
            Object.DestroyImmediate(collider);
        }
    }
}
