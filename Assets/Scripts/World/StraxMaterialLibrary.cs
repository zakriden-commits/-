using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Visual-only material loader for the Strax FBX assets.  The source project's
/// gameplay scripts are deliberately not part of this Unity project.
/// </summary>
public static class StraxMaterialLibrary
{
    [Serializable]
    public sealed class MatDef
    {
        public string name;
        public string albedo;
        public string normal;
        public string metalGloss;
        public string emissionMap;
        public float[] color;
        public float[] emission;
        public float metallic;
        public float smoothness;
        public float tileX = 1f;
        public float tileY = 1f;
        public int mode;
    }

    [Serializable]
    public sealed class MatList
    {
        public MatDef[] materials;
    }

    private static MatList manifest;
    private static readonly Dictionary<string, MatDef> definitions = new Dictionary<string, MatDef>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
    private static bool attempted;
    private static bool warnedMissingShader;

    public static bool Available
    {
        get { return LoadManifest() != null; }
    }

    public static MatList Manifest
    {
        get { return LoadManifest(); }
    }

    public static MatList LoadManifest()
    {
        if (attempted)
        {
            return manifest;
        }
        attempted = true;
        TextAsset asset = Resources.Load<TextAsset>("Models/Strax/materials");
        if (asset == null)
        {
            // The .bytes copy is the runtime contract.  The JSON copy is a
            // useful fallback when a project was imported without .bytes.
            asset = Resources.Load<TextAsset>("Models/Strax/materials.json");
        }
        if (asset == null)
        {
            return null;
        }
        try
        {
            manifest = JsonUtility.FromJson<MatList>(asset.text);
            if (manifest == null || manifest.materials == null)
            {
                return null;
            }
            foreach (MatDef definition in manifest.materials)
            {
                if (definition != null && !string.IsNullOrEmpty(definition.name))
                {
                    definitions[definition.name] = definition;
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Strax material manifest could not be read: " + exception.Message);
            manifest = null;
        }
        return manifest;
    }

    public static Texture2D LoadTexture(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            return null;
        }
        string key = Path.GetFileNameWithoutExtension(fileName);
        return Resources.Load<Texture2D>("Models/Strax/Textures/" + key);
    }

    public static Material GetMaterial(string materialName)
    {
        if (LoadManifest() == null || string.IsNullOrEmpty(materialName))
        {
            return null;
        }
        MatDef definition;
        if (!definitions.TryGetValue(NormalizeName(materialName), out definition) || definition == null)
        {
            return null;
        }
        Material cached;
        if (materials.TryGetValue(definition.name, out cached) && cached != null)
        {
            return cached;
        }
        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }
        if (shader == null)
        {
            if (!warnedMissingShader)
            {
                warnedMissingShader = true;
                Debug.LogWarning("Strax materials need the Standard shader (or URP Lit).");
            }
            return null;
        }
        Material material = new Material(shader);
        material.name = definition.name;
        Color color = definition.color != null && definition.color.Length == 4
            ? new Color(definition.color[0], definition.color[1], definition.color[2], definition.color[3])
            : Color.white;
        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }
        Texture2D albedo = LoadTexture(definition.albedo);
        if (albedo != null && material.HasProperty("_MainTex"))
        {
            material.SetTexture("_MainTex", albedo);
            material.mainTextureScale = new Vector2(definition.tileX, definition.tileY);
        }
        Texture2D normal = LoadTexture(definition.normal);
        if (normal != null && material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }
        Texture2D metalGloss = LoadTexture(definition.metalGloss);
        if (metalGloss != null && material.HasProperty("_MetallicGlossMap"))
        {
            material.SetTexture("_MetallicGlossMap", metalGloss);
            material.EnableKeyword("_METALLICGLOSSMAP");
            if (material.HasProperty("_GlossMapScale"))
            {
                material.SetFloat("_GlossMapScale", definition.smoothness);
            }
        }
        SetFloat(material, "_Metallic", definition.metallic);
        SetFloat(material, "_Glossiness", definition.smoothness);
        Color emission = definition.emission != null && definition.emission.Length == 3
            ? new Color(definition.emission[0], definition.emission[1], definition.emission[2])
            : Color.black;
        if (emission.maxColorComponent > 0f && material.HasProperty("_EmissionColor"))
        {
            material.SetColor("_EmissionColor", emission);
            Texture2D emissionMap = LoadTexture(definition.emissionMap);
            if (emissionMap != null && material.HasProperty("_EmissionMap"))
            {
                material.SetTexture("_EmissionMap", emissionMap);
            }
            material.EnableKeyword("_EMISSION");
        }
        SetBlendMode(material, definition.mode);
        materials[definition.name] = material;
        return material;
    }

    /// <summary>Replaces imported material slots by the source manifest names.</summary>
    public static void ApplyMaterials(GameObject root)
    {
        if (root == null || LoadManifest() == null)
        {
            return;
        }
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null)
            {
                continue;
            }
            Material[] slots = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                {
                    continue;
                }
                Material replacement = GetMaterial(slots[i].name);
                if (replacement != null && replacement != slots[i])
                {
                    slots[i] = replacement;
                    changed = true;
                }
            }
            if (changed)
            {
                renderer.sharedMaterials = slots;
            }
        }
    }

    public static GameObject SpawnModel(string relativeKey, Transform parent)
    {
        if (string.IsNullOrEmpty(relativeKey))
        {
            return null;
        }
        GameObject prototype = Resources.Load<GameObject>("Models/Strax/" + relativeKey);
        if (prototype == null)
        {
            Debug.LogWarning("Strax visual model is missing: Models/Strax/" + relativeKey + ".fbx");
            return null;
        }
        GameObject instance = UnityEngine.Object.Instantiate(prototype);
        instance.name = Path.GetFileName(relativeKey) + "_visual";
        ApplyMaterials(instance);
        instance.transform.SetParent(parent, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        return instance;
    }

    private static string NormalizeName(string value)
    {
        string name = (value ?? string.Empty).Replace("(Instance)", string.Empty).Trim();
        if (definitions.ContainsKey(name))
        {
            return name;
        }
        int dot = name.LastIndexOf('.');
        int suffix;
        if (dot > 0 && int.TryParse(name.Substring(dot + 1), out suffix))
        {
            name = name.Substring(0, dot);
        }
        return name;
    }

    private static void SetFloat(Material material, string property, float value)
    {
        if (material.HasProperty(property))
        {
            material.SetFloat(property, value);
        }
    }

    private static void SetBlendMode(Material material, int mode)
    {
        // Source modes: 0 opaque, 1 cutout, 2 transparent fade, 3 additive.
        SetFloat(material, "_Mode", mode);
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        if (mode == 0)
        {
            material.renderQueue = -1;
            return;
        }
        if (mode == 1)
        {
            material.SetOverrideTag("RenderType", "TransparentCutout");
            SetFloat(material, "_Cutoff", 0.4f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            return;
        }
        material.SetOverrideTag("RenderType", "Transparent");
        if (material.HasProperty("_SrcBlend"))
        {
            material.SetInt("_SrcBlend", mode == 2 ? (int)BlendMode.SrcAlpha : (int)BlendMode.One);
        }
        if (material.HasProperty("_DstBlend"))
        {
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        }
        SetFloat(material, "_ZWrite", 0f);
        material.EnableKeyword(mode == 2 ? "_ALPHABLEND_ON" : "_ALPHAPREMULTIPLY_ON");
        material.renderQueue = (int)RenderQueue.Transparent;
    }
}
