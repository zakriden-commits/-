using UnityEngine;

public enum JobType
{
    None,
    Taxi,
    Bus7
}

/// <summary>Small job state machine shared by the phone and world interactions.</summary>
public sealed class JobSystem : MonoBehaviour
{
    public JobType CurrentJob { get; private set; }
    public float JobTime { get; private set; }
    public int Passengers { get; private set; }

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
            Notify.Show("Закончите текущий заказ.");
            return;
        }
        CurrentJob = type;
        JobTime = 0f;
        Passengers = type == JobType.Bus7 ? 4 : 1;
        Notify.Show(type == JobType.Bus7 ? "Автобус №7: пассажиры на остановке." : "Такси: пассажир ждёт у вокзала.");
    }

    public void ArriveAtStop()
    {
        if (CurrentJob == JobType.None)
        {
            Notify.Show("Сначала примите заказ в телефоне.");
            return;
        }
        Notify.Show("Остановка пройдена. Завершите заказ в телефоне.");
    }

    public void CompleteJob()
    {
        if (CurrentJob == JobType.None)
        {
            Notify.Show("Активных заказов нет.");
            return;
        }
        int reward = CurrentJob == JobType.Bus7 ? 240 : 120;
        if (Game.I != null)
        {
            Game.I.AddMoney(reward);
        }
        Notify.Show("Заказ выполнен. Начислено " + reward + " руб.");
        CurrentJob = JobType.None;
        JobTime = 0f;
        Passengers = 0;
    }

    public void CancelJob()
    {
        CurrentJob = JobType.None;
        JobTime = 0f;
        Passengers = 0;
        Notify.Show("Заказ отменён.");
    }

    private void Update()
    {
        if (CurrentJob != JobType.None)
        {
            JobTime += Time.deltaTime;
        }
    }
}
