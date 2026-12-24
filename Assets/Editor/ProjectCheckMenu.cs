using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace Nurmadog
{
    /// <summary>
    /// Этап 8: полная проверка проекта — версия, папки, сцены,
    /// build-порядок, пакеты, звуковые ресурсы, синтаксис.
    /// Меню: Nurmadog → Полная проверка проекта
    /// </summary>
    public static class ProjectCheckMenu
    {
        private const int MenuOrder = 17;

        private static readonly string[] RequiredFolders =
        {
            "Assets/Scripts", "Assets/Editor", "Assets/Scenes", "Assets/Prefabs",
            "Assets/Animations", "Assets/Animator", "Assets/Materials", "Assets/Audio",
            "Assets/UI", "Assets/Art/Models", "Assets/Art/Textures",
            "Assets/Shaders", "Assets/Settings"
        };

        private static readonly string[] RequiredScenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Story.unity",
            "Assets/Scenes/Fight.unity"
        };

        [MenuItem("Nurmadog/Полная проверка проекта", false, MenuOrder)]
        public static void RunFullCheck()
        {
            ValidateUnityVersion();
            ValidateFolders();
            ValidateScenes();
            ValidateBuildOrder();
            ValidateManifest();
            ValidateAudioResources();
            ValidateScriptSyntax();
            Debug.Log("[Nurmadog] Полная проверка пройдена — см. список PASS/FAIL в Console.");
        }

        // ---------- checks ----------

        private static void ValidateUnityVersion()
        {
            var versionFile = "ProjectSettings/ProjectVersion.txt";
            if (!File.Exists(versionFile))
            {
                Log("FAIL", "ProjectVersion.txt отсутствует");
                return;
            }
            var content = File.ReadAllText(versionFile);
            if (content.Contains("2022.3"))
            {
                Log("PASS", $"Unity версия: {ExtractVersion(content)}");
            }
            else
            {
                Log("FAIL", "ProjectVersion.txt не содержит 2022.3 — " + content.Trim());
            }
        }

        private static string ExtractVersion(string content)
        {
            var line = content.Split('\n')[0];
            var idx = line.IndexOf(':');
            return idx < 0 ? line.Trim() : line.Substring(idx + 1).Trim();
        }

        private static void ValidateFolders()
        {
            int ok = 0;
            foreach (var folder in RequiredFolders)
            {
                if (AssetDatabase.IsValidFolder(folder)) ok++;
                else Log("FAIL", $"Папка отсутствует: {folder}");
            }
            if (ok == RequiredFolders.Length)
                Log("PASS", $"Все папки структуры на месте ({ok}/{RequiredFolders.Length})");
            else
                Log("WARN", $"Папки: {ok}/{RequiredFolders.Length}");
        }

        private static void ValidateScenes()
        {
            int found = 0;
            foreach (var scenePath in RequiredScenes)
            {
                var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
                if (asset != null) found++;
                else
                    Log("FAIL", $"Сцена отсутствует: {scenePath}");
            }
            if (found == RequiredScenes.Length)
                Log("PASS", $"Сцены найдены ({found}/{RequiredScenes.Length})");
            else
                Log("WARN", $"Сцены: {found}/{RequiredScenes.Length} — создайте через меню Nurmadog → Создать ...");
        }

        private static void ValidateBuildOrder()
        {
            var scenes = EditorBuildSettings.scenes;
            if (scenes == null || scenes.Length == 0)
            {
                Log("WARN", "В Build Settings нет сцен — проекту потребуется первая сборка");
                return;
            }
            int enabled = 0;
            string mainMenu = "Assets/Scenes/MainMenu.unity";
            bool mainMenuFirst = false;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].enabled)
                {
                    enabled++;
                    if (i == 0 && scenes[i].path == mainMenu) mainMenuFirst = true;
                }
            }
            if (enabled >= RequiredScenes.Length && mainMenuFirst)
                Log("PASS", $"Build Settings: {enabled} сцен(ов), MainMenu первым");
            else if (enabled >= RequiredScenes.Length)
                Log("FAIL", "Build Settings: MainMenu должна быть первой сценой");
            else
                Log("WARN", $"Build Settings: {enabled} сцен(ов) — требуется минимум {RequiredScenes.Length}");
        }

        private static void ValidateManifest()
        {
            var manifest = "Packages/manifest.json";
            if (!File.Exists(manifest))
            {
                Log("FAIL", "Packages/manifest.json отсутствует");
                return;
            }
            var content = File.ReadAllText(manifest);
            if (content.Contains("com.unity.inputsystem"))
            {
                Log("FAIL", "manifest.json содержит com.unity.inputsystem — запрещено правилами проекта");
                return;
            }
            Log("PASS", "manifest.json — без com.unity.inputsystem (старый Input Manager)");
        }

        private static void ValidateAudioResources()
        {
            var audioDir = "Assets/Resources/Audio";
            if (!Directory.Exists(audioDir))
            {
                Log("FAIL", "Папка Resources/Audio отсутствует");
                return;
            }
            int count = 0;
            foreach (var file in Directory.GetFiles(audioDir, "*.ogg")) count++;
            if (count == 0)
                Log("WARN", "Нет звуковых файлов (.ogg) в Resources/Audio — игра продолжится без звуков, убедитесь, что это ожидается");
            else
                Log("PASS", $"Найдено звуковых файлов: {count} (целевое — 7: whoosh, hit_light, hit_heavy, breathe_loop, knockdown_thud, gong_start, gong_end)");
        }

        private static void ValidateScriptSyntax()
        {
            var roots = new[] { "Assets/Scripts", "Assets/Editor" };
            int total = 0, balanced = 0;
            foreach (var root in roots)
            {
                if (!Directory.Exists(root)) continue;
                foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
                {
                    total++;
                    var content = File.ReadAllText(file);
                    if (Balanced(content)) balanced++;
                    else Log("FAIL", $"Не сбалансированы скобки в файле: {file}");
                }
            }
            if (total == 0) Log("FAIL", "Нет .cs файлов");
            else if (balanced == total) Log("PASS", $"Синтаксис: фигурные скобки сбалансированы ({balanced}/{total})");
            else Log("FAIL", $"Синтаксис: сбалансировано {balanced}/{total}");
        }

        private static bool Balanced(string content)
        {
            int braces = 0, parens = 0, brackets = 0;
            foreach (var c in content)
            {
                if (c == '{') braces++;
                else if (c == '}') braces--;
                else if (c == '(') parens++;
                else if (c == ')') parens--;
                else if (c == '[') brackets++;
                else if (c == ']') brackets--;
                if (braces < 0 || parens < 0 || brackets < 0) return false;
            }
            return braces == 0 && parens == 0 && brackets == 0;
        }

        private static void Log(string status, string message)
        {
            var prefix = status == "PASS" ? "[PASS]" : status == "WARN" ? "[WARN]" : "[FAIL]";
            if (status == "FAIL") Debug.LogError($"Nurmadog Check {prefix} {message}");
            else if (status == "WARN") Debug.LogWarning($"Nurmadog Check {prefix} {message}");
            else Debug.Log($"Nurmadog Check {prefix} {message}");
        }
    }
}
