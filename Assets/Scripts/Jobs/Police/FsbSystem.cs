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

/// <summary>FSB warning, moving pursuit, traffic stop, protocol and КПЗ flow.</summary>
public sealed class FsbSystem : MonoBehaviour
{
    public FsbState State { get; private set; }
    public int PunchCount { get; private set; }
    public CarControl PursuitCar { get; private set; }
    public bool ProtocolReady { get; private set; }
    public int WantedLevel { get; private set; }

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
            WantedLevel = 1;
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
        PlayerController player = Game.I == null ? null : Game.I.Player;
        CarControl playerCar = player == null ? null : player.CurrentVehicle;
        if (playerCar == null)
        {
            Notify.Show("Для остановки нужно находиться в машине.");
            return;
        }
        if (PursuitCar == null)
        {
            Notify.Show("Сначала вызовите патруль ФСБ.");
            return;
        }
        if (Vector3.Distance(playerCar.transform.position, PursuitCar.transform.position) > 18f)
        {
            Notify.Show("Патруль должен быть рядом, чтобы остановить машину.");
            return;
        }
        if (playerCar.SpeedKph > 15f)
        {
            Notify.Show("Сбросьте скорость до 15 км/ч, затем повторите команду.");
            return;
        }
        playerCar.Stop();
        State = FsbState.VehicleStopped;
        ProtocolReady = false;
        WantedLevel = 2;
        Notify.Show("Машина остановлена. R — вытащить и составить протокол.");
    }

    public void ExtractPlayer()
    {
        if (State != FsbState.VehicleStopped || Game.I == null || Game.I.Player == null)
        {
            return;
        }
        PlayerController player = Game.I.Player;
        if (player.CurrentVehicle != null)
        {
            player.ExitVehicle();
        }
        if (player.Humanoid != null)
        {
            player.Humanoid.SetPose("arrest");
        }
        State = FsbState.Protocol;
        ProtocolReady = true;
        Notify.Show("Протокол составлен. R — завершить арест и отправить в КПЗ.");
    }

    public void ResetAfterJail()
    {
        State = FsbState.Patrol;
        PunchCount = 0;
        ProtocolReady = false;
        WantedLevel = 0;
        if (PursuitCar != null)
        {
            CarAI ai = PursuitCar.GetComponent<CarAI>();
            if (ai != null)
            {
                ai.Target = null;
            }
            PursuitCar.Stop();
        }
        PursuitCar = null;
    }

    private void StartChase(Vector3 playerPosition)
    {
        State = FsbState.Chase;
        ProtocolReady = false;
        WantedLevel = 2;
        Notify.Show("ФСБ: погоня! Догони нарушителя и останови машину.");
        if (Game.I == null || Game.I.World == null || Game.I.Player == null)
        {
            return;
        }
        if (PursuitCar != null)
        {
            PursuitCar.Resume();
            CarAI existing = PursuitCar.GetComponent<CarAI>();
            if (existing != null)
            {
                existing.Target = Game.I.Player.transform;
            }
            return;
        }
        Vector3 spawn = playerPosition + Vector3.forward * 14f + Vector3.up * 0.1f;
        PursuitCar = Game.I.World.SpawnCar(CarStyle.Suv, spawn);
        if (PursuitCar == null)
        {
            return;
        }
        PursuitCar.Profile.Paint = Color.black;
        PursuitCar.Visual.Repaint(Color.black);
        PursuitCar.CanEnter = false;
        CarAI ai = PursuitCar.gameObject.AddComponent<CarAI>();
        ai.Target = Game.I.Player.transform;
        ai.CruiseSpeed = 65f;
        ai.StopDistance = 4f;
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
            CarAI ai = PursuitCar.GetComponent<CarAI>();
            if (ai != null)
            {
                ai.Target = player.transform;
            }
            float distance = Vector3.Distance(player.transform.position, PursuitCar.transform.position);
            if (distance < 18f && player.CurrentVehicle != null && Input.GetKeyDown(KeyCode.R))
            {
                TryStopVehicle();
            }
        }
        else if (State == FsbState.VehicleStopped && Input.GetKeyDown(KeyCode.R))
        {
            ExtractPlayer();
        }
        else if (State == FsbState.Protocol && Input.GetKeyDown(KeyCode.R))
        {
            State = FsbState.Arrested;
            ProtocolReady = false;
            WantedLevel = 3;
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
        if (Game.I.World == null || Game.I.Player == null)
        {
            return;
        }
        foreach (Pedestrian pedestrian in Game.I.World.Pedestrians)
        {
            if (pedestrian != null && pedestrian.Humanoid != null && pedestrian.Humanoid.Variant == HumanoidVariant.Fsb &&
                Vector3.Distance(Game.I.Player.transform.position, pedestrian.transform.position) < 3.5f)
            {
                Notify.Show("Вор по E: первый удар прощают, второй — погоня. R останавливает машину.");
                return;
            }
        }
    }
}
