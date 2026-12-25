using UnityEngine;

public static class UiKit
{
    public static void Label(string text, Rect rect, int fontSize = 18, Color? color = null)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.font = Art.Font;
        style.fontSize = fontSize;
        style.normal.textColor = color ?? Color.white;
        GUI.Label(rect, text ?? string.Empty, style);
    }

    public static bool Button(string text, Rect rect, int fontSize = 18)
    {
        GUIStyle style = new GUIStyle(GUI.skin.button);
        style.font = Art.Font;
        style.fontSize = fontSize;
        return GUI.Button(rect, text ?? string.Empty, style);
    }

    public static void Panel(Rect rect)
    {
        GUI.Box(rect, GUIContent.none);
    }
}
