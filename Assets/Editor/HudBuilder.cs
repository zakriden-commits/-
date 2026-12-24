using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Nurmadog
{
    /// <summary>
    /// Строит HUD боя в текущей (фигура боя) сцене:
    /// Canvas (Screen Space Overlay) + левая и правая панель
    /// с HP- и стамина-полосами. Пусто заполненных надписей — без текста.
    /// Меню: Nurmadog → Собрать HUD боя
    /// </summary>
    public static class HudBuilder
    {
        private const string HudRootName = "FightHUD";

        private static readonly Color HpColor       = new Color(0.32f, 0.86f, 0.40f); // зелёный
        private static readonly Color StaminaColor  = new Color(0.98f, 0.78f, 0.25f); // жёлтый
        private static readonly Color PanelColor     = new Color(0f, 0f, 0f, 0.55f);

        [MenuItem("Nurmadog/Собрать HUD боя", false, 13)]
        public static void BuildHud()
        {
            var scene = EditorSceneManager.GetActiveScene();

            Fighter playerA = null, playerB = null;
            foreach (var f in Object.FindObjectsOfType<Fighter>())
            {
                if (f.IsPlayerControlled && playerA == null) playerA = f;
                else if (!f.IsPlayerControlled && playerB == null) playerB = f;
            }

            if (playerA == null || playerB == null)
            {
                Debug.LogWarning("[HUD] В активной сцене не найдены игроки. Сначала создай сцену боя.");
                return;
            }

            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                if (root != null && root.name == HudRootName)
                {
                    Debug.Log("[HUD] HUD уже существует в сцене — не перезаписываю.");
                    return;
                }
            }

            var hudRoot = new GameObject(HudRootName);
            var hud = hudRoot.AddComponent<FightHud>();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(hudRoot.transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var playerPanel = CreatePanel(canvasGo.transform, "PlayerPanel", AnchorSide.Left);
            var opponentPanel = CreatePanel(canvasGo.transform, "OpponentPanel", AnchorSide.Right);

            var playerHp = CreateFill(playerPanel, "HP", 12f, 6f, HpColor);
            var playerStam = CreateFill(playerPanel, "Stamina", 10f, 24f, StaminaColor);
            var opponentHp = CreateFill(opponentPanel, "HP", 12f, 6f, HpColor);
            var opponentStam = CreateFill(opponentPanel, "Stamina", 10f, 24f, StaminaColor);

            hud.SetTargets(playerA, playerB, playerHp, playerStam, opponentHp, opponentStam);

            AssetDatabase.Refresh();
            Debug.Log("[HUD] HUD собран: HP + стамина (без надписей).");
        }

        // ---------------- helpers ----------------

        private enum AnchorSide { Left, Right }

        private static RectTransform CreatePanel(Transform parent, string name, AnchorSide side)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(side == AnchorSide.Left ? 0f : 1f, 1f);
            rt.anchorMax = new Vector2(side == AnchorSide.Left ? 0f : 1f, 1f);
            rt.pivot = new Vector2(side == AnchorSide.Left ? 0f : 1f, 1f);
            rt.anchoredPosition = new Vector2(side == AnchorSide.Left ? 28f : -28f, -12f);
            rt.sizeDelta = new Vector2(520f, 46f);

            var img = go.GetComponent<Image>();
            img.color = PanelColor;
            img.raycastTarget = false;
            return rt;
        }

        private static Image CreateFill(RectTransform parent, string name, float height, float yOffset, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(8f, -height - yOffset);
            rt.offsetMax = new Vector2(-8f, -yOffset);

            var img = go.GetComponent<Image>();
            img.type = Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            return img;
        }
    }
}
