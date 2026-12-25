using UnityEngine;

/// <summary>Built-in-BRP art helpers; no TextMeshPro or external font is required.</summary>
public static class Art
{
    private static Font font;
    private static Material whiteMaterial;

    public static Font Font
    {
        get
        {
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return font;
        }
    }

    public static Material White
    {
        get
        {
            if (whiteMaterial == null)
            {
                Shader shader = Shader.Find("Standard");
                if (shader == null)
                {
                    shader = Shader.Find("Unlit/Color");
                }
                if (shader != null)
                {
                    whiteMaterial = new Material(shader);
                    whiteMaterial.color = Color.white;
                }
            }
            return whiteMaterial;
        }
    }

    public static Material Solid(Color color)
    {
        Material material = White == null ? null : new Material(White);
        if (material != null)
        {
            material.color = color;
            material.name = "Ataginsk_" + color;
        }
        return material;
    }

    public static TextMesh Label(string text, Transform parent, Vector3 localPos, int fontSize = 32, Color? color = null)
    {
        var obj = new GameObject("Label_" + text);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        TextMesh label = obj.AddComponent<TextMesh>();
        label.font = Font;
        label.text = text ?? string.Empty;
        label.characterSize = Mathf.Max(0.01f, fontSize * 0.002f);
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = color ?? Color.white;
        return label;
    }

    public static TextMesh Label(string text, Vector3 localPos, int fontSize = 32)
    {
        return Label(text, null, localPos, fontSize, Color.white);
    }
}
