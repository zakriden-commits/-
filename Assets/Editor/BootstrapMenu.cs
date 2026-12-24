using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Nurmadog
{
    /// <summary>
    /// Настройка проекта по одному меню:
    ///  - создаёт нужную структуру папок в Assets/
    ///  - создаёт пустую сцену Assets/Scenes/Nurmadog.unity (Camera + Light)
    ///  - добавляет сцену в Build Settings
    ///  - валидирует сцену (нет битых ссылок на компоненты)
    ///
    /// Unity 2022.3 LTS, старый Input Manager (com.unity.inputsystem НЕ установлен).
    /// Код Editor-уровня лежит только в папке Assets/Editor (см. правила проекта).
    /// </summary>
    public static class BootstrapMenu
    {
        private const string ScenePath = "Assets/Scenes/Nurmadog.unity";
        private const string ExpectedUnityVersion = "2022.3.62f2";

        private static readonly string[] RequiredFolders =
        {
            "Assets/Scripts",
            "Assets/Editor",
            "Assets/Scenes",
            "Assets/Prefabs",
            "Assets/Animations",
            "Assets/Animator",
            "Assets/Materials",
            "Assets/Audio",
            "Assets/UI",
            "Assets/Art/Models",
            "Assets/Art/Textures",
            "Assets/Shaders",
            "Assets/Settings"
        };

        [MenuItem("Nurmadog/Bootstrap проекта", false, 10)]
        public static void Bootstrap()
        {
            WarnIfWrongUnityVersion();
            EnsureFolders();
            CreateEmptySceneIfMissing();
            AddSceneToBuildSettings();
            AssetDatabase.Refresh();
            Debug.Log("[Nurmadog] Bootstrap завершён: папки готовы, пустая сцена " + ScenePath +
                      " создана (Camera + Light). Проверьте: Nurmadog → Валидация сцены.");
        }

        [MenuItem("Nurmadog/Валидация сцены", false, 20)]
        public static void ValidateScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogWarning("[Nurmadog] Валидация: активная сцена невалидна. Сначала откройте Assets/Scenes/Nurmadog.unity.");
                return;
            }

            int components = 0;
            int nullComponents = 0;
            var roots = scene.GetRootGameObjects();

            foreach (var root in roots)
            {
                if (root == null)
                {
                    nullComponents++;
                    continue;
                }

                var children = root.GetComponentsInChildren<Component>(true);
                foreach (var component in children)
                {
                    if (component == null)
                        nullComponents++;
                    else
                        components++;
                }
            }

            int cameraCount = 0;
            var cameras = scene.GetRootGameObjects();
            foreach (var go in cameras)
            {
                if (go != null && go.GetComponent<Camera>() != null) cameraCount++;
            }

            Debug.Log($"[Nurmadog] Валидация сцены: {roots.Length} корневых объектов, " +
                      $"{components} компонентов, отсутствующих ссылок: {nullComponents}, " +
                      $"камер: {cameraCount}.");
            if (nullComponents == 0)
            {
                Debug.Log("[Nurmadog] Валидация: ошибок валидации нет.");
            }
            else
            {
                Debug.LogWarning("[Nurmadog] Валидация: есть отсутствующие ссылки на компоненты. Откройте сцену и проверьте Console.");
            }
        }

        [MenuItem("Nurmadog/Создать пустую сцену ещё раз", false, 30)]
        public static void RecreateEmptyScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null || File.Exists(ScenePath))
            {
                if (!EditorUtility.DisplayDialog(
                        "Nurmadog",
                        "Сцена " + ScenePath + " уже существует. Перезаписать?",
                        "Перезаписать", "Отмена"))
                {
                    return;
                }
                AssetDatabase.DeleteAsset(ScenePath);
            }

            EditorSceneManager.NewScene();
            EnsureMainCamera();
            EnsureDirectionalLight();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[Nurmadog] Сцена создана заново: " + ScenePath);
        }

        // ---------------- Вспомогательные методы ----------------

        private static void WarnIfWrongUnityVersion()
        {
            var current = Application.unityVersion;
            if (!current.StartsWith(ExpectedUnityVersion) && !current.StartsWith("2022.3"))
            {
                Debug.LogWarning($"[Nurmadog] Ожидалась Unity {ExpectedUnityVersion}, но запущено: {current}. " +
                                 "Запускайте проект именно в Unity 2022.3.62f2 LTS.");
            }
        }

        private static void EnsureFolders()
        {
            foreach (var folder in RequiredFolders)
            {
                CreateFolderRecursive(folder);
            }
            AssetDatabase.Refresh();
        }

        private static void CreateFolderRecursive(string relativePath)
        {
            if (AssetDatabase.IsValidFolder(relativePath))
            {
                return;
            }

            var slash = relativePath.LastIndexOf('/');
            if (slash <= 0)
            {
                return; // не поддерживаемые корневые папки — игнорируем
            }

            var parent = relativePath.Substring(0, slash);
            var name = relativePath.Substring(slash + 1);

            if (!AssetDatabase.IsValidFolder(parent))
            {
                CreateFolderRecursive(parent);
            }

            if (!AssetDatabase.IsValidFolder(relativePath))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void CreateEmptySceneIfMissing()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null || File.Exists(ScenePath))
            {
                Debug.Log("[Nurmadog] Сцена уже существует: " + ScenePath + " — не перезаписываю.");
                return;
            }

            EditorSceneManager.NewScene();
            EnsureMainCamera();
            EnsureDirectionalLight();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Nurmadog] Создана пустая сцена: " + ScenePath);
        }

        private static void EnsureMainCamera()
        {
            if (Object.FindObjectsOfType<Camera>().Length > 0)
            {
                return;
            }

            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }

        private static void EnsureDirectionalLight()
        {
            if (Object.FindObjectsOfType<Light>().Length > 0)
            {
                return;
            }

            var go = new GameObject("Directional Light");
            go.AddComponent<Light>();
            go.GetComponent<Light>().type = LightType.Directional;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void AddSceneToBuildSettings()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogWarning("[Nurmadog] Сцена не найдена по пути " + ScenePath + " — Build Settings не обновлён.");
                return;
            }

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var scene in scenes)
            {
                if (scene.path == ScenePath)
                {
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
