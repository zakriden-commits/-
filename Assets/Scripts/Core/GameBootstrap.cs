using UnityEngine;

namespace Ataginsk
{
    /// <summary>
    /// Точка входа. Сама собирает район, игрока, машины, НПС и системы.
    /// Работает в любой сцене: нажмите Play — и игра начнётся у Атагинского вокзала.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        public static bool Built;

        /// <summary>Один упавший шаг не должен оставлять игрока в пустой сцене.</summary>
        public static void Safe(string step, System.Action action)
        {
            try
            {
                action();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Атагинск] Сбой на шаге «" + step + "» — район продолжит собираться.\n" + e);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (Built) return;
            if (FindObjectOfType<GameBootstrap>() != null) return;
            var go = new GameObject("AtaginskBootstrap");
            go.AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            if (Built)
            {
                Destroy(gameObject);
                return;
            }
            Built = true;

            Application.targetFrameRate = 60;
            Physics.gravity = new Vector3(0f, -20f, 0f);

            Safe("окружение", SetupEnvironment);
            Camera cam = SetupCamera();

            var gameGo = new GameObject("Game");
            var g = gameGo.AddComponent<Game>();
            g.Notify = gameGo.AddComponent<Notify>();
            g.Hud = gameGo.AddComponent<Hud>();
            g.Phone = gameGo.AddComponent<PhoneUI>();
            g.Jobs = gameGo.AddComponent<JobSystem>();
            g.Fsb = gameGo.AddComponent<FsbSystem>();
            g.Jail = gameGo.AddComponent<JailSystem>();
            gameGo.AddComponent<Sound>();

            WorldData world = null;
            Safe("район", () => { world = WorldBuilder.Build(gameGo.transform); });
            g.World = world;
            if (world == null)
            {
                Debug.LogError("[Атагинск] Район не построен — смотрите ошибку выше.");
                return;
            }

            Safe("игрок", () => BuildPlayer(g, world));
            Safe("камера", () => BuildCameras(g, cam, world));
            Safe("техника", () => SpawnJobsVehicles(g, world));
            Safe("ФСБ", () => g.Fsb.Setup(world));
            Safe("КПЗ", () => g.Jail.Setup(world));
            Safe("работы", () => g.Jobs.Setup(world));
            Safe("пешеходы", () => SpawnPedestrians(world));
            Safe("трафик", () => SpawnTraffic(world));

            Safe("вступление", () => Intro(g, world));
        }

        // ─────────────────────────────────────────────────────────── окружение

        void SetupEnvironment()
        {
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 170f;
            QualitySettings.antiAliasing = 4;
            QualitySettings.vSyncCount = 0;

            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                sky.name = "AtaginskSky";
                sky.SetFloat("_SunSize", 0.05f);
                sky.SetFloat("_SunSizeConvergence", 5f);
                sky.SetFloat("_AtmosphereThickness", 1.05f);
                sky.SetColor("_SkyTint", new Color(0.52f, 0.66f, 0.86f));
                sky.SetColor("_GroundColor", new Color(0.42f, 0.42f, 0.40f));
                sky.SetFloat("_Exposure", 1.2f);
                RenderSettings.skybox = sky;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.15f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.70f, 0.76f, 0.84f);
            RenderSettings.fogStartDistance = 140f;
            RenderSettings.fogEndDistance = 430f;

