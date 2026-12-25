using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class WorldData
{
    public Vector3 PlayerSpawn = new Vector3(0f, 0.1f, 8f);
    public Vector3 ShowroomCenter = new Vector3(14f, 0f, 25f);
    public List<Vector3> PedestrianSpawns = new List<Vector3>
    {
        new Vector3(-5f, 0.1f, 4f),
        new Vector3(5f, 0.1f, -4f),
        new Vector3(-7f, 0.1f, -12f),
        new Vector3(7f, 0.1f, 14f)
    };

    public static WorldData CreateDefault()
    {
        return new WorldData();
    }
}
