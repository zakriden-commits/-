using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ataginsk.EditorTools
{
    /// <summary>Меню Unity: быстрый старт игры и проверка настроек проекта.</summary>
    public static class AtaginskSetup
    {
        const string ScenePath = "Assets/Scenes/Ataginsk.unity";

        [MenuItem("Атагинск/Создать сцену района", false, 1)]
        public static void CreateScene()
        {
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var go = new GameObject("AtaginskBootstrap");
            go.AddComponent<GameBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool exists = false;
            for (int i = 0; i < scenes.Count; i++) if (scenes[i].path == ScenePath) exists = true;
            if (!exists)
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            Debug.Log("[Атагинск] Сцена создана: " + ScenePath + ". Нажмите Play — район соберётся автоматически.");
        }

        [MenuItem("Атагинск/Открыть сцену района", false, 2)]
        public static void OpenScene()
        {
            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else CreateScene();
        }

        [MenuItem("Атагинск/Проверить настройки проекта", false, 20)]
        public static void CheckSettings()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("──── АТАГИНСК · ПРОВЕРКА ────");
            sb.AppendLine("Версия Unity: " + Application.unityVersion);
            sb.AppendLine("Цветовое пространство: " + PlayerSettings.colorSpace);
            sb.AppendLine("Рендер-пайплайн: " + (GraphicsSettings.defaultRenderPipeline == null ? "Built-in (то, что нужно)" : "SRP (URP/HDRP) — проект рассчитан на Built-in!"));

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
