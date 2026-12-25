using System;
using UnityEngine;

public sealed class Interact : MonoBehaviour
{
    public string Prompt = "Действие";
    public float Radius = 2.2f;
    public event Action<PlayerController> Interacted;

    public bool HasHandler
    {
        get { return Interacted != null; }
    }

    public void InteractWith(PlayerController player)
    {
        Action<PlayerController> handlers = Interacted;
        if (handlers != null)
        {
            handlers(player);
        }
    }
}
