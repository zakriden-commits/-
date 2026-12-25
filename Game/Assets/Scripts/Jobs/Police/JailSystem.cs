using UnityEngine;

public sealed class JailSystem : MonoBehaviour
{
    public bool IsJailed { get; private set; }
    public float RemainingSeconds { get; private set; }
    public float JailDurationMinutes = 3f;
    public Vector3 JailPosition = new Vector3(-15f, 0.1f, 21f);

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
            player.transform.position = JailPosition;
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
        Notify.Show("КПЗ: вас продержат 3 минуты.");
    }

    public void Release()
    {
        IsJailed = false;
        RemainingSeconds = 0f;
        PlayerController player = Game.I == null ? null : Game.I.Player;
        if (player != null)
        {
            player.transform.position = new Vector3(0f, 0.1f, 8f);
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
