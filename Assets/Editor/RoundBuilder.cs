using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Nurmadog
{
    /// <summary>
    /// Создаёт RoundController в текущей сцене боя:
    /// - RoundManager (раунды/таймер/HP-сравнение/нокаут/счёт)
    /// - OverlayCanvas (Screen Space Overlay) с крупным счётом 1..10 сверху-по центру
    ///   и небольшим информационным текстом (раунд/время/счёт) вверху.
    /// Меню: Nurmadog → Собрать раунды (счёт, нокаут)
    /// </summary>
    public static class RoundBuilder
    {
        private const string RootName = "RoundController";

        [MenuItem("Nurmadog/Собрать раунды (счёт, нокаут)", false, 14)]
        public static void BuildRoundSystem()
        {
            var scene = EditorSceneManager.GetActiveScene();

            // ищем бойцов в сцене (тот. что контролирует и тот, кто uncontrolled)
            Fighter playerA = null, playerB = null;
            foreach (var f in Object.FindObjectsOfType<Fighter>())
            {
                if (f.IsPlayerControlled && playerA == null) playerA = f;
                else if (!f.IsPlayerControlled && playerB == null) playerB = f;
            }

            if (playerA == null || playerB == null)
            {
                Debug.LogWarning("[Round] Не найдены Player/Opponent в сцене. Сначала создай сцену боя.");
                return;
            }

            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                if (root != null && root.name == RootName)
                {
                    Debug.Log("[Round] RoundController уже существует — не перезаписываю.");
                    return;
                }
            }

            var root = new GameObject(RootName);
            var manager = root.AddComponent<RoundManager>();

            // Canvas overlay
            var canvasGo = new GameObject("OverlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(Image));
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f); // transparent root bg

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // центральный текст (счёт 1..10 / ФИНАЛ / РАУНД N)
            var overlayGo = new GameObject("OverlayText", typeof(RectTransform), typeof(Text));
            overlayGo.transform.SetParent(canvasGo.transform, false);
            var overlayRT = overlayGo.GetComponent<RectTransform>();
            overlayRT.anchorMin = new Vector2(0.5f, 0.5f);
            overlayRT.anchorMax = new Vector2(0.5f, 0.5f);
            overlayRT.pivot = new Vector2(0.5f, 0.5f);
            overlayRT.anchoredPosition = new Vector2(0f, 60f);
            overlayRT.sizeDelta = new Vector2(0f, 0f);
            var overlayText = overlayGo.GetComponent<Text>();
            overlayText.alignment = TextAnchor.MiddleCenter;
            overlayText.fontSize = 130;
            overlayText.color = new Color(1f, 0.95f, 0.3f);
            overlayText.fontStyle = FontStyle.Bold;
            overlayText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // маленький текст сверху
            var roundGo = new GameObject("RoundText", typeof(RectTransform), typeof(Text));
            roundGo.transform.SetParent(canvasGo.transform, false);
            var roundRT = roundGo.GetComponent<RectTransform>();
            roundRT.anchorMin = new Vector2(0.5f, 1f);
            roundRT.anchorMax = new Vector2(0.5f, 1f);
            roundRT.pivot = new Vector2(0.5f, 1f);
            roundRT.anchoredPosition = new Vector2(0f, -8f);
            roundRT.sizeDelta = new Vector2(600f, 60f);
            var roundText = roundGo.GetComponent<Text>();
            roundText.alignment = TextAnchor.MiddleCenter;
            roundText.fontSize = 26;
            roundText.color = new Color(0.85f, 0.85f, 0.85f);
            roundText.fontStyle = FontStyle.Bold;
            roundText.horizontalOverflow = HorizontalWrapMode.Overflow;

            manager.Bind(playerA, playerB, overlayText, roundText);

            AssetDatabase.Refresh();
            Debug.Log("[Round] RoundSystem собран: RoundController + OverlayCanvas (счёт, таймер, раунды).");
        }
    }
}
