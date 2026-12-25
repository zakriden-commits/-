using UnityEngine;

public sealed class Marker : MonoBehaviour
{
    public string Text = "Marker";
    public float Radius = 2f;
    public Color Color = Color.yellow;

    private void Start()
    {
        Art.Label(Text, transform, new Vector3(0f, 2.4f, 0f), 28, Color);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color;
        Gizmos.DrawWireSphere(transform.position, Radius);
    }
}
