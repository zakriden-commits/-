using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Nurmadog
{
    /// <summary>
    /// Greybox «закрытый офис» для сцены боя: пол, задняя стена, боковая колонна,
    /// заголовок-неон над окружением. Заглушка до моделей (этап 6 замена — серый бокс).
    /// </summary>
    public static class OfficeBuilder
    {
        private const string MaterialDir = "Assets/Art/Materials";

        private static readonly Color FloorColor  = new Color(0.10f, 0.10f, 0.12f);
        private static readonly Color WallColor   = new Color(0.16f, 0.16f, 0.19f);
        private static readonly Color ColumnColor = new Color(0.22f, 0.22f, 0.25f);
        private static readonly Color GlowColor   = new Color(0.85f, 0.78f, 0.45f);

        /// <summary>Создаёт OfficeEnvironment в текущей сцене.</summary>
        public static void BuildOfficeEnvironment()
        {
            var existing = FindOfficeRoot();
            if (existing != null)
            {
                Debug.Log("[Office] OfficeEnvironment уже в сцене — не перезаписываю.");
                return;
            }

            // если в сцене есть старое greybox Ground — заменяем
            var oldGround = FindRootByName("Ground");
            if (oldGround != null)
            {
                Object.DestroyImmediate(oldGround);
            }

            var root = new GameObject("OfficeEnvironment");

            // пол
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(0f, 0.02f, 0f);
            floor.transform.localScale = new Vector3(12f, 1f, 5.5f);
            Rebind(floor, GetOrCreateMaterial("Office_Floor", FloorColor));

            // задняя стена
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "BackWall";
            wall.transform.SetParent(root.transform);
            wall.transform.position = new Vector3(0f, 1.9f, 2.2f);
            wall.transform.localScale = new Vector3(12f, 4.0f, 0.2f);
            Rebind(wall, GetOrCreateMaterial("Office_Wall", WallColor));

            // боковые колонны (декорация)
            CreateColumn(root.transform, "LeftColumn",  -4.6f, ColumnColor);
            CreateColumn(root.transform, "RightColumn",  4.6f, ColumnColor);

            // неоновая лента над сценой (декор)
            var glow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glow.name = "NeonStrip";
            glow.transform.SetParent(root.transform);
            glow.transform.position = new Vector3(0f, 3.2f, 0.6f);
            glow.transform.localScale = new Vector3(4.0f, 0.06f, 0.06f);
            Rebind(glow, GetOrCreateMaterial("Office_Glow", GlowColor));

            // plinth-тень под полом (темные сэндвичи)
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plinth.name = "PlinthFront";
            plinth.transform.SetParent(root.transform);
            plinth.transform.position = new Vector3(0f, 0.06f, -1.45f);
            plinth.transform.localScale = new Vector3(12f, 0.12f, 0.4f);
            Rebind(plinth, GetOrCreateMaterial("Office_Plinth", new Color(0.06f, 0.06f, 0.08f)));

            AssetDatabase.Refresh();
            Debug.Log("[Office] OfficeEnvironment создан: пол, стена, колонны, неон.");
        }

        private static void CreateColumn(Transform parent, string name, float x, Color color)
        {
            var col = GameObject.CreatePrimitive(PrimitiveType.Cube);
            col.name = name;
            col.transform.SetParent(parent);
            col.transform.position = new Vector3(x, 1.5f, 0.6f);
            col.transform.localScale = new Vector3(0.35f, 3.0f, 2.2f);
            Rebind(col, GetOrCreateMaterial("Office_Column", color));
        }

        private static GameObject FindRootByName(string name)
        {
            var roots = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var root in roots)
            {
                if (root != null && root.name == name) return root;
            }
            return null;
        }

        private static GameObject FindOfficeRoot()
        {
            var roots = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var root in roots)
            {
                if (root != null && root.name == "OfficeEnvironment") return root;
            }
            return null;
        }

        private static void Rebind(GameObject obj, Material mat)
        {
            var r = obj.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        private static Material GetOrCreateMaterial(string nameSuffix, Color color)
        {
            EnsureFolder();
            const string dir = MaterialDir;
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

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(MaterialDir)) return;
            var slash = MaterialDir.LastIndexOf('/');
            if (slash <= 0) return;
            var parent = MaterialDir.Substring(0, slash);
            var name = MaterialDir.Substring(slash + 1);
            EnsureFolderHelper(parent);
            if (!AssetDatabase.IsValidFolder(MaterialDir))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void EnsureFolderHelper(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (AssetDatabase.IsValidFolder(path)) return;
            var slash = path.LastIndexOf('/');
            if (slash <= 0)
            {
                // top-level folder (e.g. "Assets") — never created; skip gracefully
                return;
            }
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
