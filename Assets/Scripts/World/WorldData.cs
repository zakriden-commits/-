using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    /// <summary>Точки района, которые заполняет WorldBuilder и используют системы (работы, ФСБ, КПЗ).</summary>
    public class WorldData
    {
        public Transform Root;

        public Vector3 PlayerSpawn;
        public Vector3 Hospital;

        // Вокзал
        public Vector3 StationDoor;
        public Vector3 TaxiRank;
        public Vector3 BusPark;
        public Vector3 IntroLookAt;

        // Работы
        public readonly List<Vector3> BusStops = new List<Vector3>();
        public readonly List<string> BusStopNames = new List<string>();
        public readonly List<Vector3> TaxiPoints = new List<Vector3>();
        public readonly List<string> TaxiPointNames = new List<string>();

        // Магазины и организации
        public Vector3 ShopDoor;
        public Vector3 ShopCounter;
        public Vector3 DealerDoor;
        public Vector3 DealerCounter;
        public Vector3 DealerParking;
        public Vector3 TuningPoint;
        public Vector3 FsbDoor;
        public Vector3 FsbRoofPoint;
        public Vector3 FsbParking;
        public Vector3 KpkDoor;
        public Vector3 KpkCell;
        public Vector3 KpkRelease;
        public Vector3 KpkIntake;

        // Пешеходы и трафик
        public readonly List<Vector3> PedSpawns = new List<Vector3>();
        public readonly List<List<Vector3>> TrafficLoops = new List<List<Vector3>>();
        public readonly List<Vector3> RoadPoints = new List<Vector3>();
    }
}
