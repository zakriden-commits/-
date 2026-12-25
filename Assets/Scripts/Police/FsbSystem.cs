using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    /// <summary>Сотрудник ФСБ: маска, патруль, погоня, задержание.</summary>
    public class FsbAgent : MonoBehaviour
    {
        public Humanoid Body;
        public Pedestrian Ped;
        public CarControl Car;
        public Vector3 Home;
        public Vector3 PatrolTarget;
        public bool InCar;
        public bool Chasing;
    }

    /// <summary>
    /// Организация ФСБ: патруль в масках, реакция на нарушения, погоня (пешком и на Mercedes),
    /// остановка машины, вытаскивание через окно, протокол и доставка в КПЗ.
    /// </summary>
    public class FsbSystem : MonoBehaviour
    {
        public bool Chased;
        public bool Arresting;

        readonly List<FsbAgent> agents = new List<FsbAgent>();
        /// <summary>Список сотрудников (нужен мини-карте).</summary>
        public IList<FsbAgent> Agents { get { return agents; } }
        readonly List<CarControl> cars = new List<CarControl>();
        WorldData world;
        System.Random rnd = new System.Random(777);

        float chaseTimer;
        float arrestCooldown;
        float lostTimer;
        float warningCooldown;

        public void Setup(WorldData w)
        {
            world = w;

            // машины ФСБ на парковке
            for (int i = 0; i < 3; i++)
            {
                Vector3 pos = w.FsbParking + new Vector3(-9f + i * 9f, 0f, 0f);
                var p = CarCatalog.Police();
                var car = CarControl.Spawn(p, pos, Quaternion.Euler(0f, 90f, 0f));
                car.name = "FSB_Mercedes_" + i;
                var ai = car.gameObject.AddComponent<CarAI>();
                ai.Mode = AiMode.Parked;
                car.Ai = ai;
                ai.Car = car;
                cars.Add(car);
            }

            // патрульные
            for (int i = 0; i < 6; i++)
            {
                // патруль стоит на парковке перед зданием, а не внутри него
                Vector3 pos = w.FsbDoor + new Vector3(-9f + i * 3.6f, 0f, -6f + (i % 2) * 1.6f);
                var h = Humanoid.Build(null, pos, Outfit.Fsb, 200 + i);
                h.transform.rotation = Quaternion.Euler(0f, rnd.Next(360), 0f);
                var ped = h.gameObject.AddComponent<Pedestrian>();
                ped.Setup(h, 300 + i);
                ped.Radius = 16f;
                ped.Speed = 1.3f;
                ped.Health = 250f;
                var agent = h.gameObject.AddComponent<FsbAgent>();
                agent.Body = h;
                agent.Ped = ped;
                agent.Home = pos;
                agent.PatrolTarget = pos;
                agent.Car = i < cars.Count ? cars[i] : null;
                agents.Add(agent);
            }
        }

        // ─────────────────────────────────────────────────────────── реакция на преступления

        public void OnCrime(float severity)
        {
            var g = Game.I;
            if (g == null || g.InJail) return;
            if (Arresting) return;

            // второй инцидент — сразу погоня
            if (!Chased && g.Heat >= 2f)
            {
                StartChase();
                return;
            }
            if (warningCooldown > 0f) return;
            warningCooldown = 1.2f;
            if (!Chased && g.Heat < 2f)
                g.Notify.Say("ФСБ", "Первый раз прощаем. Ещё одно нарушение — и мы за тобой.", 3.5f);
        }

        void StartChase()
        {
            var g = Game.I;
            if (Chased) return;
            Chased = true;
            g.Chased = true;
            chaseTimer = 0f;
            lostTimer = 0f;
            g.Notify.Show("ФСБ начали преследование!", 3.5f, new Color(1f, 0.35f, 0.35f));
            Sound.PlaySfx(Sfx.Siren, 0.5f);
            g.Notify.Say("ФСБ по рации", "Всем постам: задержать нарушителя в районе вокзала.", 3.5f);

            for (int i = 0; i < agents.Count; i++)
            {
                var a = agents[i];
                a.Chasing = true;
                if (a.Ped != null) a.Ped.enabled = false;
            }
        }

        public void StandDown()
        {
            Chased = false;
            Arresting = false;
            if (Game.I != null) Game.I.Chased = false;
            for (int i = 0; i < agents.Count; i++)
            {
                var a = agents[i];
                a.Chasing = false;
                a.InCar = false;
                if (a.Ped != null) a.Ped.enabled = true;
                if (a.Body != null) a.Body.SetVisible(true);
                if (a.Car != null && a.Car.Ai != null)
                {
                    a.Car.Ai.Mode = AiMode.Parked;
                    a.Car.Ai.Target = null;
                }
            }
            for (int i = 0; i < cars.Count; i++)
            {
                if (cars[i] != null) cars[i].StopInput();
            }
        }

        // ─────────────────────────────────────────────────────────── поведение

        void Update()
        {
            var g = Game.I;
            if (g == null || g.Player == null || world == null) return;
            warningCooldown -= Time.deltaTime;

            if (g.InJail || Arresting)
            {
                UpdateAgentsIdle();
                return;
            }

            if (!Chased)
            {
                UpdateAgentsPatrol();
                return;
            }

            chaseTimer += Time.deltaTime;
            Vector3 playerPos = g.Player.transform.position;

            // если игрок уехал далеко — теряют след
            float minDist = 9999f;
            for (int i = 0; i < agents.Count; i++)
            {
                if (agents[i] == null) continue;
                minDist = Mathf.Min(minDist, Vector3.Distance(agents[i].transform.position, playerPos));
            }
            for (int i = 0; i < cars.Count; i++)
            {
                if (cars[i] == null) continue;
                minDist = Mathf.Min(minDist, Vector3.Distance(cars[i].transform.position, playerPos));
            }
            if (minDist > 170f)
            {
                lostTimer += Time.deltaTime;
                if (lostTimer > 14f)
                {
                    g.Notify.Show("ФСБ потеряли след. Розыск снижается", 4f, UiKit.Ok);
                    g.Heat = Mathf.Max(0f, g.Heat - 1.5f);
                    StandDown();
                    return;
                }
            }
            else lostTimer = 0f;

            float dt = Time.deltaTime;
            arrestCooldown -= dt;

            for (int i = 0; i < agents.Count; i++)
            {
                var a = agents[i];
                if (a == null) continue;

                // сесть в свою машину и ехать за игроком
                if (a.Car != null && !a.InCar && g.PlayerCar != null)
                {
                    float dCar = Vector3.Distance(a.transform.position, a.Car.transform.position);
                    if (dCar < 3.5f)
                    {
                        a.InCar = true;
                        if (a.Body != null) a.Body.SetVisible(false);
                        a.Car.Ai.Mode = AiMode.Chase;
                        a.Car.Ai.Target = g.PlayerCar.transform;
                    }
                    else
                    {
                        MoveTowards(a, a.Car.transform.position, 5.4f, dt);
                        continue;
                    }
                }

                if (a.InCar)
                {
                    if (a.Car == null) { a.InCar = false; continue; }
                    if (a.Body != null)
                    {
                        a.Body.transform.position = a.Car.SeatPosition - Vector3.up * 0.55f;
                        a.Body.transform.rotation = Quaternion.LookRotation(a.Car.transform.forward);
                    }
                    // если игрок выбежал — выходим и бежим за ним
                    if (g.PlayerCar == null)
                    {
                        a.InCar = false;
                        a.Car.Ai.Mode = AiMode.Parked;
                        if (a.Body != null)
                        {
                            a.Body.SetVisible(true);
                            a.Body.transform.position = a.Car.ExitPosition + Vector3.up * 0.1f;
                        }
                    }
                    continue;
                }

                MoveTowards(a, playerPos, 5.8f, dt);
            }

            // попытка задержания
            if (!Arresting && arrestCooldown <= 0f)
            {
                for (int i = 0; i < agents.Count; i++)
                {
                    var a = agents[i];
                    if (a == null || a.InCar) continue;
                    float d = Vector3.Distance(a.transform.position, playerPos);
                    if (g.PlayerCar != null)
                    {
                        if (d < 3.8f && g.PlayerCar.SpeedKph < 45f)
                        {
                            StartCoroutine(ArrestSequence(g.PlayerCar, a));
                            return;
                        }
                    }
                    else if (d < 2.6f)
                    {
                        StartCoroutine(ArrestSequence(null, a));
                        return;
                    }
                }
                // машина ФСБ перекрывает дорогу
                if (g.PlayerCar != null)
                {
                    for (int i = 0; i < cars.Count; i++)
                    {
                        var c = cars[i];
                        if (c == null || c.Ai == null || c.Ai.Mode == AiMode.Parked) continue;
                        float d = Vector3.Distance(c.transform.position, g.PlayerCar.transform.position);
                        if (d < 9.5f && g.PlayerCar.SpeedKph < 45f)
                        {
                            StartCoroutine(ArrestSequence(g.PlayerCar, null));
                            return;
                        }
                    }
                }
            }
        }

        void UpdateAgentsPatrol()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < agents.Count; i++)
            {
                var a = agents[i];
                if (a == null) continue;
                if (a.InCar) { a.InCar = false; if (a.Body != null) a.Body.SetVisible(true); }
                if (a.Car != null && a.Car.Ai != null && a.Car.Ai.Mode != AiMode.Parked)
                {
                    a.Car.Ai.Mode = AiMode.Parked;
                    a.Car.StopInput();
                }
            }
        }

        void UpdateAgentsIdle()
        {
            for (int i = 0; i < agents.Count; i++)
            {
                var a = agents[i];
                if (a == null) continue;
                if (a.InCar && a.Car != null)
                {
                    a.Car.Ai.Mode = AiMode.Parked;
                    a.InCar = false;
                }
            }
        }

        void MoveTowards(FsbAgent a, Vector3 target, float speed, float dt)
        {
            if (a.Body == null) return;
            Vector3 pos = a.transform.position;
            Vector3 dir = target - pos;
            dir.y = 0f;
            float dist = dir.magnitude;
            if (dist < 0.35f)
            {
                a.Body.Speed = 0f;
                return;
            }
            dir /= dist;

            RaycastHit hit;
            if (Physics.SphereCast(pos + Vector3.up * 0.9f, 0.3f, dir, out hit, 0.9f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && hit.collider.transform.root != a.transform.root)
                    dir = Vector3.Cross(dir, Vector3.up) * (rnd.Next(2) == 0 ? 1f : -1f);
            }

            Vector3 next = pos + dir * speed * dt;
            if (Physics.Raycast(next + Vector3.up * 2f, Vector3.down, out hit, 5f, ~0, QueryTriggerInteraction.Ignore))
                next.y = hit.point.y;
            a.transform.position = next;
            a.transform.rotation = Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(dir), dt * 9f);
            a.Body.Speed = speed;
            a.Body.Running = speed > 4f;
        }

        // ─────────────────────────────────────────────────────────── задержание

        IEnumerator ArrestSequence(CarControl playerCar, FsbAgent agent)
        {
            var g = Game.I;
            Arresting = true;
            g.Cinematic = true;
            g.CutsceneFocus = playerCar != null ? playerCar.transform : (agent != null ? agent.transform : g.Player.transform);

            if (playerCar != null)
            {
                playerCar.SetPlayerDriven(false);
                playerCar.StopInput();
            }
            if (agent != null && agent.Body != null)
            {
                agent.Body.Speed = 0f;
                agent.Body.Punch();
            }

            g.Notify.Sequence("ФСБ", new string[]
            {
                "Стоять! ФСБ! Глуши мотор!",
                "Руки на руль. Медленно, без резких движений."
            }, 2.2f);
            yield return new WaitForSeconds(2.4f);

            // вытаскивают через окно
            Vector3 exitPos;
            if (playerCar != null)
            {
                exitPos = playerCar.ExitPosition + Vector3.up * 0.15f;
                g.Player.ExitCar(true);
                g.Player.transform.position = playerCar.SeatPosition;
                g.Notify.Show("Вас вытащили через окно", 2.5f, new Color(1f, 0.5f, 0.4f));
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime * 2.5f;
                    g.Player.transform.position = Vector3.Lerp(playerCar.SeatPosition, exitPos, Mathf.Clamp01(t));
                    yield return null;
                }
                g.Player.transform.position = exitPos;
            }
            else
            {
                exitPos = g.Player.transform.position;
            }

            // агент встаёт рядом
            if (agent != null)
            {
                Vector3 side = exitPos + (g.Player.transform.right * 0.9f);
                agent.transform.position = new Vector3(side.x, exitPos.y, side.z);
                agent.transform.rotation = Quaternion.LookRotation(g.Player.transform.position - agent.transform.position);
            }

            g.Notify.Sequence("ФСБ", new string[]
            {
                "Так. Документы. Фамилия?",
                "Понятно. Нарушение зафиксировано, протокол составлен.",
                "Задерживаетесь. Проедем в отдел, посидишь в КПЗ."
            }, 2.6f);
            yield return new WaitForSeconds(8.2f);

            // сажают в машину ФСБ и реально везут в КПЗ
            CarControl transport = null;
            for (int i = 0; i < cars.Count; i++)
            {
                if (cars[i] != null) { transport = cars[i]; break; }
            }

            if (transport != null)
            {
                if (agent != null)
                {
                    agent.InCar = true;
                    if (agent.Body != null) agent.Body.SetVisible(false);
                }
                if (g.Player.Body != null) g.Player.Body.SetVisible(false);
                if (g.Player.Cc != null) g.Player.Cc.enabled = false;

                Vector3 drop = world != null ? world.KpkDoor : g.Player.transform.position;
                var ai = transport.Ai;
                if (ai != null)
                {
                    ai.Mode = AiMode.Traffic;
                    ai.Route = new List<Vector3>();
                    ai.Route.Add(drop + new Vector3(0f, 0f, 4f));
                    ai.RouteIndex = 0;
                    ai.Loop = false;
                    ai.CruiseSpeed = 13f;
                }
                g.CutsceneFocus = transport.transform;
                g.Notify.Show("Вас везут в КПЗ...", 4f, new Color(0.8f, 0.85f, 1f));
                Sound.PlaySfx(Sfx.Siren, 0.4f);

                float rideTime = 0f;
                while (rideTime < 35f)
                {
                    rideTime += Time.deltaTime;
                    g.Player.transform.position = transport.SeatPosition - Vector3.up * 0.15f;
                    if (world != null && Vector3.Distance(transport.transform.position, world.KpkDoor) < 15f) break;
                    yield return null;
                }

                if (g.Player.Body != null) g.Player.Body.SetVisible(true);
                if (g.Player.Cc != null) g.Player.Cc.enabled = true;
            }
            else
            {
                g.Notify.Show("Вас везут в КПЗ...", 3f, new Color(0.8f, 0.85f, 1f));
                yield return new WaitForSeconds(2f);
            }

            if (g.Hud != null) g.Hud.FadeTo(1f);
            yield return new WaitForSeconds(1.8f);

            StandDown();
            g.Cinematic = false;
            g.CutsceneFocus = null;
            Arresting = false;
            arrestCooldown = 8f;

            if (g.Jail != null) g.Jail.SendToJail();

            yield return new WaitForSeconds(0.6f);
            if (g.Hud != null) g.Hud.FadeTo(0f);
        }
    }
}
