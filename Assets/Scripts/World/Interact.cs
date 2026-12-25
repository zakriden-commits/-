using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    /// <summary>Точка взаимодействия (нажать E).</summary>
    public class InteractPoint : MonoBehaviour
    {
        public string Prompt = "E — взаимодействовать";
        public float Radius = 3.2f;
        public System.Action Action;
        public bool OneShot;

        public static readonly List<InteractPoint> All = new List<InteractPoint>();

        public static InteractPoint Add(Transform parent, Vector3 worldPos, string prompt, System.Action action, float radius = 3.2f)
        {
            var go = new GameObject("Interact_" + prompt);
            if (parent != null) go.transform.SetParent(parent, true);
            go.transform.position = worldPos;
            var ip = go.AddComponent<InteractPoint>();
            ip.Prompt = prompt;
            ip.Action = action;
            ip.Radius = radius;
            return ip;
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Trigger()
        {
            if (Action != null) Action();
            if (OneShot) gameObject.SetActive(false);
        }
    }

    /// <summary>Поиск ближайшей точки/машины и обработка клавиши E.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        InteractPoint current;
        CarControl currentCar;

        void Update()
        {
            var g = Game.I;
            if (g == null || g.Player == null || g.Hud == null) return;

            if (g.ControlLocked)
            {
                g.Hud.Prompt = "";
                return;
            }

            if (g.Player.InCar)
            {
                var car = g.PlayerCar;
                g.Hud.Prompt = car != null && car.SpeedKph < 25f ? "[E] выйти из машины" : "";
                if (Input.GetKeyDown(KeyCode.E) && car != null && car.SpeedKph < 25f)
                {
                    g.Player.ExitCar();
                    g.Hud.Prompt = "";
                }
                return;
            }

            Vector3 pos = transform.position;
            InteractPoint bestPoint = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < InteractPoint.All.Count; i++)
            {
                var ip = InteractPoint.All[i];
                if (ip == null) continue;
                float d = Vector3.Distance(new Vector3(pos.x, 0f, pos.z), new Vector3(ip.transform.position.x, 0f, ip.transform.position.z));
                if (d < ip.Radius && d < bestDist) { bestPoint = ip; bestDist = d; }
            }

            CarControl bestCar = null;
            float bestCarDist = float.MaxValue;
            for (int i = 0; i < CarControl.All.Count; i++)
            {
                var car = CarControl.All[i];
                if (car == null || !car.IsFree) continue;
                float d = Vector3.Distance(pos, car.transform.position) - car.Profile.Length * 0.35f;
                if (d < 2.6f && d < bestCarDist) { bestCar = car; bestCarDist = d; }
            }

            current = bestPoint;
            currentCar = bestCar;

            if (bestCar != null && (bestPoint == null || bestCarDist < bestDist))
            {
                g.Hud.Prompt = "[E] сесть в " + bestCar.Profile.Name;
                if (Input.GetKeyDown(KeyCode.E)) g.Player.EnterCar(bestCar);
            }
            else if (bestPoint != null)
            {
                g.Hud.Prompt = bestPoint.Prompt;
                if (Input.GetKeyDown(KeyCode.E))
                {
                    bestPoint.Trigger();
                    g.Hud.Prompt = "";
                }
            }
            else
            {
                g.Hud.Prompt = "";
            }
        }
    }
}
