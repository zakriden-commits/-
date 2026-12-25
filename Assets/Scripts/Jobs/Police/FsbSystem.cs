using UnityEngine;

public enum FsbState
{
    Patrol,
    Warning,
    Chase,
    VehicleStopped,
    Protocol,
    Arrested
}

/// <summary>FSB state machine: warning, pursuit, stop, extraction, protocol, jail.</summary>
public sealed class FsbSystem : MonoBehaviour
{
    public FsbState State { get; private set; }
    public int PunchCount { get; private set; }
    public CarControl PursuitCar { get; private set; }
    public bool ProtocolReady { get; private set; }

    public void OnPlayerPunch(Vector3 playerPosition)
    {
        if (State == FsbState.Arrested)
        {
            return;
        }
        PunchCount++;
        if (PunchCount == 1)
        {
            State = FsbState.Warning;
            Notify.Show("Первый удар прощён. Второй приведёт к погоне.");
            return;
        }
        StartChase(playerPosition);
    }

    public void StartChase()
    {
        Vector3 position = Game.I != null && Game.I.Player != null ? Game.I.Player.transform.position : transform.position;
        StartChase(position);
    }

    public void TryStopVehicle()
    {
        CarControl car = PursuitCar;
        if (car == null && Game.I != null && Game.I.Player != null)
        {
            car = Game.I.Player.CurrentVehicle;
        }
        if (car == null)
        {
            Notify.Show("Рядом нет машины для остановки.");
            return;
        }
        car.Stop();
        State = FsbState.VehicleStopped;
        Notify.Show("Машина остановлена. E — вытащить через окно.");
    }

    public void ExtractPlayer()
    {
        if (State != FsbState.VehicleStopped)
        {
            return;
        }
        if (Game.I != null && Game.I.Player != null)
        {
            if (Game.I.Player.CurrentVehicle != null)
            {
                Game.I.Player.ExitVehicle();
            }
            if (Game.I.Player.Humanoid != null)
            {
                Game.I.Player.Humanoid.SetPose("arrest");
            }
        }
        State = FsbState.Protocol;
        ProtocolReady = true;
        Notify.Show("Протокол составлен. E — завершить арест.");
    }

    public void ResetAfterJail()
    {
        State = FsbState.Patrol;
        PunchCount = 0;
        ProtocolReady = false;
        if (PursuitCar != null)
        {
            PursuitCar.Stop();
        }
    }

    private void StartChase(Vector3 playerPosition)
    {
        State = FsbState.Chase;
        ProtocolReady = false;
        Notify.Show("ФСБ: погоня! Остановите машину пробелом.");
        if (PursuitCar != null || Game.I == null || Game.I.World == null)
        {
            return;
        }
        Vector3 spawn = playerPosition + Vector3.forward * 14f + Vector3.up * 0.1f;
        PursuitCar = Game.I.World.SpawnCar(CarStyle.Suv, spawn);
        PursuitCar.Profile.Paint = Color.black;
        PursuitCar.Visual.Repaint(Color.black);
        CarAI ai = PursuitCar.gameObject.AddComponent<CarAI>();
        ai.Waypoints.Add(playerPosition);
        ai.CruiseSpeed = 65f;
    }

    private void Update()
    {
        if (Game.I == null || Game.I.Player == null)
        {
            return;
        }
        PlayerController player = Game.I.Player;
        if (Game.I.Jail != null && Game.I.Jail.IsJailed)
        {
            return;
        }
        if (State == FsbState.Chase && PursuitCar != null)
        {
            Vector3 delta = player.transform.position - PursuitCar.transform.position;
            delta.y = 0f;
            Vector3 local = PursuitCar.transform.InverseTransformDirection(delta.normalized);
            PursuitCar.AISteer = Mathf.Clamp(local.x * 2f, -1f, 1f);
            PursuitCar.AIThrottle = delta.magnitude > 5f ? 1f : 0f;
            if (Input.GetKeyDown(KeyCode.E) && delta.magnitude < 7f)
            {
                TryStopVehicle();
            }
        }
        else if (State == FsbState.VehicleStopped && Input.GetKeyDown(KeyCode.E))
        {
            ExtractPlayer();
        }
        else if (State == FsbState.Protocol && Input.GetKeyDown(KeyCode.E))
        {
            State = FsbState.Arrested;
            ProtocolReady = false;
            if (player.Humanoid != null)
            {
                player.Humanoid.SetPose("arrest");
            }
            if (Game.I.Jail != null)
            {
                Game.I.Jail.SendToJail(3f);
            }
        }
        else if ((State == FsbState.Patrol || State == FsbState.Warning) && Input.GetKeyDown(KeyCode.E) && player.CurrentVehicle == null)
        {
            ShowVorHint();
        }
    }

    private void ShowVorHint()
    {
        if (Game.I.World == null)
        {
            return;
        }
        foreach (Pedestrian pedestrian in Game.I.World.Pedestrians)
        {
            if (pedestrian != null && pedestrian.Humanoid != null && pedestrian.Humanoid.Variant == HumanoidVariant.Fsb &&
                Vector3.Distance(Game.I.Player.transform.position, pedestrian.transform.position) < 3.5f)
            {
                Notify.Show("Вор по E: первый удар прощают, второй — погоня. space останавливает машину.");
                return;
            }
        }
    }
}
