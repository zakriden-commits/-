using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    /// <summary>
    /// Подключение настоящих моделей (FBX/OBJ/GLB, сделанных в Blender).
    /// Положи файл в Assets/Resources/Models/ с нужным именем — игра подхватит его вместо
    /// процедурной геометрии. Если файла нет, ничего не меняется: используется код.
    ///
    /// Имена: sedan, hatch, sport, suv, pickup, van, bus, cyber  (машины)
    /// Модель масштабируется по длине кузова и ставится на землю автоматически.
    /// </summary>
    public static class ModelLibrary
    {
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

        public static bool Enabled = true;

        static GameObject Load(string key)
        {
            if (cache.ContainsKey(key)) return cache[key];

            GameObject g = null;
            g = Resources.Load<GameObject>("Models/" + key);

            if (g == null)
            {
                var mesh = Resources.Load<Mesh>("Models/" + key);
                if (mesh != null)
                {
                    g = new GameObject(key + "_model");
                    g.AddComponent<MeshFilter>().sharedMesh = mesh;
                    g.AddComponent<MeshRenderer>();
                }
            }

            cache[key] = g;
            return g;
        }

        public static bool Has(string key)
        {
            if (!Enabled) return false;
            return Load(key) != null;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>();
            bool first = true;
            Bounds b = new Bounds(Vector3.zero, Vector3.one);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null) continue;
                if (first) { b = rends[i].bounds; first = false; }
                else b.Encapsulate(rends[i].bounds);
            }
            return b;
        }

        /// <summary>
        /// Ставит модель в parent, масштабирует под нужную длину (ось Z) и опускает на землю.
        /// Возвращает null, если файла нет.
        /// </summary>
        public static GameObject Spawn(string key, Transform parent, Vector3 localPos, float targetLength,
                                       Material fallbackPaint = null, bool flattenToGround = true)
        {
            var prefab = Load(key);
            if (prefab == null) return null;

            var go = Object.Instantiate(prefab);
            go.name = key + "_model";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var b = BoundsOf(go);
            float len = b.size.z;
            if (len > 0.05f && targetLength > 0.05f)
            {
                float k = targetLength / len;
                go.transform.localScale = new Vector3(k, k, k);
                b = BoundsOf(go);
            }

            if (flattenToGround)
            {
                float minY = b.min.y - parent.position.y;
                go.transform.localPosition += new Vector3(0f, -minY, 0f);
            }

            // красим «пустые» материалы (у OBJ без MTL юнити ставит Default-Material)
            if (fallbackPaint != null)
            {
                var rends = go.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < rends.Length; i++)
                {
                    var m = rends[i].sharedMaterial;
                    if (m == null || m.name.IndexOf("Default", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        rends[i].sharedMaterial = fallbackPaint;
                }
            }

            return go;
        }
    }
}