            // солнце
            Light sun = null;
            var lights = FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) { sun = lights[i]; break; }
            }
            if (sun == null)
            {
                var sunGo = new GameObject("Sun");
                sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != sun) Destroy(lights[i].gameObject);
            }
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            sun.color = new Color(1f, 0.96f, 0.87f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;
        }

        Camera SetupCamera()
        {
            Camera cam = Camera.main;
            var all = FindObjectsOfType<Camera>();
            if (cam == null && all.Length > 0) cam = all[0];
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != cam) Destroy(all[i].gameObject);
            }
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            var listeners = FindObjectsOfType<AudioListener>();
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i].gameObject != cam.gameObject) Destroy(listeners[i]);
            }
            cam.farClipPlane = 600f;
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 62f;
            cam.clearFlags = CameraClearFlags.Skybox;
            return cam;
        }

        void BuildCameras(Game g, Camera cam, WorldData world)
        {
            var rig = cam.GetComponent<CameraRig>();
            if (rig == null) rig = cam.gameObject.AddComponent<CameraRig>();
            rig.Cam = cam;
            rig.Yaw = 0f;
            g.Cam = rig;

            if (cam.GetComponent<PostFx>() == null) cam.gameObject.AddComponent<PostFx>();

            cam.transform.position = world.PlayerSpawn + new Vector3(0f, 3f, -6f);
            cam.transform.rotation = Quaternion.Euler(10f, 0f, 0f);
        }

        // ─────────────────────────────────────────────────────────── игрок

        void BuildPlayer(Game g, WorldData world)
        {
            var go = new GameObject("Player");
            go.transform.position = world.PlayerSpawn;

            var pc = go.AddComponent<PlayerController>();
            pc.Setup();
            g.Player = pc;

            go.AddComponent<PlayerCombat>();
            go.AddComponent<PlayerInteractor>();

            // стартовый инвентарь: немного денег и одна аптечка
            g.Money = 8000;
            g.Health = 100f;
            g.Medkits = 1;
        }

        // ─────────────────────────────────────────────────────────── техника

        void SpawnJobsVehicles(Game g, WorldData world)
        {
            // такси у вокзала
            var taxi = CarControl.Spawn(CarCatalog.Taxi(), world.TaxiRank, Quaternion.Euler(0f, 180f, 0f), world.Root);
            taxi.name = "Taxi_Station";

            // автобус №7
            var bus = CarControl.Spawn(CarCatalog.Bus(), world.BusPark, Quaternion.Euler(0f, 180f, 0f), world.Root);
            bus.name = "Bus_7";

            // пара машин у автосалона для атмосферы
            var demo1 = CarControl.Spawn(CarCatalog.Dealer[3], world.DealerParking + new Vector3(-14f, 0f, 4f), Quaternion.Euler(0f, 180f, 0f), world.Root);
            var demo2 = CarControl.Spawn(CarCatalog.Dealer[1], world.DealerParking + new Vector3(-8f, 0f, 4f), Quaternion.Euler(0f, 180f, 0f), world.Root);

            // «Мерседес» ФСБ уже создаёт FsbSystem
        }

        void SpawnPedestrians(WorldData world)
        {
            var parent = Art.Node("Pedestrians", world.Root, Vector3.zero).transform;
            var rnd = new System.Random(4242);
            int count = Mathf.Min(24, world.PedSpawns.Count);
            for (int i = 0; i < world.PedSpawns.Count && i < 24; i++)
            {
                Vector3 pos = world.PedSpawns[i] + new Vector3((float)rnd.NextDouble() * 3f - 1.5f, 0.2f, (float)rnd.NextDouble() * 3f - 1.5f);
                var h = Humanoid.Build(parent, pos, Outfit.Civilian, 1000 + i * 7);
                h.transform.rotation = Quaternion.Euler(0f, rnd.Next(360), 0f);
                var ped = h.gameObject.AddComponent<Pedestrian>();
                ped.Setup(h, 500 + i);
                ped.Radius = 10f + (float)rnd.NextDouble() * 8f;
                ped.Speed = 1.2f + (float)rnd.NextDouble() * 0.8f;
            }
        }

        void SpawnTraffic(WorldData world)
        {
            if (world.TrafficLoops.Count == 0) return;
            var parent = Art.Node("Traffic", world.Root, Vector3.zero).transform;
            var rnd = new System.Random(99);

            for (int loop = 0; loop < world.TrafficLoops.Count; loop++)
            {
                var route = world.TrafficLoops[loop];
                int carsOnLoop = loop == 0 ? 3 : 2;
                for (int c = 0; c < carsOnLoop; c++)
                {
                    var profile = CarCatalog.Dealer[rnd.Next(0, 5)].Copy();
                    profile.Color = new Color(0.2f + (float)rnd.NextDouble() * 0.7f,
                                              0.2f + (float)rnd.NextDouble() * 0.6f,
                                              0.25f + (float)rnd.NextDouble() * 0.6f);
                    Vector3 start = route[0] + new Vector3(c * 4f, 0f, c * 3f);
                    var car = CarControl.Spawn(profile, start + Vector3.up * 0.2f, Quaternion.identity, parent);
                    var ai = car.gameObject.AddComponent<CarAI>();
                    ai.Car = car;
                    ai.Mode = AiMode.Traffic;
                    ai.Route = route;
                    ai.RouteIndex = 1;
                    ai.CruiseSpeed = 8f + (float)rnd.NextDouble() * 4f;
                    ai.Loop = true;
                    car.Ai = ai;
                }
            }
        }

        // ─────────────────────────────────────────────────────────── вступление

        void Intro(Game g, WorldData world)
        {
            g.Notify.Sequence("Атагинск", new string[]
            {
                "Вот ты и дома. Атагинский вокзал, утро, запах солярки и шаурмы.",
                "Слева такси, справа автобус №7. Хочешь заработать — садись за руль и нажми E.",
                "В 24/7 продают телефон и SIM — без них F12 не откроется.",
                "И не зли ФСБ: первый раз простят, второй — уже погоня."
            }, 4.2f);
        }
    }
}
