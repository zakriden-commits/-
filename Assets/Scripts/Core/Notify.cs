using System;

/// <summary>Runtime notification bus.  It intentionally does not write to the console.</summary>
public static class Notify
{
    public static event Action<string> Message;
    public static string Last { get; private set; }

    public static void Show(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }
        Last = text;
        Action<string> handlers = Message;
        if (handlers != null)
        {
            handlers(text);
        }
    }
}
