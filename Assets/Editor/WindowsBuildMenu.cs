using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Nurmadog
{
    /// <summary>
    /// Этап 8: сборка под Windows (x64).
    /// Меню: Nurmadog → Собрать под Windows
    /// </summary>
    public static class WindowsBuildMenu
    {
        private const string MainMenuScene = "Assets/Scenes/MainMenu.unity";

        [MenuItem("Nurmadog/Собрать под Windows", false, 18)]
        public static void BuildForWindows()
        {
            // --- 1. валидация: сцены должны существовать и быть в Build Settings
            var scenes = CollectBuildScenes();
            if (scenes == null) return; // ошибка уже показана

            // --- 2. выходной файл
            var outputRoot = Path.Combine(Application.dataPath, "..", "Builds", "Nurmadog-Windows");
            var exePath = Path.Combine(outputRoot, "Nurmadog.exe");
            if (File.Exists(exePath) &&
                !EditorUtility.DisplayDialog("Nurmadog — сборка",
                                             "Файл уже существует:\n" + exePath + "\nПерезаписать?",
                                             "Перезаписать", "Отмена"))
            {
                return;
            }

            if (!EditorUtility.DisplayDialog("Nurmadog — сборка",
                                             "Собрать Nurmadog для Windows x64?\n\nСцены (порядок): " + string.Join(", ", GetPaths(scenes)) +
                                             "\n\nСборка может занять несколько минут.",
                                             "Собрать", "Отмена"))
            {
                return;
            }

            // --- 3. переключаем активную целевую платформу на Windows x64
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);

            Directory.CreateDirectory(Path.GetDirectoryName(exePath));

            // --- 4. сборка
            Debug.Log("[Nurmadog] Начинаю сборку под Windows: " + exePath);
            var buildOptions = BuildOptions.Development; // не ReRelease — для персонального проекта это удобнее
            var report = BuildPipeline.BuildPlayer(scenes, exePath, BuildTarget.StandaloneWindows64, buildOptions);

            if (report.summary.result == BuildResult.Succeeded)
            {
                var size = new FileInfo(exePath).Length;
                Debug.Log("[Nurmadog] Сборка под Windows успешна: " + exePath +
                          "\n  Размер: " + FormatSize(size) +
                          "\n  Сообщений предупреждений: " + report.summary.totalWarnings +
                          "\n  Времени: " + report.summary.totalTime.TotalSeconds.ToString("F1") + "с");
                EditorUtility.DisplayDialog("Nurmadog — сборка",
                                             "Сборка завершена успешно!\n\n" + exePath,
                                             "Готово");
            }
            else
            {
                Debug.LogError("[Nurmadog] Сборка завершилась с ошибкой: " + report.summary.result +
                               "\n  Ошибок: " + report.summary.totalErrors +
                               "\n  Предупреждений: " + report.summary.totalWarnings);
                foreach (var step in report.steps)
                {
                    foreach (var msg in step.messages)
                    {
                        if (msg.type == LogType.Error)
                            Debug.LogError($"[{step.name}] {msg.content}");
                    }
                }
                EditorUtility.DisplayDialog("Nurmadog — сборка",
                                             "Сборка завершилась с ошибкой: " + report.summary.result +
                                             "\nСмотрите Console для подробностей.",
                                             "Закрыть");
            }
        }

        // ---------- helpers ----------

        private static string[] GetPaths(EditorBuildSettingsScene[] scenes)
        {
            var result = new string[scenes.Length];
            for (int i = 0; i < scenes.Length; i++) result[i] = Path.GetFileName(scenes[i].path);
            return result;
        }

        private static EditorBuildSettingsScene[] CollectBuildScenes()
        {
            // все включённые сцены из Build Settings, MainMenu принудительно первая
            var scenes = new List<EditorBuildSettingsScene>();
            var enabled = new List<EditorBuildSettingsScene>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled) enabled.Add(s);
            }

            if (enabled.Count == 0)
            {
                EditorUtility.DisplayDialog("Nurmadog — сборка",
                                             "В Build Settings нет включённых сцен.\nСначала создайте сцены через меню Nurmadog → Создать ...",
                                             "OK");
                return null;
            }

            // MainMenu первым, затем Story, Fight, остальные — остальные потом
            var wanted = new[] { MainMenuScene };
            foreach (var path in wanted)
            {
                foreach (var s in enabled)
                {
                    if (s.path == path && !scenes.Exists(x => x.path == s.path))
                        scenes.Add(s);
                }
            }
            foreach (var s in enabled)
            {
                if (scenes.Exists(x => x.path == s.path)) continue;
                scenes.Add(s);
            }

            if (!scenes.Exists(s => s.path == MainMenuScene))
            {
                EditorUtility.DisplayDialog("Nurmadog — сборка",
                                             "MainMenu.unity отсутствует или не включён в Build Settings.\nСборка отменена.",
                                             "OK");
                return null;
            }

            return scenes.ToArray();
        }

        private static string FormatSize(long bytes)
        {
            const double mb = 1024.0 * 1024.0;
            return $"{bytes / mb:F1} МБ";
        }
    }
}
