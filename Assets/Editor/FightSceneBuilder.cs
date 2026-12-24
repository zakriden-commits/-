using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Nurmadog
{
    /// <summary>
    /// Строит сцену боя на базе greybox: ground, ортогональная камера (side-on)
    /// и два бойца (Player слева, Opponent справа) с Fighter.
    /// Модели заменяются на Этапе 6.
    /// Меню: Nurmadog → Создать сцену боя
    /// </summary>
    public static class FightSceneBuilder
    {
        private const string FightScenePath = "Assets/Scenes/Fight.unity";
        private const string MaterialDir = "Assets/Art/Materials";
        private const string PlayerBodyMaterialPath = MaterialDir + "/Greybox_Player.mat";
        private const string PlayerHeadMaterialPath = MaterialDir + "/Greybox_PlayerHead.mat";
        private const string OpponentBodyMaterialPath = MaterialDir + "/Greybox_Opponent.mat";
        private const string OpponentHeadMaterialPath = MaterialDir + "/Greybox_OpponentHead.mat";

        private static readonly Color PlayerColor = new Color(0.27f, 0.49f, 0.96f); // синий
        private static readonly Color OpponentColor = new Color(0.98f, 0.36f, 0.27f); // красный

        private static readonly Color PlayerHeadColor = PlayerColor.Lerp(Color.white, 0.55f);
        private static readonly Color OpponentHeadColor = OpponentColor.Lerp(Color.white, 0.55f);

        [MenuItem("Nurmadog/Создать сцену боя", false, 12)]
        public static void BuildFightScene()
        {
            if (File.Exists(FightScenePath) &&
                !EditorUtility.DisplayDialog(
                    "Nurmadog",
                    "Сцена " + FightScenePath + " уже существует. Перезаписать?",
                    "Перезаписать", "Отмена"))
            {
                return;
            }

            if (File.Exists(FightScenePath))
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(FightScenePath) != null)
                {
                    AssetDatabase.DeleteAsset(FightScenePath);
                }
                else
                {
                    File.Delete(FightScenePath);
                }
            }

            EnsureFolder("Assets/Art/Materials");

            EditorSceneManager.NewScene();
            RemoveDefaultSceneObjects();
            CreateDirectionalLight();

            var camera = CreateCamera();
            var player = CreateGreyboxFighter("Player", new Vector3(-1.4f, 0f, 0f), PlayerColor, PlayerHeadColor, true);
            var opponent = CreateGreyboxFighter("Opponent", new Vector3(1.4f, 0f, 0f), OpponentColor, OpponentHeadColor, false);

            var playerFighter = player.GetComponent<Fighter>();
            var opponentFighter = opponent.GetComponent<Fighter>();

            playerFighter.SetOpponent(opponentFighter);
            opponentFighter.SetOpponent(playerFighter);

            var fightCam = camera.GetComponent<FightCamera>();
            if (fightCam != null)
            {
                fightCam.SetTargets(playerFighter, opponentFighter);
            }

            // Бот управляет opponent (средний уровень; параметры в BotController)
            if (opponent.GetComponent<BotController>() == null)
            {
                opponent.AddComponent<BotController>();
            }

            // Greybox office (placeholder until final models)
            OfficeBuilder.BuildOfficeEnvironment();

            // AudioManager (загрузит клипы из Resources/Audio/)
            CreateAudioManager();

            // HUD (HP + стамина, без надписей)
            HudBuilder.BuildHud();

            // Рунды: нокаут/счёт/таймер
            RoundBuilder.BuildRoundSystem();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, FightScenePath);

            AddSceneToBuildSettings(FightScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"[Nurmadog] Сцена боя создана: {FightScenePath}\n" +
                      "  Player  слева (A/D, атаки 1-6, Space — подъём из нокдауна)\n" +
                      "  Opponent справа (бот — средний уровень)\n" +
                      "  HUD HP + стамина | Раунды/счёт/нокаут (Stage 4)\n" +
                      "  Greybox-материалы: Assets/Art/Materials/Greybox_*.mat");
        }

        private static void CreateDirectionalLight()
        {
            var existing = Object.FindObjectOfType<Light>();
            if (existing != null) return;

            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.0f;
            light.color = Color.white;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void CreateAudioManager()
        {
            var existing = Object.FindObjectOfType<AudioManager>();
            if (existing != null) return;

            var go = new GameObject("Audio");
            go.AddComponent<AudioManager>();
        }

        // ---------------- helpers ----------------

        /// <summary>NewScene() создаёт камеру и источник света по умолчанию — удаляем их.</summary>
        private static void RemoveDefaultSceneObjects()
        {
            var roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = roots.Length - 1; i >= 0; i--)
            {
                var root = roots[i];
                if (root == null) continue;
                if (root.GetComponent<Camera>() != null || root.GetComponent<Light>() != null)
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        private static void EnsureFolder(string relativePath)
        {
            if (AssetDatabase.IsValidFolder(relativePath)) return;
            var slash = relativePath.LastIndexOf('/');
            if (slash <= 0) return;
            var parent = relativePath.Substring(0, slash);
            var name = relativePath.Substring(slash + 1);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            if (!AssetDatabase.IsValidFolder(relativePath))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null) return;

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
            {
                if (s.path == scenePath) return;
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static Material GetOrCreateMaterial(string path, Color color)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null && existing.shader != null) return existing;

            var shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogError("[Nurmadog] Не удалось найти shader для greybox-материала: " + path);
                shader = Shader.Find("Legacy Shaders/Particles/Standard");
            }

            var mat = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void RebindGreyboxMaterial(GameObject obj, Material material)
        {
            var r = obj.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = material;
        }

        private static GameObject CreateCamera()
        {
            var camGo = new GameObject("Fight Camera");
            camGo.transform.position = new Vector3(0f, 1.2f, -4.6f);
            camGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2.6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.10f, 0.12f);
            cam.allowMSAA = true;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;

            var fightCam = camGo.AddComponent<FightCamera>();
            return camGo;
        }

        private static GameObject CreateGreyboxFighter(string name, Vector3 position, Color bodyColor, Color headColor, bool isPlayer)
        {
            var root = new GameObject(name);
            root.transform.position = position;

            var bodyMat = GetOrCreateMaterial(isPlayer ? PlayerBodyMaterialPath : OpponentBodyMaterialPath, bodyColor);
            var headMat = GetOrCreateMaterial(isPlayer ? PlayerHeadMaterialPath : OpponentHeadMaterialPath, headColor);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            body.transform.localScale = new Vector3(0.5f, 0.55f, 0.5f);
            RebindGreyboxMaterial(body, bodyMat);

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(root.transform);
            head.transform.localPosition = new Vector3(0f, 1.28f, 0.10f);
            head.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);
            RebindGreyboxMaterial(head, headMat);

            var fighter = root.AddComponent<Fighter>();
            fighter.IsPlayerControlled = isPlayer;

            return root;
        }
    }
}
