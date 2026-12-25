using UnityEngine;

/// <summary>Visual assembly for a car.  Physics and wheel colliders stay in CarControl.</summary>
public sealed class CarVisual : MonoBehaviour
{
    public Transform Body;
    public Material paint;
    public CarProfile Profile;
    public Transform[] Wheels = new Transform[4];
    public Transform Seat;
    public Transform DoorPoint;
    public Transform DriverDummy;
    public GameObject ExternalModel { get; private set; }

    private bool built;

    public void Build()
    {
        if (built)
        {
            return;
        }
        built = true;
        if (Profile == null)
        {
            Profile = new CarProfile();
        }
        if (Body == null)
        {
            var bodyObject = new GameObject("Body");
            bodyObject.transform.SetParent(transform, false);
            Body = bodyObject.transform;
        }
        if (paint == null)
        {
            paint = Art.Solid(Profile.Paint);
        }

        string modelKey = Profile.Style.ToString().ToLowerInvariant();
        ExternalModel = ModelLibrary.Spawn(modelKey, Body, Vector3.zero, Profile.Length, paint);
        if (ExternalModel == null)
        {
            BuildBody(Profile);
        }
        else
        {
            // The source body was grounded after its wheels were removed.  A
            // small suspension offset keeps the procedural wheels visible.
            ExternalModel.transform.localPosition += new Vector3(0f, Profile.WheelRadius * 0.35f, 0f);
        }

        BuildWheels();
        BuildAnchors();
    }

    public void BuildBody(CarProfile profile)
    {
        if (profile == null)
        {
            return;
        }
        float bottom = profile.WheelRadius * 0.65f;
        MeshLib.Box("Body_fallback", new Vector3(profile.Width, profile.Height * 0.58f, profile.Length),
            new Vector3(0f, bottom + profile.Height * 0.29f, 0f), paint, Body);
        MeshLib.Box("Cabin_fallback", new Vector3(profile.Width * 0.82f, profile.Height * 0.42f, profile.Length * 0.48f),
            new Vector3(0f, bottom + profile.Height * 0.72f, -profile.Length * 0.06f), Art.Solid(new Color(0.08f, 0.12f, 0.16f, 1f)), Body);
        MeshLib.Box("Bumper_front", new Vector3(profile.Width * 0.92f, 0.16f, 0.16f),
            new Vector3(0f, bottom + 0.18f, profile.Length * 0.5f), Art.Solid(Color.black), Body);
        MeshLib.Box("Bumper_back", new Vector3(profile.Width * 0.92f, 0.16f, 0.16f),
            new Vector3(0f, bottom + 0.18f, -profile.Length * 0.5f), Art.Solid(Color.black), Body);
    }

    public void Repaint(Color color)
    {
        if (Profile != null)
        {
            Profile.Paint = color;
        }
        if (paint == null)
        {
            paint = Art.Solid(color);
        }
        else
        {
            paint.color = color;
        }
        if (ExternalModel == null)
        {
            return;
        }
        foreach (Renderer renderer in ExternalModel.GetComponentsInChildren<Renderer>(true))
        {
            string name = (renderer.name + " " + (renderer.sharedMaterial == null ? string.Empty : renderer.sharedMaterial.name)).ToLowerInvariant();
            if (name.Contains("glass") || name.Contains("window") || name.Contains("light") ||
                name.Contains("wheel") || name.Contains("tire") || name.Contains("tyre") ||
                (!name.Contains("body") && !name.Contains("paint") && !name.Contains("colormap")))
            {
                continue;
            }
            Material[] materials = renderer.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null)
                {
                    materials[i].color = color;
                }
            }
            renderer.materials = materials;
        }
    }

    public void SetDriverVisible(bool visible)
    {
        if (DriverDummy != null)
        {
            DriverDummy.gameObject.SetActive(visible);
        }
    }

    public void SetWheelPose(int index, float spinDegrees, float steerDegrees)
    {
        if (index < 0 || index >= Wheels.Length || Wheels[index] == null)
        {
            return;
        }
        Quaternion steering = Quaternion.Euler(0f, index < 2 ? steerDegrees : 0f, 0f);
        Wheels[index].localRotation = steering * Quaternion.Euler(spinDegrees, 0f, 0f);
    }

    private void BuildWheels()
    {
        Material tire = LocationMaterials.Surface("rubber", new Color(0.025f, 0.025f, 0.028f, 1f), 2f, 2f)
            ?? Art.Solid(new Color(0.025f, 0.025f, 0.028f, 1f));
        Material rim = LocationMaterials.Metal()
            ?? Art.Solid(new Color(0.45f, 0.48f, 0.52f, 1f));
        float x = Profile.Width * 0.5f - Profile.WheelWidth * 0.5f;
        float z = Profile.Length * (Profile.Style == CarStyle.Bus ? 0.36f : 0.32f);
        Vector3[] positions =
        {
            new Vector3(-x, Profile.WheelRadius, z),
            new Vector3(x, Profile.WheelRadius, z),
            new Vector3(-x, Profile.WheelRadius, -z),
            new Vector3(x, Profile.WheelRadius, -z)
        };
        string[] names = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
        for (int i = 0; i < 4; i++)
        {
            var pivot = new GameObject(names[i]);
            pivot.transform.SetParent(Body, false);
            pivot.transform.localPosition = positions[i];
            GameObject tireMesh = MeshLib.Cylinder("Tire", Profile.WheelRadius, Profile.WheelWidth,
                Vector3.zero, tire, pivot.transform, 24);
            tireMesh.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            GameObject rimMesh = MeshLib.Cylinder("Rim", Profile.WheelRadius * 0.55f, Profile.WheelWidth * 1.04f,
                Vector3.zero, rim, pivot.transform, 24);
            rimMesh.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Wheels[i] = pivot.transform;
        }
    }

    private void BuildAnchors()
    {
        Seat = new GameObject("Seat").transform;
        Seat.SetParent(Body, false);
        Seat.localPosition = new Vector3(0f, Profile.WheelRadius + Profile.Height * 0.42f, -Profile.Length * 0.05f);

        DoorPoint = new GameObject("DoorPoint").transform;
        DoorPoint.SetParent(Body, false);
        DoorPoint.localPosition = new Vector3(Profile.Width * 0.55f, Profile.WheelRadius + Profile.Height * 0.45f, Profile.Length * 0.08f);

        DriverDummy = new GameObject("DriverDummy").transform;
        DriverDummy.SetParent(Body, false);
        DriverDummy.localPosition = Seat.localPosition + new Vector3(0f, 0.35f, 0f);
        Material clothes = Art.Solid(new Color(0.10f, 0.12f, 0.16f, 1f));
        MeshLib.Capsule("Driver_body", 0.18f, 0.72f, Vector3.zero, clothes, DriverDummy);
        MeshLib.Sphere("Driver_head", 0.14f, new Vector3(0f, 0.52f, 0f), Art.Solid(new Color(0.65f, 0.48f, 0.34f, 1f)), DriverDummy);
        // The procedural capsule is only an anchor placeholder, not a visible
        // substitute for a character.  Keep it hidden in the shipped game.
        DriverDummy.gameObject.SetActive(false);
    }
}
