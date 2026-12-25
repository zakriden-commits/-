using UnityEngine;

/// <summary>Shared authored-prop placement for the non-house locations.</summary>
public static class LocationProps
{
    public static GameObject Spawn(Transform parent, string key, Vector3 localPosition,
        float yaw, Vector3 scale, bool addCollider)
    {
        GameObject instance = StraxMaterialLibrary.SpawnModel(key, parent);
        if (instance == null)
        {
            return null;
        }
        instance.name = key.Replace('/', '_') + "_instance";
        instance.transform.localPosition = localPosition;
        instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        instance.transform.localScale = scale;
        if (addCollider)
        {
            AddBoundsCollider(instance.transform);
        }
        return instance;
    }

    public static void AddBoundsCollider(Transform root)
    {
        if (root == null || root.GetComponent<Collider>() != null)
        {
            return;
        }
        Bounds bounds;
        if (!TryLocalBounds(root, out bounds) || bounds.size.sqrMagnitude < 0.0001f)
        {
            return;
        }
        BoxCollider collider = root.gameObject.AddComponent<BoxCollider>();
        collider.center = bounds.center;
        collider.size = bounds.size;
    }

    private static bool TryLocalBounds(Transform root, out Bounds result)
    {
        bool found = false;
        result = new Bounds(Vector3.zero, Vector3.zero);
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null || !renderer.enabled)
            {
                continue;
            }
            Bounds world = renderer.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = world.center + Vector3.Scale(world.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 point = root.InverseTransformPoint(corner);
                if (!found)
                {
                    result = new Bounds(point, Vector3.zero);
                    found = true;
                }
                else
                {
                    result.Encapsulate(point);
                }
            }
        }
        return found;
    }
}
