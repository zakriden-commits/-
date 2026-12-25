using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loads the FBX assets from Resources/Models and keeps the gameplay-facing
/// spawn contract small.  A missing import is deliberately not an exception:
/// callers can keep their procedural fallback until Ctrl+R has finished.
/// </summary>
public static class ModelLibrary
{
    private static readonly Dictionary<string, GameObject> Prototypes = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> VehicleKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "sedan", "hatch", "sport", "suv", "pickup", "van", "bus", "cyber", "police"
    };

    public static bool Has(string key)
    {
        return !string.IsNullOrWhiteSpace(key) && LoadPrototype(key) != null;
    }

    /// <summary>
    /// Spawns an external model.  targetLength is measured on the model's Z
    /// axis; a non-positive value preserves the source scale.  The returned
    /// root has its origin at the centre of the footprint and, by default, at
    /// ground level.
    /// </summary>
    public static GameObject Spawn(string key, Transform parent, Vector3 localPos,
        float targetLength, Material fallbackPaint = null, bool flattenToGround = true)
    {
        return SpawnInternal(key, parent, localPos, targetLength, 0f, fallbackPaint, flattenToGround);
    }

    /// <summary>Character helper; unlike vehicles, height is the fitting axis.</summary>
    public static GameObject SpawnCharacter(string key, Transform parent, float targetHeight = 1.8f)
    {
        return SpawnInternal(key, parent, Vector3.zero, 0f, targetHeight, null, true);
    }

    private static GameObject SpawnInternal(string key, Transform parent, Vector3 localPos,
        float targetLength, float targetHeight, Material fallbackPaint, bool flattenToGround)
    {
        GameObject prototype = LoadPrototype(key);
        if (prototype == null)
        {
            return null;
        }

        GameObject instance = UnityEngine.Object.Instantiate(prototype);
        instance.name = key + "_external";

        // FBX axis conversion can leave a source model facing -Z.  The wheel
        // names in the CC0 kits provide a reliable front/back test.
        if (VehicleKeys.Contains(key))
        {
            OrientForward(instance.transform);
            StripWheels(instance.transform);
        }

        var root = new GameObject(key + "_root");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPos;
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;
        instance.transform.SetParent(root.transform, false);

        Bounds bounds;
        if (!TryGetLocalBounds(root.transform, out bounds) || bounds.size.sqrMagnitude < 0.000001f)
        {
            DestroyObject(root);
            return null;
        }

        float scale = 1f;
        if (targetLength > 0.001f && bounds.size.z > 0.001f)
        {
            scale = targetLength / bounds.size.z;
        }
        else if (targetHeight > 0.001f && bounds.size.y > 0.001f)
        {
            scale = targetHeight / bounds.size.y;
        }

        if (Mathf.Abs(scale - 1f) > 0.0001f)
        {
            instance.transform.localScale *= scale;
            if (!TryGetLocalBounds(root.transform, out bounds))
            {
                DestroyObject(root);
                return null;
            }
        }

        Vector3 offset = new Vector3(-bounds.center.x, flattenToGround ? -bounds.min.y : 0f, -bounds.center.z);
        instance.transform.localPosition += offset;

        if (fallbackPaint != null)
        {
            ApplyPaint(instance.transform, fallbackPaint);
        }

        return root;
    }

    private static GameObject LoadPrototype(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }
        string normalized = key.Trim().ToLowerInvariant();
        GameObject cached;
        if (Prototypes.TryGetValue(normalized, out cached) && cached != null)
        {
            return cached;
        }

        GameObject loaded = Resources.Load<GameObject>("Models/" + normalized);
        if (loaded != null)
        {
            Prototypes[normalized] = loaded;
        }
        return loaded;
    }

    private static void OrientForward(Transform modelRoot)
    {
        Transform front = null;
        Transform back = null;
        foreach (Transform child in modelRoot.GetComponentsInChildren<Transform>(true))
        {
            string name = child.name;
            bool wheel = name.IndexOf("wheel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("tire", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("tyre", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!wheel)
            {
                continue;
            }
            if (name.IndexOf("front", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                front = child;
            }
            else if (name.IndexOf("back", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     name.IndexOf("rear", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                back = child;
            }
        }

        // Some kits use one group for each axle rather than four wheel nodes.
        if (front == null || back == null)
        {
            return;
        }

        Vector3 frontPos = modelRoot.InverseTransformPoint(front.position);
        Vector3 backPos = modelRoot.InverseTransformPoint(back.position);
        if (frontPos.z < backPos.z)
        {
            modelRoot.Rotate(0f, 180f, 0f, Space.Self);
        }
    }

    private static void StripWheels(Transform modelRoot)
    {
        var remove = new List<Transform>();
        foreach (Transform child in modelRoot.GetComponentsInChildren<Transform>(true))
        {
            if (child == modelRoot)
            {
                continue;
            }
            string name = child.name;
            if (name.IndexOf("wheel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("tire", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("tyre", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                remove.Add(child);
            }
        }

        // Do not destroy a parent and its children twice.
        for (int i = remove.Count - 1; i >= 0; i--)
        {
            Transform item = remove[i];
            if (item == null)
            {
                continue;
            }
            bool ancestorRemoved = false;
            Transform ancestor = item.parent;
            while (ancestor != null)
            {
                if (remove.Contains(ancestor))
                {
                    ancestorRemoved = true;
                    break;
                }
                ancestor = ancestor.parent;
            }
            if (!ancestorRemoved)
            {
                // Destroy is deferred during Play.  Disable immediately so
                // removed FBX wheels cannot remain visible or affect bounds.
                foreach (Renderer renderer in item.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.enabled = false;
                }
                DestroyObject(item.gameObject);
            }
        }
    }

    private static bool TryGetLocalBounds(Transform root, out Bounds result)
    {
        bool found = false;
        result = new Bounds(root.position, Vector3.zero);
        Matrix4x4 toLocal = root.worldToLocalMatrix;
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
            {
                continue;
            }
            Bounds world = renderer.bounds;
            Vector3 center = toLocal.MultiplyPoint3x4(world.center);
            Vector3 extents = new Vector3(
                Mathf.Abs(toLocal.m00) * world.extents.x + Mathf.Abs(toLocal.m01) * world.extents.y + Mathf.Abs(toLocal.m02) * world.extents.z,
                Mathf.Abs(toLocal.m10) * world.extents.x + Mathf.Abs(toLocal.m11) * world.extents.y + Mathf.Abs(toLocal.m12) * world.extents.z,
                Mathf.Abs(toLocal.m20) * world.extents.x + Mathf.Abs(toLocal.m21) * world.extents.y + Mathf.Abs(toLocal.m22) * world.extents.z);
            Bounds piece = new Bounds(center, extents * 2f);
            if (!found)
            {
                result = piece;
                found = true;
            }
            else
            {
                result.Encapsulate(piece);
            }
        }
        return found;
    }

    private static void ApplyPaint(Transform modelRoot, Material paint)
    {
        foreach (Renderer renderer in modelRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null)
            {
                continue;
            }
            string rendererName = renderer.name;
            Material[] materials = renderer.materials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null || !IsPaintSurface(rendererName, material.name))
                {
                    continue;
                }
                Material colored = new Material(paint);
                colored.name = material.name + "_paint";
                materials[i] = colored;
                changed = true;
            }
            if (changed)
            {
                renderer.materials = materials;
            }
        }
    }

    private static bool IsPaintSurface(string rendererName, string materialName)
    {
        string combined = (rendererName + " " + materialName).ToLowerInvariant();
        if (combined.Contains("glass") || combined.Contains("window") || combined.Contains("light") ||
            combined.Contains("tire") || combined.Contains("tyre") || combined.Contains("wheel"))
        {
            return false;
        }
        return combined.Contains("body") || combined.Contains("paint") || combined.Contains("colormap");
    }

    private static void DestroyObject(UnityEngine.Object obj)
    {
        if (obj == null)
        {
            return;
        }
        if (Application.isPlaying)
        {
            UnityEngine.Object.Destroy(obj);
        }
        else
        {
            UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
