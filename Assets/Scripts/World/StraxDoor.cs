using UnityEngine;

/// <summary>A small authored door controller used by the Strax visual layout.</summary>
public sealed class StraxDoor : MonoBehaviour
{
    public Transform Leaf;
    public Collider LeafCollider;
    public bool IsOpen { get; private set; }
    public float OpenAngle = 95f;

    private Quaternion closedRotation;
    private bool configured;

    public void Configure(Transform leaf, Collider leafCollider, float angle = 95f)
    {
        Leaf = leaf;
        LeafCollider = leafCollider;
        OpenAngle = angle;
        if (Leaf != null)
        {
            closedRotation = Leaf.localRotation;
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
        if (!configured || Leaf == null)
        {
            return;
        }
        IsOpen = !IsOpen;
        Leaf.localRotation = closedRotation * Quaternion.Euler(0f, IsOpen ? OpenAngle : 0f, 0f);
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
