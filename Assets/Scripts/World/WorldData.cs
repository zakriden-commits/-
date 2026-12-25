using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class WorldData
{
    // The home is a real, enterable Strax apartment on the west side of the
    // district.  The spawn is outside its front door, facing the doorway.
    public Vector3 HomePosition = new Vector3(-28f, 0f, 0f);
    public float HomeYaw = 0f;
    public Vector3 PlayerSpawn = new Vector3(-29.35f, 0.1f, -5.2f);
    public Vector3 ShowroomCenter = new Vector3(18f, 0f, 20f);
    public Vector3 JailCenter = new Vector3(-15f, 0f, 35f);
    public Vector3 StationPosition = new Vector3(0f, 0f, -17f);
    public Vector3 TaxiStop = new Vector3(5f, 0f, 5f);
    public Vector3 BusStop = new Vector3(-5f, 0f, -5f);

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
