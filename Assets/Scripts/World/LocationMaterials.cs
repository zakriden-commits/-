using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Shared textured materials for the authored showroom and jail sets.</summary>
public static class LocationMaterials
{
    public static Material Surface(string textureName, Color tint, float tileX = 1f, float tileY = 1f)
    {
        Material material = Art.Solid(tint);
        if (material == null)
        {
            return null;
        }
        Texture2D texture = Resources.Load<Texture2D>("Textures/" + textureName);
        if (texture != null)
        {
            material.mainTexture = texture;
            material.mainTextureScale = new Vector2(tileX, tileY);
        }
        material.name = "Location_" + textureName + "_" + tint;
        return material;
    }

    public static Material Concrete()
    {
        return Surface("concrete", new Color(0.48f, 0.50f, 0.52f, 1f), 4f, 4f);
    }

    public static Material Floor()
    {
        return Surface("concrete", new Color(0.30f, 0.32f, 0.34f, 1f), 8f, 8f);
    }

    public static Material Metal()
    {
        return Surface("metal", new Color(0.32f, 0.35f, 0.38f, 1f), 2f, 2f);
    }

    public static Material Glass()
    {
        Material material = Surface("glass", new Color(0.35f, 0.55f, 0.68f, 0.35f), 2f, 2f);
        if (material != null)
        {
            material.SetFloat("_Mode", 2);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        return material;
    }
}
