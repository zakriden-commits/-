using UnityEngine;

namespace Ataginsk
{
    /// <summary>Удар (ЛКМ / F), аптечка (H), маска (M).</summary>
    public class PlayerCombat : MonoBehaviour
    {
        float cooldown;

        void Update()
        {
            var g = Game.I;
            if (g == null || g.Player == null || g.ControlLocked || g.InJail) return;
            cooldown -= Time.deltaTime;

            if (Input.GetKeyDown(KeyCode.H)) UseMedkit();
            if (Input.GetKeyDown(KeyCode.M)) ToggleMask();

            if (g.Player.InCar) return;
            if (cooldown > 0f) return;

            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.F))
                Punch();
        }

        void Punch()
        {
            cooldown = 0.55f;
            var body = GetComponentInChildren<Humanoid>();
            if (body != null) body.Punch();

            Vector3 center = transform.position + transform.forward * 1.1f + Vector3.up * 1.2f;
            Collider[] hits = Physics.OverlapSphere(center, 0.95f, ~0, QueryTriggerInteraction.Ignore);
            bool hitSomeone = false;
            for (int i = 0; i < hits.Length; i++)
            {
                var ped = hits[i].GetComponentInParent<Pedestrian>();
                if (ped == null || ped.transform.root == transform.root) continue;
                if (ped.IsKnockedOut) continue;
                ped.Hit(16f, true);
                hitSomeone = true;
                break;
            }
            if (hitSomeone) Sound.PlaySfx(Sfx.Hit, 0.8f);
            else if (Game.I.Cam != null) Game.I.Cam.Shake(0.12f);
        }

        void UseMedkit()
        {
            var g = Game.I;
            if (g.Medkits <= 0) { g.Notify.Show("Аптечек нет. Купи в 24/7", 2.5f); return; }
            if (g.Health >= g.MaxHealth) { g.Notify.Show("Здоровье и так полное", 2.5f); return; }
            g.Medkits--;
            g.Heal(50f);
            g.Notify.Show("Аптечка использована (+50 HP). Осталось: " + g.Medkits, 2.5f, UiKit.Ok);
        }

        void ToggleMask()
        {
            var g = Game.I;
            if (!g.HasMask) { g.Notify.Show("Маски нет. Купи в 24/7", 2.5f); return; }
            g.MaskOn = !g.MaskOn;
            g.Notify.Show(g.MaskOn ? "Маска надета — тебя хуже узнают" : "Маска снята", 2.5f, g.MaskOn ? UiKit.Accent : UiKit.TextColor);
        }
    }
}
