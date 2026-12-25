using UnityEngine;

public sealed class PlayerCombat : MonoBehaviour
{
    public float PunchTime { get; private set; }
    private float cooldown;

    private void Update()
    {
        cooldown = Mathf.Max(0f, cooldown - Time.deltaTime);
        PunchTime = Mathf.Max(0f, PunchTime - Time.deltaTime);
        bool phoneOpen = Game.I != null && Game.I.Phone != null && Game.I.Phone.Visible;
        bool jailed = Game.I != null && Game.I.Jail != null && Game.I.Jail.IsJailed;
        if (!phoneOpen && !jailed && Input.GetMouseButtonDown(0) && cooldown <= 0f)
        {
            Punch();
        }
    }

    public void Punch()
    {
        if (cooldown > 0f)
        {
            return;
        }
        cooldown = 0.55f;
        PunchTime = 0.45f;
        PlayerController player = GetComponent<PlayerController>();
        if (player != null && player.Humanoid != null)
        {
            player.Humanoid.Punch();
        }
        if (Game.I != null && Game.I.Sound != null)
        {
            Game.I.Sound.PlayTone(150f, 0.07f, 0.12f);
        }
        if (Game.I != null && Game.I.Fsb != null)
        {
            Game.I.Fsb.OnPlayerPunch(transform.position);
        }
    }
}
