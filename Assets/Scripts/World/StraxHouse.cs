using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[Serializable]
public sealed class StraxLayoutItem
{
    public string name;
    public string model;
    public string parent;
    public float[] pos;
    public float[] scale;
    public float yaw;
    public float pitch;
    public bool collider;
}

[Serializable]
public sealed class StraxLayout
{
    public StraxLayoutItem[] items;
}

/// <summary>
/// Builds the authored Strax house as a real Unity location.  Only FBX visual
/// assets and layout data are consumed; all collision and interaction behavior
/// below belongs to this project.
/// </summary>
public sealed class StraxHouse : MonoBehaviour
{
    public Transform Root { get; private set; }
    public readonly Dictionary<string, Transform> Items = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
    public readonly List<StraxDoor> Doors = new List<StraxDoor>();
    public bool Built { get; private set; }

    private StraxLayout layout;
    private Transform collisions;
    private readonly HashSet<string> doorNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "FrontDoor", "BathDoor", "NeighborDoor", "PantryDoor"
    };

    public static StraxHouse Create(Transform parent, Vector3 position, float yaw = 0f)
    {
        var obj = new GameObject("Strax_Home");
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        obj.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        StraxHouse house = obj.AddComponent<StraxHouse>();
        house.Build();
        return house;
    }

    public void Build()
    {
        if (Built)
        {
            return;
        }
        Built = true;
        Root = transform;
        TextAsset asset = Resources.Load<TextAsset>("Models/Strax/layout");
        if (asset == null)
        {
            asset = Resources.Load<TextAsset>("Models/Strax/layout.json");
        }
        if (asset == null)
        {
            Debug.LogError("Strax layout is missing. Add Assets/Resources/Models/Strax/layout.bytes.");
            return;
        }
        try
        {
            layout = JsonUtility.FromJson<StraxLayout>(asset.text);
        }
        catch (Exception exception)
        {
            Debug.LogError("Strax layout could not be read: " + exception.Message);
            return;
        }
        if (layout == null || layout.items == null)
        {
            return;
        }

        CreateHolders();
        SpawnVisuals();
        BuildStaticColliders();
        BuildPropCollidersAndDoors();
        BuildInteractionsAndLights();
        CreateEntranceDetails();
    }

    private void CreateHolders()
    {
        foreach (StraxLayoutItem item in layout.items)
        {
            if (item == null || ShouldSkip(item))
            {
                continue;
            }
            var holder = new GameObject(item.name);
            holder.transform.SetParent(Root, false);
            holder.transform.localPosition = Vector(item.pos, Vector3.zero);
            holder.transform.localRotation = Quaternion.Euler(item.pitch, item.yaw, 0f);
            holder.transform.localScale = Vector(item.scale, Vector3.one);
            Items[item.name] = holder.transform;
        }
        // A second pass makes parent links independent of JSON ordering.
        foreach (StraxLayoutItem item in layout.items)
        {
            Transform holder;
            if (item == null || string.IsNullOrEmpty(item.parent) || !Items.TryGetValue(item.name, out holder))
            {
                continue;
            }
            Transform parent;
            if (Items.TryGetValue(item.parent, out parent) && parent != holder)
            {
                holder.SetParent(parent, false);
                holder.localPosition = Vector(item.pos, Vector3.zero);
                holder.localRotation = Quaternion.Euler(item.pitch, item.yaw, 0f);
                holder.localScale = Vector(item.scale, Vector3.one);
            }
        }
    }

    private void SpawnVisuals()
    {
        foreach (KeyValuePair<string, Transform> pair in Items)
        {
            StraxLayoutItem item = FindLayoutItem(pair.Key);
            if (item == null || string.IsNullOrEmpty(item.model))
            {
                continue;
            }
            GameObject model = StraxMaterialLibrary.SpawnModel(item.model, pair.Value);
            if (model == null)
            {
                continue;
            }
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = pair.Key == "House" ? ShadowCastingMode.TwoSided : ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            if (pair.Key == "House")
            {
                AlignHouseMarker(model, pair.Value);
            }
        }
    }

    private void AlignHouseMarker(GameObject model, Transform houseHolder)
    {
        Transform marker = FindDeep(houseHolder, "Marker");
        if (marker == null)
        {
            Debug.LogWarning("Strax house marker was not found; using the authored layout transform.");
            return;
        }
        Vector3 point = houseHolder.InverseTransformPoint(marker.position);
        float scale = new Vector2(2f, 1f).magnitude / Mathf.Max(0.0001f, new Vector2(point.x, point.z).magnitude);
        if (Mathf.Abs(scale - 1f) > 0.05f && Mathf.Abs(scale - 1f) < 2f)
        {
            houseHolder.localScale *= scale;
            point = houseHolder.InverseTransformPoint(marker.position);
        }
        if (point.x < 0f && point.z < 0f)
        {
            houseHolder.Rotate(0f, 180f, 0f, Space.Self);
        }
    }

    private void BuildStaticColliders()
    {
        var collisionRoot = new GameObject("Authored_Collisions");
        collisionRoot.transform.SetParent(Root, false);
        collisions = collisionRoot.transform;

        AddSolid("Floor", new Vector3(-6.6f, -0.5f, -10.1f), new Vector3(6.8f, 0f, 9.6f));
        AddWall("W", -4.4f, -4.3f, -3.1f, 3.1f);
        AddWall("E1", 3.5f, 3.6f, -3.1f, -0.45f);
        AddWall("E2", 3.5f, 3.6f, 0.45f, 3.1f);
        AddSolid("E3_header", new Vector3(3.5f, 2.05f, -0.45f), new Vector3(3.6f, 2.7f, 0.45f));
        AddWall("S1", -4.3f, -2.25f, -3.1f, -3.0f);
        AddWall("S2", -1.35f, 3.5f, -3.1f, -3.0f);
        AddSolid("S3_header", new Vector3(-2.25f, 2.1f, -3.1f), new Vector3(-1.35f, 2.7f, -3.0f));
        AddWall("N1a", -4.3f, -3.72f, 3.0f, 3.1f);
        AddWall("N1b", -2.98f, 2.65f, 3.0f, 3.1f);
        AddSolid("N1_header", new Vector3(-3.72f, 2.05f, 3.0f), new Vector3(-2.98f, 2.7f, 3.1f));
        AddWall("kW", -6.5f, -6.4f, 3.0f, 6.7f);
        AddWall("kE", -2.9f, -2.8f, 3.1f, 6.7f);
        AddWall("kS", -6.4f, -4.4f, 3.0f, 3.1f);
        AddWall("kN1", -6.4f, -5.45f, 6.6f, 6.7f);
        AddWall("kN2", -4.71f, -2.9f, 6.6f, 6.7f);
        AddWall("dW", -6.5f, -6.4f, 6.7f, 9.5f);
        AddWall("dE", -2.9f, -2.8f, 6.7f, 9.5f);
        AddWall("dN", -6.4f, -2.9f, 9.4f, 9.5f);
        AddWall("N2", 3.45f, 4.4f, 3.0f, 3.1f);
        AddSolid("N2_header", new Vector3(2.65f, 2.05f, 3.0f), new Vector3(3.45f, 2.7f, 3.1f));
        AddSolid("stW", new Vector3(-5.9f, 0f, -6.45f), new Vector3(-5.8f, 3.6f, -3.0f));
        AddSolid("stE", new Vector3(6.2f, 0f, -6.55f), new Vector3(6.3f, 3.6f, -3.0f));
        AddWall("lbN", 3.6f, 6.2f, -3.1f, -3.0f);
        AddSolid("stN", new Vector3(-5.8f, 0f, -3.1f), new Vector3(-4.3f, 3.6f, -3.0f));
        AddWall("nbL", -5.8f, -0.55f, -6.55f, -6.45f);
        AddWall("nbR", 0.35f, 6.2f, -6.55f, -6.45f);
        AddWall("stairs_left", -5.9f, -5.8f, -6.45f, -3.9f);
        AddWall("stairs_right", -4.65f, -4.55f, -6.45f, -3.9f);
        AddWall("nW", -2.5f, -2.4f, -10.0f, -6.55f);
        AddWall("nE", 2.2f, 2.3f, -10.0f, -6.55f);
        AddWall("nB", -2.4f, 2.2f, -10.1f, -10.0f);
        AddWall("pW", 0.3f, 0.4f, 3.1f, 6.2f);
        AddWall("pE", 4.4f, 4.5f, 3.0f, 6.2f);
        AddWall("pN", 0.4f, 4.4f, 6.2f, 6.3f);
        AddWall("BE", 6.6f, 6.7f, -1.7f, 1.7f);
        AddWall("BS", 3.6f, 6.6f, -1.7f, -1.6f);
        AddWall("BN", 3.6f, 6.6f, 1.6f, 1.7f);

        // The authored steps rise from z=-3.9 (0.17 m) to z=-6.3 (1.7 m).
        // Build the collision ramp between those top-surface endpoints rather
        // than guessing an angle: local +Z points downhill, and the box top is
        // offset by half its thickness so it meets the first and last steps.
        AddWalkableRamp("Stair_walkable_ramp",
            new Vector3(-5.225f, 0.17f, -3.9f),
            new Vector3(-5.225f, 1.7f, -6.3f), 1.15f, 0.12f);
    }

    private void AddWalkableRamp(string name, Vector3 low, Vector3 high, float width, float thickness)
    {
        Vector3 downhill = low - high;
        float length = downhill.magnitude;
        if (length < 0.001f)
        {
            return;
        }
        Quaternion rotation = Quaternion.LookRotation(downhill / length, Vector3.up);
        var ramp = new GameObject(name);
        ramp.transform.SetParent(collisions, false);
        ramp.transform.localPosition = (low + high) * 0.5f - rotation * Vector3.up * (thickness * 0.5f);
        ramp.transform.localRotation = rotation;
        BoxCollider rampCollider = ramp.AddComponent<BoxCollider>();
        rampCollider.size = new Vector3(width, thickness, length);
    }

    private void BuildPropCollidersAndDoors()
    {
        foreach (StraxLayoutItem item in layout.items)
        {
            if (item == null || !Items.ContainsKey(item.name))
            {
                continue;
            }
            Transform holder = Items[item.name];
            if (doorNames.Contains(item.name))
            {
                ConfigureDoor(item.name, holder);
                continue;
            }
            if (item.name == "Fridge")
            {
                ConfigureFridge(holder);
                continue;
            }
            if (item.collider && item.name != "House")
            {
                AddBoundsCollider(holder, item.name);
            }
        }
    }

    private void ConfigureDoor(string id, Transform holder)
    {
        Transform leaf = FindDeep(holder, "Leaf") ?? holder;
        Collider leafCollider = leaf.GetComponent<Collider>();
        if (leafCollider == null)
        {
            BoxCollider box = leaf.gameObject.AddComponent<BoxCollider>();
            Bounds bounds;
            if (TryLocalBounds(leaf, out bounds))
            {
                box.center = bounds.center;
                box.size = bounds.size;
            }
            else
            {
                box.center = Vector3.up;
                box.size = new Vector3(0.9f, 2.1f, 0.12f);
            }
            leafCollider = box;
        }
        StraxDoor door = holder.gameObject.AddComponent<StraxDoor>();
        float angle = id == "FrontDoor" ? -100f : id == "PantryDoor" ? 100f : id == "NeighborDoor" ? -96f : -95f;
        // The Door parent contains the leaf, handle, peephole and hinges;
        // rotate that assembly rather than leaving the fittings behind.
        Transform hinge = leaf;
        if (leaf != holder && leaf.parent != null && leaf.parent != Root)
        {
            hinge = leaf.parent;
        }
        door.Configure(leaf, leafCollider, angle, hinge);
        Doors.Add(door);
        AddInteraction(holder, id == "FrontDoor" ? "E — открыть/закрыть дверь" : "E — дверь", 2.4f,
            delegate { door.Toggle(); });
    }

    private void ConfigureFridge(Transform holder)
    {
        // The fridge cabinet is solid even though only its door swings.  The
        // proximity interactions do not need a raycast through the cabinet.
        AddBoundsCollider(holder, "Fridge");
        Transform leaf = FindDeep(holder, "Door");
        if (leaf == null)
        {
            return;
        }
        Collider leafCollider = leaf.GetComponent<Collider>();
        if (leafCollider == null)
        {
            BoxCollider box = leaf.gameObject.AddComponent<BoxCollider>();
            Bounds bounds;
            if (TryLocalBounds(leaf, out bounds))
            {
                box.center = bounds.center;
                box.size = bounds.size;
            }
            else
            {
                box.center = Vector3.up * 0.8f;
                box.size = new Vector3(0.65f, 1.5f, 0.08f);
            }
            leafCollider = box;
        }
        StraxDoor door = holder.gameObject.AddComponent<StraxDoor>();
        door.Configure(leaf, leafCollider, -105f);
        Doors.Add(door);
        AddInteraction(holder, "E — холодильник", 2.2f, delegate { door.Toggle(); });
    }

    private void BuildInteractionsAndLights()
    {
        Light living = AddLight("Living_light", new Vector3(0.2f, 1.9f, 0.1f), new Color(1f, 0.78f, 0.52f), 1.25f, 8f);
        Light kitchen = AddLight("Kitchen_light", new Vector3(2.0f, 1.9f, -2.3f), new Color(1f, 0.82f, 0.58f), 1.1f, 6f);
        Light bath = AddLight("Bath_light", new Vector3(4.9f, 2.25f, 0.1f), new Color(0.82f, 0.9f, 1f), 0.9f, 5f);
        Light pantry = AddLight("Pantry_light", new Vector3(2.4f, 2.3f, 4.6f), new Color(1f, 0.78f, 0.48f), 0.9f, 5f);

        AddToggleInteraction("Switch", "E — свет в квартире", living, true);
        AddToggleInteraction("PantrySwitch", "E — свет в кладовке", pantry, false);
        AddToggleInteraction("TV", "E — телевизор", living, false);
        AddToggleInteraction("Radio", "E — радио", kitchen, false);
        AddInteraction("Daybed", "E — отдохнуть", 2.5f, delegate { Rest(100f, "Вы отдохнули. Здоровье восстановлено."); });
        AddInteraction("Sofa", "E — присесть", 2.2f, delegate { Rest(15f, "Короткий отдых на диване."); });
        AddInteraction("Sink", "E — умыться", 2.2f, delegate { Rest(20f, "Вы умылись и привели себя в порядок."); });
        AddInteraction("Tub", "E — принять душ", 2.5f, delegate { Rest(25f, "Душ восстановил здоровье."); });
        AddInteraction("Note", "E — прочитать записку", 2.0f, delegate
        {
            Notify.Show("Записка: не открывайте дверь незнакомцам. ФСБ отвечает на второй удар.");
        });
        AddInteraction("Milk", "E — выпить молоко", 1.8f, delegate { Consume("Milk", 10f, "Молоко выпито."); });
        AddInteraction("Bread", "E — съесть хлеб", 1.8f, delegate { Consume("Bread", 15f, "Хлеб съеден."); });
        AddInteraction("Soup", "E — поесть суп", 1.8f, delegate { Consume("Soup", 20f, "Суп съеден."); });
        AddInteraction("Book", "E — почитать", 1.8f, delegate { Notify.Show("Книга о законе и порядке на улице."); });
        AddInteraction("PCDesk", "E — компьютер", 2.2f, delegate { Notify.Show("Компьютер: телефон доступен по F12."); });
        AddInteraction("Elevator", "E — лифт", 2.3f, delegate { Notify.Show("Лифт не работает. Используйте лестницу."); });
    }

    private void CreateEntranceDetails()
    {
        Material pathMaterial = Art.Solid(new Color(0.32f, 0.34f, 0.35f, 1f));
        MeshLib.Box("Home_path", new Vector3(2.2f, 0.035f, 4.5f), new Vector3(-1.35f, 0.025f, -5.1f), pathMaterial, Root);
        Art.Label("ДОМ", Root, new Vector3(-1.8f, 2.35f, -3.18f), 42, Color.white);
    }

    private void AddToggleInteraction(string itemName, string prompt, Light light, bool initiallyOn)
    {
        Transform holder;
        if (!Items.TryGetValue(itemName, out holder) || light == null)
        {
            return;
        }
        light.enabled = initiallyOn;
        AddInteraction(holder, prompt, 2.2f, delegate
        {
            light.enabled = !light.enabled;
            Notify.Show(light.enabled ? "Свет включён." : "Свет выключен.");
        });
    }

    private void AddInteraction(string itemName, string prompt, float radius, Action<PlayerController> handler)
    {
        Transform holder;
        if (Items.TryGetValue(itemName, out holder))
        {
            AddInteraction(holder, prompt, radius, handler);
        }
    }

    private static void AddInteraction(Transform holder, string prompt, float radius, Action<PlayerController> handler)
    {
        Interact interact = holder.GetComponent<Interact>();
        if (interact == null)
        {
            interact = holder.gameObject.AddComponent<Interact>();
        }
        interact.Prompt = prompt;
        interact.Radius = radius;
        interact.Interacted += delegate(PlayerController player) { handler(player); };
    }

    private static void Rest(float amount, string message)
    {
        if (Game.I != null)
        {
            Game.I.HP = Mathf.Clamp(Game.I.HP + amount, 0f, 100f);
        }
        Notify.Show(message);
    }

    private static void Consume(string itemName, float amount, string message)
    {
        if (Game.I != null && Game.I.World != null)
        {
            StraxHouse house = Game.I.World.Home;
            Transform item;
            if (house != null && house.Items.TryGetValue(itemName, out item) && item != null)
            {
                item.gameObject.SetActive(false);
            }
            Game.I.HP = Mathf.Clamp(Game.I.HP + amount, 0f, 100f);
        }
        Notify.Show(message);
    }

    private Light AddLight(string name, Vector3 position, Color color, float intensity, float range)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(Root, false);
        obj.transform.localPosition = position;
        Light light = obj.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        return light;
    }

    private void AddWall(string name, float x0, float x1, float z0, float z1)
    {
        AddSolid(name, new Vector3(x0, 0f, z0), new Vector3(x1, 2.7f, z1));
    }

    private void AddSolid(string name, Vector3 min, Vector3 max)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(collisions, false);
        obj.transform.localPosition = (min + max) * 0.5f;
        BoxCollider collider = obj.AddComponent<BoxCollider>();
        collider.size = max - min;
    }

    private static void AddBoundsCollider(Transform holder, string name)
    {
        if (holder.GetComponent<Collider>() != null)
        {
            return;
        }
        Bounds bounds;
        if (!TryLocalBounds(holder, out bounds) || bounds.size.sqrMagnitude < 0.0001f)
        {
            return;
        }
        BoxCollider collider = holder.gameObject.AddComponent<BoxCollider>();
        collider.name = name + "_collider";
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

    private static Transform FindDeep(Transform root, string name)
    {
        if (root == null)
        {
            return null;
        }
        if (root.name == name || root.name.StartsWith(name + "(Clone)", StringComparison.Ordinal) || root.name.StartsWith(name + "_", StringComparison.Ordinal))
        {
            return root;
        }
        foreach (Transform child in root)
        {
            Transform found = FindDeep(child, name);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    private StraxLayoutItem FindLayoutItem(string name)
    {
        foreach (StraxLayoutItem item in layout.items)
        {
            if (item != null && item.name == name)
            {
                return item;
            }
        }
        return null;
    }

    private static bool ShouldSkip(StraxLayoutItem item)
    {
        if (item == null || string.IsNullOrEmpty(item.name))
        {
            return true;
        }
        string name = item.name;
        if (name.StartsWith("Sky", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("News", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Home", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        Vector3 position = Vector(item.pos, Vector3.zero);
        // The source layout also contains two television studio sets at x=30
        // and x=40.  They are not part of the playable apartment.
        return position.x > 20f;
    }

    private static Vector3 Vector(float[] values, Vector3 fallback)
    {
        return values != null && values.Length >= 3
            ? new Vector3(values[0], values[1], values[2])
            : fallback;
    }
}
