using UnityEngine;

/// <summary>A small Built-in RP bloom-like post effect with a safe blit fallback.</summary>
[RequireComponent(typeof(Camera))]
public sealed class PostFx : MonoBehaviour
{
    [Range(0f, 2f)] public float intensity = 0.35f;
    [Range(0.1f, 2f)] public float threshold = 0.75f;
    private Material material;

    private void Awake()
    {
        Shader shader = Shader.Find("Ataginsk/PostFX");
        if (shader != null)
        {
            material = new Material(shader);
            material.hideFlags = HideFlags.HideAndDontSave;
        }
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (material == null)
        {
            Graphics.Blit(source, destination);
            return;
        }
        material.SetFloat("_Intensity", intensity);
        material.SetFloat("_Threshold", threshold);
        Graphics.Blit(source, destination, material);
    }

    private void OnDestroy()
    {
        if (material != null)
        {
            Destroy(material);
        }
    }
}
