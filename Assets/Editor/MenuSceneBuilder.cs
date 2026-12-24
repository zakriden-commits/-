using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Nurmadog
{
    /// <summary>
    /// Строит главный меню-сцену MainMenu.unity:
    /// - 3 greybox-портрета (живые 3D) сверху в пустоту
    /// - Title → Story → Select (panels, canvas)
    /// - EventSystem, UI-кнопки
    /// Меню: Nurmadog → Создать меню
    /// </summary>
    public static class MenuSceneBuilder
    {
        private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";

        private static readonly Color[] PortraitBodyColors =
        {
            new Color(0.45f, 0.38f, 0.30f), // Беля — коричневатый
            new Color(0.55f, 0.35f, 0.35f), // Шрам — темно-красный
            new Color(0.55f, 0.55f, 0.58f)  // Серый — серебристый
        };

        [MenuItem("Nurmadog/Создать меню", false, 15)]
        public static void BuildMenuScene()
        {
            if (File.Exists(MenuScenePath) &&
                !EditorUtility.DisplayDialog("Nurmadog", "Сцена " + MenuScenePath + " уже существует. Перезаписать?", "Перезаписать", "Отмена"))
            {
                return;
            }

            if (File.Exists(MenuScenePath))
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath) != null)
                    AssetDatabase.DeleteAsset(MenuScenePath);
                else
                    File.Delete(MenuScenePath);
            }

            EditorSceneManager.NewScene();
            RemoveDefaultSceneObjects();

            // 3 greybox-портрета — Беля / Шрам / Серый
            var portraits = new PortraitRig[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 1.9f;
                portraits[i] = CreatePortrait(i, x);
            }

            // камера — вытянута вверх, 3D-вид сверху
            _ = CreateCamera();

            // EventSystem
            var eventRoot = new GameObject("EventSystem");
            eventRoot.AddComponent<EventSystem>();
            eventRoot.AddComponent<StandaloneInputModule>();

            // Canvas с панелями
            var canvasGo = CreateCanvas("MainMenuCanvas");
            var manager = canvasGo.AddComponent<MenuManager>();

            var (titlePanel, playButton) = CreateTitlePanel(canvasGo.transform);
            var (selectPanel, confirmButton, backButton, playerBtns, opponentBtns, formatBtns) = CreateSelectPanel(canvasGo.transform);

            // Link MenuManager + wire buttons in Bind
            manager.Bind(titlePanel, selectPanel,
                         playButton, confirmButton, backButton,
                         playerBtns, opponentBtns, formatBtns,
                         portraits);

            // все панели скрыты, кроме Title
            selectPanel.SetActive(false);
            titlePanel.SetActive(true);

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, MenuScenePath);

            AddSceneToBuildSettings(MenuScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"[Nurmadog] Меню-сцена создана: {MenuScenePath}\n" +
                      "  Портреты Беля/Шрам/Серый (greybox)\n" +
                      "  Театр Title → Select → Fight (сюжет — отдельная сцена Story.unity)");
        }

        // ---------------- panels ----------------

        private static (GameObject panel, Button button) CreateTitlePanel(Transform canvas)
        {
            var panel = new GameObject("TitlePanel", typeof(RectTransform));
            panel.transform.SetParent(canvas, false);
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var bg = panel.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.04f, 0.07f, 0.55f);
            bg.raycastTarget = false;

            var titleGo = MakeText(panel.transform, "TitleText", "Nurmadog", 96f, new Color(1f, 0.85f, 0.35f), FontStyle.Bold, TextAnchor.MiddleCenter);
            AnchorCenter(titleGo.GetComponent<RectTransform>(), new Vector2(0f, 140f));

            var subGo = MakeText(panel.transform, "SubtitleText", "3D-файтинг в офисе", 28f, new Color(0.78f, 0.78f, 0.82f), FontStyle.Normal, TextAnchor.MiddleCenter);
            AnchorCenter(subGo.GetComponent<RectTransform>(), new Vector2(0f, 30f));

            var playButton = MakeButtonCapsule(panel.transform, "PlayButton", "Играть", 50f, new Color(1f, 0.82f, 0.3f), new Color(0.12f, 0.12f, 0.12f));
            AnchorCenter((RectTransform)playButton.transform, new Vector2(0f, -90f));
            SetButtonSize(playButton, new Vector2(540f, 120f));
            return (panel, playButton);
        }

        private static (GameObject panel, Button confirm, Button back, Button[] playerBtns, Button[] oppBtns, Button[] formatBtns)
            CreateSelectPanel(Transform canvas)
        {
            var panel = new GameObject("SelectPanel", typeof(RectTransform));
            panel.transform.SetParent(canvas, false);
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 10f);
            rt.sizeDelta = new Vector2(1100f, 470f);

            var bg = panel.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.06f, 0.10f, 0.95f);
            bg.raycastTarget = true;

            // заголовок
            var titleGo = MakeText(panel.transform, "SelectTitle", "Выберите бойца", 34f, new Color(1f, 1f, 1f), FontStyle.Bold, TextAnchor.MiddleCenter);
            var titleRT = titleGo.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1f);
            titleRT.anchorMax = new Vector2(0.5f, 1f);
            titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -46f);
            titleRT.sizeDelta = new Vector2(1100f, 54f);

            // игроки (верхняя ряд)
            Button[] playerBtns = new Button[3];
            float[] playerX = { -350f, 0f, 350f };
            for (int i = 0; i < 3; i++)
            {
                playerBtns[i] = MakeButton(panel.transform, "PlayerButton_" + i, FightSetup.FighterNames[i], 26f, new Color(0.18f, 0.18f, 0.22f), new Color(1f, 1f, 1f));
                playerBtns[i].GetComponent<RectTransform>().anchoredPosition = new Vector2(playerX[i], -150f);
                SetButtonSize(playerBtns[i], new Vector2(300f, 66f));
                AlignChildToPanelTop(playerBtns[i].GetComponent<RectTransform>());
            }

            // соперники (середина)
            Button[] oppBtns = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                oppBtns[i] = MakeButton(panel.transform, "OpponentButton_" + i, FightSetup.FighterNames[i], 26f, new Color(0.18f, 0.18f, 0.22f), new Color(1f, 1f, 1f));
                oppBtns[i].GetComponent<RectTransform>().anchoredPosition = new Vector2(playerX[i], -240f);
                SetButtonSize(oppBtns[i], new Vector2(300f, 66f));
                AlignChildToPanelTop(oppBtns[i].GetComponent<RectTransform>());
            }

            // форматы (низ справа)
            Button[] formatBtns = new Button[2];
            formatBtns[0] = MakeButton(panel.transform, "FormatButton_0", "3 раунда · 1:00", 24f, new Color(0.35f, 0.65f, 0.95f), new Color(0.08f, 0.08f, 0.10f));
            formatBtns[0].GetComponent<RectTransform>().anchoredPosition = new Vector2(-185f, -335f);
            SetButtonSize(formatBtns[0], new Vector2(330f, 78f));
            AlignChildToPanelTop(formatBtns[0].GetComponent<RectTransform>());

            formatBtns[1] = MakeButton(panel.transform, "FormatButton_1", "5 раундов · 1:30", 24f, new Color(0.35f, 0.65f, 0.95f), new Color(0.08f, 0.08f, 0.10f));
            formatBtns[1].GetComponent<RectTransform>().anchoredPosition = new Vector2(185f, -335f);
            SetButtonSize(formatBtns[1], new Vector2(330f, 78f));
            AlignChildToPanelTop(formatBtns[1].GetComponent<RectTransform>());

            // confirm / back (низ панели)
            var confirm = MakeButtonCapsule(panel.transform, "ConfirmButton", "Играть ▶", 32f, new Color(1f, 0.82f, 0.3f), new Color(0.12f, 0.12f, 0.12f));
            SetButtonSize(confirm, new Vector2(360f, 78f));
            AnchorBottomRight((RectTransform)confirm.transform, new Vector2(-22f, 22f));

            var back = MakeButton(panel.transform, "BackButton", "← Назад", 24f, new Color(0.28f, 0.28f, 0.32f), new Color(1f, 1f, 1f));
            SetButtonSize(back, new Vector2(170f, 54f));
            AnchorBottomLeft((RectTransform)back.transform, new Vector2(22f, 22f));

            return (panel, confirm, back, playerBtns, oppBtns, formatBtns);
        }

        private static void AlignChildToPanelTop(RectTransform rt)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
        }

        // ---------------- foundation ----------------

        private static GameObject CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        private static GameObject CreateCamera()
        {
            var camGo = new GameObject("Menu Camera");
            camGo.transform.position = new Vector3(0f, 2.05f, -5.2f);
            camGo.transform.rotation = Quaternion.Euler(7f, 0f, 0f);

            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 1.75f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.11f);
            cam.allowMSAA = true;
            cam.transform.LookAt(new Vector3(0f, 1.45f, 0f));
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            return camGo;
        }

        private static PortraitRig CreatePortrait(int index, float x)
        {
            var root = new GameObject("Portrait_" + FightSetup.FighterNames[index]);
            root.transform.position = new Vector3(x, 0f, 0f);
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var bodyColor = PortraitBodyColors[index];
            var bodyMat = GetOrCreatePortraitMaterial($"Menu_Body_{FightSetup.FighterNames[index]}", bodyColor);
            var headMat = GetOrCreatePortraitMaterial($"Menu_Head_{FightSetup.FighterNames[index]}", bodyColor.Lerp(Color.white, 0.45f));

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

            // ground shadow
            var shadow = GameObject.CreatePrimitive(PrimitiveType.Plane);
            shadow.name = "Shadow";
            shadow.transform.SetParent(root.transform);
            shadow.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            shadow.transform.localScale = new Vector3(1.3f, 1f, 0.8f);
            var shadowMat = GetOrCreatePortraitMaterial($"Menu_Shadow_{FightSetup.FighterNames[index]}", new Color(0f, 0f, 0f, 0.45f));
            RebindGreyboxMaterial(shadow, shadowMat);

            return root.AddComponent<PortraitRig>();
        }

        // ---------------- canvas helpers ----------------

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

        private static GameObject MakeText(Transform parent, string name, string text, float fontSize, Color color, FontStyle style, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1200f, 200f);

            var t = go.GetComponent<Text>();
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.fontStyle = style;
            t.alignment = anchor;
            t.supportRichText = false;
            return go;
        }

        private static void AnchorCenter(RectTransform rt, Vector2 anchoredPos)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
        }

        private static void AnchorBottomRight(RectTransform rt, Vector2 anchoredPos)
        {
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = anchoredPos;
        }

        private static void AnchorBottomLeft(RectTransform rt, Vector2 anchoredPos)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = anchoredPos;
        }

        private static Button MakeButton(Transform parent, string name, string text, float fontSize, Color bgColor, Color textColor)
        {
            var go = MakeButtonCapsule(parent, name, text, fontSize, bgColor, textColor);
            return go;
        }

        private static Button MakeButtonCapsule(Transform parent, string name, string text, float fontSize, Color bgColor, Color textColor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = true;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);
            var rt = textGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var t = textGo.GetComponent<Text>();
            t.text = text;
            t.fontSize = fontSize;
            t.color = textColor;
            t.alignment = TextAnchor.MiddleCenter;
            t.fontStyle = FontStyle.Bold;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            EnsureButtonEventSystem();
            var btn = go.GetComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = bgColor;
            cb.highlightedColor = Color.Lerp(bgColor, Color.white, 0.18f);
            cb.pressedColor = Color.Lerp(bgColor, Color.black, 0.25f);
            cb.selectedColor = bgColor;
            cb.disabledColor = new Color(0.15f, 0.15f, 0.18f, 0.75f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            return btn;
        }

        private static void EnsureButtonEventSystem() { /* EventSystem создан в BuildMenuScene */ }

        private static void SetButtonSize(Button btn, Vector2 size)
        {
            var rt = btn.GetComponent<RectTransform>();
            rt.sizeDelta = size;
        }

        private static void RebindGreyboxMaterial(GameObject obj, Material material)
        {
            var r = obj.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = material;
        }

        private static Material GetOrCreatePortraitMaterial(string nameSuffix, Color color)
        {
            const string dir = "Assets/Art/Materials";
            var path = dir + "/" + nameSuffix + ".mat";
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
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
            {
                if (s.path == scenePath) return;
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
