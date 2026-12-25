using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ataginsk.EditorTools
{
    /// <summary>
    /// Меню Unity «Атагинск» + автонастройка при первом открытии проекта:
    /// создаёт сцену, прописывает её в Build Settings, ставит название игры.
    /// </summary>
    public static class AtaginskSetup
    {
        const string ScenePath = "Assets/Scenes/Ataginsk.unity";
        const string ProductName = "Атагинск";

        // ─────────────────────────────────────────────────── первый запуск

        [InitializeOnLoadMethod]
        static void AutoSetupOnLoad()
        {
            EditorApplication.delayCall += TryAutoSetup;
        }

        static int attempts;

        static void TryAutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                if (attempts++ < 60) EditorApplication.delayCall += TryAutoSetup;
                return;
            }
            attempts = 0;

            ApplyProjectSettings();

            var active = SceneManager.GetActiveScene();
            bool emptyScene = string.IsNullOrEmpty(active.path) && !active.isDirty;
            bool sceneExists = File.Exists(ScenePath);

            if (!sceneExists)
            {
                if (emptyScene)
                {
                    BuildScene();
                    Debug.Log("[Атагинск] Сцена создана и открыта. Нажмите Play — район соберётся сам.");
                }
                else
                {
                    Debug.Log("[Атагинск] Проект готов. Меню: Атагинск → Создать сцену района.");
                }
                return;
            }

            EnsureBuildSettings();
            if (emptyScene) EditorSceneManager.OpenScene(ScenePath);
        }

        static void ApplyProjectSettings()
        {
            if (PlayerSettings.productName == ProductName) return;

            PlayerSettings.companyName = "zakriden";
            PlayerSettings.productName = ProductName;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.usePlayerLog = true;
            Debug.Log("[Атагинск] Настройки игрока применены (название, разрешение окна).");
        }

        // ─────────────────────────────────────────────────── меню

        [MenuItem("Атагинск/Создать сцену района", false, 1)]
        public static void CreateScene()
        {
            BuildScene();
        }

        [MenuItem("Атагинск/Открыть сцену района", false, 2)]
        public static void OpenScene()
        {
            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else BuildScene();
        }

        static void BuildScene()
        {
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var go = new GameObject("AtaginskBootstrap");
            go.AddComponent<GameBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildSettings();

            Debug.Log("[Атагинск] Сцена создана: " + ScenePath + ". Нажмите Play — район соберётся автоматически.");
        }

        static void EnsureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
                if (scenes[i].path == ScenePath) return;

            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        [MenuItem("Атагинск/Настроить проект под игру", false, 10)]
        public static void SetupProject()
        {
            ApplyProjectSettings();
            if (!File.Exists(ScenePath)) BuildScene();
            else EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            CheckSettings();
        }

        [MenuItem("Атагинск/Проверить настройки проекта", false, 20)]
        public static void CheckSettings()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("──── АТАГИНСК · ПРОВЕРКА ────");
            sb.AppendLine("Версия Unity: " + Application.unityVersion);
            sb.AppendLine("Название проекта: " + PlayerSettings.productName);
            sb.AppendLine("Цветовое пространство: " + PlayerSettings.colorSpace);
            sb.AppendLine("Рендер-пайплайн: " + (GraphicsSettings.defaultRenderPipeline == null ? "Built-in (то, что нужно)" : "SRP (URP/HDRP) — проект рассчитан на Built-in!"));
            sb.AppendLine("Сцена района: " + (File.Exists(ScenePath) ? "есть" : "НЕТ — меню Атагинск → Создать сцену района"));

            int inputMode = -1;
            try
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets != null && assets.Length > 0)
                {
                    var so = new SerializedObject(assets[0]);
                    var prop = so.FindProperty("activeInputHandler");
                    if (prop != null) inputMode = prop.intValue;
                }
            }
            catch { }

            string inputText = inputMode == 0 ? "Input Manager (old) — отлично"
                             : inputMode == 1 ? "Input System (new) — игра использует старый Input, переключите на Both или Old!"
                             : inputMode == 2 ? "Both — отлично"
                             : "неизвестно";
            sb.AppendLine("Active Input Handling: " + inputText);

            string[] needed = { "Horizontal", "Vertical", "Mouse X", "Mouse Y" };
            var found = new HashSet<string>();
            try
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
                if (assets != null && assets.Length > 0)
                {
                    var so = new SerializedObject(assets[0]);
                    var axes = so.FindProperty("m_Axes");
                    if (axes != null)
                    {
                        for (int i = 0; i < axes.arraySize; i++)
                        {
                            var nameProp = axes.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name");
                            if (nameProp != null) found.Add(nameProp.stringValue);
                        }
                    }
                }
            }
            catch { }

            foreach (var n in needed)
                sb.AppendLine("Ось ввода «" + n + "»: " + (found.Contains(n) ? "есть" : "НЕТ — добавьте в Edit → Project Settings → Input Manager"));

            sb.AppendLine("Пакеты: используются только стандартные средства Unity 2022.3 (Built-in RP).");
            sb.AppendLine("──────────────────────────────");
            Debug.Log(sb.ToString());
        }
    }
}
