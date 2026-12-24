using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Nurmadog
{
    /// <summary>
    /// Строит сцену сюжета Story.unity:
    /// - greybox офис (OfficeBuilder)
    /// - 3 серых 3D фигурки (Серый / Шрам / Судья, лежащий слева)
    /// - side-on кинематографическая камера
    /// - UI Canvas: имя / реплика / большой счёт / фейд-оверлей / кнопка пропуска
    /// Меню: Nurmadog → Создать сюжетную сцену (menu item №16)
    /// </summary>
    public static class StorySceneBuilder
    {
        private const string StoryScenePath = "Assets/Scenes/Story.unity";

        private static readonly Color SeriyColor  = new Color(0.30f, 0.47f, 0.92f); // голубой
        private static readonly Color ShramColor  = new Color(0.92f, 0.36f, 0.34f); // красный
        private static readonly Color JudgeColor  = new Color(0.22f, 0.18f, 0.16f); // тёмно-серый костюм

        [MenuItem("Nurmadog/Создать сюжетную сцену", false, 16)]
        public static void BuildStoryScene()
        {
            if (File.Exists(StoryScenePath) &&
                !EditorUtility.DisplayDialog("Nurmadog",
                    "Сцена " + StoryScenePath + " уже существует. Перезаписать?",
                    "Перезаписать", "Отмена"))
            {
                return;
            }

            if (File.Exists(StoryScenePath))
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(StoryScenePath) != null)
                    AssetDatabase.DeleteAsset(StoryScenePath);
                else
                    File.Delete(StoryScenePath);
            }

            EditorSceneManager.NewScene();
            RemoveDefaultSceneObjects();

            // камера и свет
            var cam = CreateCamera();
            CreateLight();

            // greybox офис — тот же, что в сцене боя
            OfficeBuilder.BuildOfficeEnvironment();

            // 3 серых персонажа
            var seriyRoot = CreateStoryCharacter("Seriy", new Vector3(-3.2f, 0f, 0f), SeriyColor, "Серый");
            var shramRoot = CreateStoryCharacter("Shram", new Vector3(3.2f, 0f, 0f), ShramColor, "Шрам");
            var judgeRoot = CreateStoryCharacter("Judge", new Vector3(0.45f, 0f, -0.4f), JudgeColor, "Судья");
            judgeRoot.gameObject.SetActive(false); // появляется в BeatJudgeAppears

            // EventSystem
            var eventRoot = new GameObject("EventSystem");
            eventRoot.AddComponent<EventSystem>();
            eventRoot.AddComponent<StandaloneInputModule>();

            // UI Canvas (поверх офиса)
            var canvasGo = CreateCanvas();
            var (nameText, msgText, countText, fadeImage, skipButton) = CreateUIElements(canvasGo.transform);

            var managerGO = new GameObject("StoryManager");
            var manager = managerGO.AddComponent<StoryManager>();
            manager.Bind(seriyRoot, shramRoot, judgeRoot, cam, nameText, msgText, countText, fadeImage, skipButton);

            // сохранение
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, StoryScenePath);
            AddSceneToBuildSettings(StoryScenePath);
            AssetDatabase.Refresh();

            Debug.Log("[Nurmadog] Сцена сюжета создана: " + StoryScenePath);
        }

        // ---------------- камера / свет / окружение ----------------

        private static Camera CreateCamera()
        {
            var camGo = new GameObject("Story Camera");
            camGo.transform.position = new Vector3(0f, 1.55f, -5.0f);
            camGo.transform.rotation = Quaternion.Euler(7f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 1.75f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.08f, 0.14f);
            cam.allowMSAA = true;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f;
            camGo.transform.LookAt(new Vector3(0f, 1.25f, 0f));
            return cam;
        }

        private static void CreateLight()
        {
            var lightGo = new GameObject("Story Light");
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.88f);
            light.intensity = 1.1f;
        }

        // ---------------- персонаж ----------------

        private static Transform CreateStoryCharacter(string name, Vector3 position, Color bodyColor, string label)
        {
            var root = new GameObject(name);
            root.transform.position = position;

            var bodyMat = GetOrCreateMaterial("Story_" + label + "_Body", bodyColor);
            var headMat = GetOrCreateMaterial("Story_" + label + "_Head", bodyColor.Lerp(Color.white, 0.45f));

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            body.transform.localScale = new Vector3(0.5f, 0.55f, 0.5f);
            Rebind(body, bodyMat);

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(root.transform);
            head.transform.localPosition = new Vector3(0f, 1.28f, 0.10f);
            head.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);
            Rebind(head, headMat);

            return root.transform;
        }

        // ---------------- UI Canvas ----------------

        private static GameObject CreateCanvas()
        {
            var canvasGo = new GameObject("StoryCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(null, false);
            var rt = (RectTransform)canvasGo.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.sizeDelta = Vector2.zero;

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            return canvasGo;
        }

        private static (Text name, Text msg, Text count, Image fade, Button skip) CreateUIElements(Transform canvasTransform)
        {
            // --- name text (top-left, 36pt)
            var nameGo = new GameObject("NameText", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(canvasTransform, false);
            var nameRT = nameGo.GetComponent<RectTransform>();
            nameRT.anchorMin = new Vector2(0f, 1f);
            nameRT.anchorMax = new Vector2(0f, 1f);
            nameRT.pivot = new Vector2(0f, 1f);
            nameRT.anchoredPosition = new Vector2(40f, -36f);
            nameRT.sizeDelta = new Vector2(560f, 70f);
            var nameText = nameGo.GetComponent<Text>();
            nameText.fontSize = 36;
            nameText.fontStyle = FontStyle.Bold;
            nameText.color = new Color(1f, 0.85f, 0.45f);
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // --- message text (bottom-center, 28pt)
            var msgGo = new GameObject("MessageText", typeof(RectTransform), typeof(Text));
            msgGo.transform.SetParent(canvasTransform, false);
            var msgRT = msgGo.GetComponent<RectTransform>();
            msgRT.anchorMin = new Vector2(0.5f, 0f);
            msgRT.anchorMax = new Vector2(0.5f, 0f);
            msgRT.pivot = new Vector2(0.5f, 0f);
            msgRT.anchoredPosition = new Vector2(0f, 60f);
            msgRT.sizeDelta = new Vector2(1240f, 110f);
            var msgText = msgGo.GetComponent<Text>();
            msgText.fontSize = 28;
            msgText.alignment = TextAnchor.MiddleCenter;
            msgText.color = new Color(1f, 1f, 1f);
            msgText.horizontalOverflow = HorizontalWrapMode.Overflow;
            msgText.verticalOverflow = VerticalWrapMode.Overflow;

            // --- big count text (center, 120pt gold)
            var countGo = new GameObject("CountText", typeof(RectTransform), typeof(Text));
            countGo.transform.SetParent(canvasTransform, false);
            var countRT = countGo.GetComponent<RectTransform>();
            countRT.anchorMin = new Vector2(0.5f, 0.5f);
            countRT.anchorMax = new Vector2(0.5f, 0.5f);
            countRT.pivot = new Vector2(0.5f, 0.5f);
            countRT.sizeDelta = new Vector2(560f, 240f);
            countRT.anchoredPosition = new Vector2(0f, 120f);
            var countText = countGo.GetComponent<Text>();
            countText.fontSize = 120;
            countText.fontStyle = FontStyle.Bold;
            countText.alignment = TextAnchor.MiddleCenter;
            countText.color = new Color(1f, 0.85f, 0.35f);
            countText.text = "";
            countText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // --- fade overlay (full screen, alpha 0)
            var fadeGo = new GameObject("FadeOverlay", typeof(RectTransform), typeof(Image));
            fadeGo.transform.SetParent(canvasTransform, false);
            var fadeRT = fadeGo.GetComponent<RectTransform>();
            fadeRT.anchorMin = Vector2.zero;
            fadeRT.anchorMax = Vector2.one;
            fadeRT.offsetMin = Vector2.zero;
            fadeRT.offsetMax = Vector2.zero;
            var fadeImage = fadeGo.GetComponent<Image>();
            fadeImage.color = new Color(0f, 0f, 0f, 0f);
            fadeImage.raycastTarget = false;

            // --- skip button (top-right, 200x64, ghost/gold)
            var skipGo = new GameObject("SkipButton", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(canvasTransform, false);
            var skipRT = skipGo.GetComponent<RectTransform>();
            skipRT.anchorMin = new Vector2(1f, 1f);
            skipRT.anchorMax = new Vector2(1f, 1f);
            skipRT.pivot = new Vector2(1f, 1f);
            skipRT.anchoredPosition = new Vector2(-32f, -32f);
            skipRT.sizeDelta = new Vector2(200f, 56f);
            var skipShell = skipGo.GetComponent<Image>();
            skipShell.color = new Color(0.95f, 0.82f, 0.35f, 0.92f); // gold frame

            var innerGo = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(skipGo.transform, false);
            var innerRT = innerGo.GetComponent<RectTransform>();
            innerRT.anchorMin = Vector2.zero;
            innerRT.anchorMax = Vector2.one;
            innerRT.offsetMin = new Vector2(3f, 3f);
            innerRT.offsetMax = new Vector2(-3f, -3f);
            var innerImg = innerGo.GetComponent<Image>();
            innerImg.color = new Color(0.12f, 0.12f, 0.16f, 0.85f);

            var skipText = new GameObject("SkipText", typeof(RectTransform), typeof(Text));
            skipText.transform.SetParent(innerGo.transform, false);
            var skipTextRT = skipText.GetComponent<RectTransform>();
            skipTextRT.anchorMin = Vector2.zero;
            skipTextRT.anchorMax = Vector2.one;
            skipTextRT.offsetMin = Vector2.zero;
            skipTextRT.offsetMax = Vector2.zero;
            var skipTextT = skipText.GetComponent<Text>();
            skipTextT.text = "Пропустить ▶";
            skipTextT.fontSize = 22;
            skipTextT.fontStyle = FontStyle.Bold;
            skipTextT.color = new Color(1f, 1f, 1f);
            skipTextT.alignment = TextAnchor.MiddleCenter;

            return (nameText, msgText, countText, fadeImage, skipGo.GetComponent<Button>());
        }

        // ---------------- cleanup helpers ----------------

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

        private static void Rebind(GameObject obj, Material mat)
        {
            var r = obj.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        private static Material GetOrCreateMaterial(string suffix, Color color)
        {
            EnsureMaterialsFolder();
            const string dir = "Assets/Art/Materials";
            var path = dir + "/" + suffix + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null && existing.shader != null) return existing;
            var shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null) return;
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
            {
                if (s.path == scenePath) return;
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureMaterialsFolder()
        {
            if (AssetDatabase.IsValidFolder("Assets/Art/Materials")) return;
            EnsureFolderHelper("Assets/Art");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Materials"))
            {
                AssetDatabase.CreateFolder("Assets/Art", "Materials");
            }
        }

        private static void EnsureFolderHelper(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (AssetDatabase.IsValidFolder(path)) return;
            var slash = path.LastIndexOf('/');
            if (slash <= 0) return;
            var parent = path.Substring(0, slash);
            var name = path.Substring(slash + 1);
            EnsureFolderHelper(parent);
            if (!AssetDatabase.IsValidFolder(parent)) return;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
