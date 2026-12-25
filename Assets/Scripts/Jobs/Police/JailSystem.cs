using UnityEngine;

public sealed class JailSystem : MonoBehaviour
{
    public bool IsJailed { get; private set; }
    public float RemainingSeconds { get; private set; }
    public float JailDurationMinutes = 3f;
    public Vector3 JailPosition = new Vector3(-15f, 0.1f, 35f);
    public Vector3 ReleasePosition = new Vector3(-15f, 0.1f, 29.8f);

    public void SendToJail(float minutes = 3f)
    {
        IsJailed = true;
        RemainingSeconds = Mathf.Max(1f, minutes * 60f);
        PlayerController player = Game.I == null ? null : Game.I.Player;
        if (player != null)
        {
            if (player.CurrentVehicle != null)
            {
                player.ExitVehicle();
            }
            if (Game.I.World != null && Game.I.World.JailLocation != null)
            {
                player.transform.position = Game.I.World.JailLocation.CellPosition;
                ReleasePosition = Game.I.World.JailLocation.ExitPosition;
            }
            else
            {
                player.transform.position = JailPosition;
            }
            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = false;
            }
            if (player.Humanoid != null)
            {
                player.Humanoid.SetVisible(true);
                player.Humanoid.SetPose("sit");
            }
        }
        Notify.Show("КПЗ: вас продержат " + Mathf.RoundToInt(minutes) + " мин.");
    }

    public void Release()
    {
        IsJailed = false;
        RemainingSeconds = 0f;
        PlayerController player = Game.I == null ? null : Game.I.Player;
        if (player != null)
        {
            player.transform.position = ReleasePosition;
            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = true;
            }
            if (player.Humanoid != null)
            {
                player.Humanoid.SetPose("");
                player.Humanoid.SetVisible(true);
            }
        }
        if (Game.I != null && Game.I.Fsb != null)
        {
            Game.I.Fsb.ResetAfterJail();
        }
        Notify.Show("Срок истёк. Вы свободны.");
    }

    private void Update()
    {
        if (!IsJailed)
        {
            return;
        }
        RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.deltaTime);
        if (RemainingSeconds <= 0f)
        {
            Release();
        }
    }
}
