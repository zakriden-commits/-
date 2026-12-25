using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Shared textured materials for the authored showroom and jail sets.</summary>
public static class LocationMaterials
{
    public static Material Surface(string textureName, Color tint, float tileX = 1f, float tileY = 1f)
    {
        return CreateSurface("Textures/" + textureName, textureName, tint, tileX, tileY);
    }

    /// <summary>Uses the downloaded Strax albedo and normal textures for authored rooms.</summary>
    public static Material AuthoredSurface(string textureName, Color tint, float tileX = 1f, float tileY = 1f)
    {
        Material material = CreateSurface("Models/Strax/Textures/" + textureName, "Strax_" + textureName, tint, tileX, tileY);
        if (material == null)
        {
            return null;
        }
        string normalName = textureName.Replace("_D.", "_N.");
        if (normalName != textureName)
        {
            Texture2D normal = Resources.Load<Texture2D>("Models/Strax/Textures/" + WithoutExtension(normalName));
            if (normal != null && material.HasProperty("_BumpMap"))
            {
                normal.wrapMode = TextureWrapMode.Repeat;
                material.SetTexture("_BumpMap", normal);
                material.SetTextureScale("_BumpMap", new Vector2(tileX, tileY));
                material.EnableKeyword("_NORMALMAP");
            }
        }
        return material;
    }

    private static Material CreateSurface(string resourcePath, string name, Color tint, float tileX, float tileY)
    {
        Material material = Art.Solid(tint);
        if (material == null)
        {
            return null;
        }
        Texture2D texture = Resources.Load<Texture2D>(WithoutExtension(resourcePath));
        if (texture != null)
        {
            texture.wrapMode = TextureWrapMode.Repeat;
            material.mainTexture = texture;
            material.mainTextureScale = new Vector2(tileX, tileY);
        }
        material.name = "Location_" + name + "_" + tint;
        return material;
    }

    private static string WithoutExtension(string path)
    {
        int slash = path.LastIndexOf('/');
        int dot = path.LastIndexOf('.');
        return dot > slash ? path.Substring(0, dot) : path;
    }

    public static Material Concrete()
    {
        return Surface("concrete", new Color(0.48f, 0.50f, 0.52f, 1f), 4f, 4f);
    }

    public static Material AuthoredConcrete()
    {
        return AuthoredSurface("M_concrete_D.jpg", Color.white, 3f, 3f);
    }

    public static Material AuthoredFloor(string textureName = "M_floor_D.jpg")
    {
        return AuthoredSurface(textureName, Color.white, 5f, 5f);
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
