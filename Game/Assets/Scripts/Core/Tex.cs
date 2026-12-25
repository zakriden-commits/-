using UnityEngine;

public static class Tex
{
    public static Texture2D Load(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }
        return Resources.Load<Texture2D>("Textures/" + name);
    }

    public static Texture2D Solid(Color color, int size = 2)
    {
        size = Mathf.Clamp(size, 1, 64);
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = color;
        }
        texture.SetPixels(pixels);
        texture.Apply(false, false);
        texture.name = "Ataginsk_solid";
        return texture;
    }
}
