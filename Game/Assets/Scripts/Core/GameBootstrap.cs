using UnityEngine;

/// <summary>Creates the runtime root when the project is opened without a scene.</summary>
public sealed class GameBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Game.I != null)
        {
            return;
        }
        var root = new GameObject("Ataginsk Game");
        root.AddComponent<Game>();
    }

    private void Awake()
    {
        Bootstrap();
    }
}
