using UnityEngine;

public enum JobType
{
    None,
    Taxi,
    Bus7
}

public enum JobStage
{
    None,
    Pickup,
    Dropoff
}

/// <summary>
/// Physical taxi/bus job flow.  Accepting a job is only the first step: the
/// player must drive the correct vehicle to the stop, collect the passengers,
/// then bring them to the station.  Phone buttons cannot award money remotely.
/// </summary>
public sealed class JobSystem : MonoBehaviour
{
    public JobType CurrentJob { get; private set; }
    public JobStage Stage { get; private set; }
    public float JobTime { get; private set; }
    public int Passengers { get; private set; }
    public Vector3 TargetPosition { get; private set; }
    public string Objective { get; private set; }

    public void TakeTaxiJob()
    {
        TakeJob(JobType.Taxi);
    }

    public void TakeBusJob()
    {
        TakeJob(JobType.Bus7);
    }

    public void TakeJob(JobType type)
    {
        if (type == JobType.None)
        {
            return;
        }
        if (CurrentJob != JobType.None)
        {
            Notify.Show("Закончите текущий заказ или отмените его в телефоне.");
            return;
        }
        CurrentJob = type;
        Stage = JobStage.Pickup;
        JobTime = 0f;
        Passengers = 0;
        WorldData data = Game.I != null && Game.I.World != null ? Game.I.World.Data : null;
        TargetPosition = type == JobType.Taxi
            ? (data != null ? data.TaxiStop : new Vector3(5f, 0f, 5f))
            : (data != null ? data.BusStop : new Vector3(-5f, 0f, -5f));
        Objective = type == JobType.Taxi
            ? "Дотяните такси до остановки у вокзала и нажмите E."
            : "Дотяните автобус №7 до остановки и нажмите E.";
        Notify.Show(Objective);
    }

    public void StopInteraction(JobType type, PlayerController player)
    {
        if (player == null)
        {
            return;
        }
        if (CurrentJob == JobType.None)
        {
            TakeJob(type);
        }
        if (CurrentJob != type)
        {
            Notify.Show("На этой остановке другой заказ. Откройте телефон F12.");
            return;
        }
        if (Stage != JobStage.Pickup)
        {
            Notify.Show("Пассажиры уже в машине. Езжайте к вокзалу.");
            return;
        }
        CarControl vehicle = player.CurrentVehicle;
        if (vehicle == null)
        {
            Notify.Show("Сначала сядьте в нужную машину: такси или автобус №7.");
            return;
        }
        if (!VehicleMatches(vehicle))
        {
            Notify.Show(CurrentJob == JobType.Taxi ? "Для заказа такси нужен седан." : "Для автобуса №7 нужен автобус.");
            return;
        }
        Vector3 position = vehicle.transform.position;
        if (Vector3.Distance(position, TargetPosition) > 7f)
        {
            Notify.Show("До нужной остановки ещё далеко.");
            return;
        }
        Stage = JobStage.Dropoff;
        Passengers = CurrentJob == JobType.Bus7 ? 4 : 1;
        WorldData data = Game.I != null && Game.I.World != null ? Game.I.World.Data : null;
        TargetPosition = data != null ? data.StationPosition : new Vector3(0f, 0f, -17f);
        Objective = "Доставьте пассажиров на Атагинский вокзал и нажмите E у входа.";
        Notify.Show(CurrentJob == JobType.Bus7 ? "4 пассажира сели. Езжайте на вокзал." : "Пассажир сел. Езжайте на вокзал.");
    }

    public void ArriveAtStop()
    {
        if (CurrentJob == JobType.None)
        {
            Notify.Show("Сначала примите заказ в телефоне или у остановки.");
            return;
        }
        StopInteraction(CurrentJob, Game.I == null ? null : Game.I.Player);
    }

    public void StationInteraction()
    {
        if (CurrentJob == JobType.None)
        {
            Notify.Show("На вокзале можно принять такси или автобус через телефон F12.");
            return;
        }
        if (Stage != JobStage.Dropoff)
        {
            Notify.Show("Сначала заберите пассажиров на остановке.");
            return;
        }
        CompleteJob();
    }

    public void CompleteJob()
    {
        if (CurrentJob == JobType.None || Stage != JobStage.Dropoff)
        {
            Notify.Show("Активного заказа на доставку нет.");
            return;
        }
        PlayerController player = Game.I == null ? null : Game.I.Player;
        CarControl vehicle = player == null ? null : player.CurrentVehicle;
        if (vehicle == null || !VehicleMatches(vehicle))
        {
            Notify.Show("Доставку можно завершить только в нужной машине.");
            return;
        }
        WorldData data = Game.I != null && Game.I.World != null ? Game.I.World.Data : null;
        Vector3 station = data != null ? data.StationPosition : new Vector3(0f, 0f, -17f);
        if (Vector3.Distance(vehicle.transform.position, station) > 8f)
        {
            Notify.Show("До входа на вокзал ещё далеко.");
            return;
        }
        int reward = CurrentJob == JobType.Bus7 ? 240 : 120;
        if (Game.I != null)
        {
            Game.I.AddMoney(reward);
        }
        Notify.Show("Заказ выполнен. Начислено " + reward + " руб.");
        Reset();
    }

    public void CancelJob()
    {
        Reset();
        Notify.Show("Заказ отменён.");
    }

    public string GetObjective()
    {
        return string.IsNullOrEmpty(Objective) ? "Откройте телефон F12 и выберите работу." : Objective;
    }

    private bool VehicleMatches(CarControl vehicle)
    {
        if (vehicle == null)
        {
            return false;
        }
        return CurrentJob == JobType.Bus7 ? vehicle.Profile.Style == CarStyle.Bus : vehicle.Profile.Style == CarStyle.Sedan;
    }

    private void Reset()
    {
        CurrentJob = JobType.None;
        Stage = JobStage.None;
        JobTime = 0f;
        Passengers = 0;
        TargetPosition = Vector3.zero;
        Objective = string.Empty;
    }

    private void Update()
    {
        if (CurrentJob != JobType.None)
        {
            JobTime += Time.deltaTime;
        }
    }
}
