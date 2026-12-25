using UnityEngine;

/// <summary>A small authored door controller used by the Strax visual layout.</summary>
public sealed class StraxDoor : MonoBehaviour
{
    public Transform Leaf;
    public Transform Hinge;
    public Collider LeafCollider;
    public bool IsOpen { get; private set; }
    public float OpenAngle = 95f;

    private Quaternion closedRotation;
    private bool configured;

    // The FBX nodes contain a -90 degree axis-conversion rotation.  Rotating
    // Leaf.localRotation around its local Y axis would therefore tip the door
    // around a horizontal axis.  Doors hinge around world up instead; keeping
    // the closed world rotation also preserves the layout's yaw.
    private static Quaternion HingeRotation(Quaternion closed, float angle)
    {
        return Quaternion.AngleAxis(angle, Vector3.up) * closed;
    }

    public void Configure(Transform leaf, Collider leafCollider, float angle = 95f, Transform hinge = null)
    {
        Leaf = leaf;
        Hinge = hinge != null ? hinge : leaf;
        LeafCollider = leafCollider;
        OpenAngle = angle;
        if (Hinge != null)
        {
            closedRotation = Hinge.rotation;
        }
        configured = true;
        IsOpen = false;
        if (LeafCollider != null)
        {
            LeafCollider.enabled = true;
        }
    }

    public void Toggle()
    {
        if (!configured || Hinge == null)
        {
            return;
        }
        IsOpen = !IsOpen;
        Hinge.rotation = HingeRotation(closedRotation, IsOpen ? OpenAngle : 0f);
        if (LeafCollider != null)
        {
            // Keeping the leaf collider enabled while it swings would make the
            // doorway unreliable for CharacterController.  The frame and the
            // surrounding wall colliders remain solid.
            LeafCollider.enabled = !IsOpen;
        }
        Notify.Show(IsOpen ? "Дверь открыта." : "Дверь закрыта.");
    }

    public void SetOpen(bool open)
    {
        if (IsOpen != open)
        {
            Toggle();
        }
    }
}
