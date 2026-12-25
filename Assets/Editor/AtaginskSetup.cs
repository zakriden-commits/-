using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Unity 2022.3 model import and humanoid controller setup.</summary>
public sealed class AtaginskSetup : AssetPostprocessor
{
    private const string ModelsFolder = "Assets/Resources/Models";
    private const string CharacterPath = ModelsFolder + "/character.fbx";
    internal const string ControllerPath = "Assets/Resources/AnimatorControllers/Humanoid.controller";
    internal const string SetupStateKey = "Ataginsk.SetupCompleted";
    private static bool controllerScheduled;
    private static bool setupRunning;

    private static bool IsCharacterPath(string path)
    {
        string file = Path.GetFileName(path).ToLowerInvariant();
        return file == "character.fbx" || file.StartsWith("character_", System.StringComparison.Ordinal) && file.EndsWith(".fbx", System.StringComparison.Ordinal);
    }

    private void OnPreprocessModel()
    {
        // AssetPostprocessor invokes this callback with no arguments.  A
        // GameObject parameter belongs to OnPostprocessModel, not here; using
        // the wrong signature makes Unity's reflection invocation fail with
        // TargetParameterCountException during the first FBX import.
        ModelImporter importer = assetImporter as ModelImporter;
        if (importer != null)
        {
            // This hook runs before the current FBX is imported, so the first
            // import already uses the required scale/rig/material settings.
            ConfigureImporter(importer, assetPath);
        }
    }

    private void OnPreprocessTexture()
    {
        TextureImporter importer = assetImporter as TextureImporter;
        if (importer != null)
        {
            // Set the color space before Unity creates the material.  Normal
            // and packed metallic/roughness maps are data, not sRGB images.
            ConfigureTextureImport(importer, assetPath, false);
        }
    }

    private void OnPostprocessModel(GameObject model)
    {
        if (IsCharacterPath(assetPath) && !controllerScheduled)
        {
            controllerScheduled = true;
            EditorApplication.delayCall += EnsureAnimatorController;
        }
    }

    [MenuItem("Ataginsk/Setup models and animator")]
    public static void SetupAll()
    {
        if (setupRunning)
        {
            return;
        }
        setupRunning = true;
        try
        {
            AssetDatabase.Refresh();
            ConfigureTextureImports();

            // Enumerate the files, not only already-imported ModelImporters.
            // A fresh archive has no .meta files, so the first Unity scan must
            // be allowed to create and import every FBX before Play begins.
            string[] files = Directory.GetFiles(ModelsFolder, "*.fbx", SearchOption.AllDirectories);
            int configured = 0;
            foreach (string file in files)
            {
                string path = file.Replace('\\', '/');
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    Debug.LogError("Ataginsk: Unity could not import " + path + ". Check the FBX import log.");
                    continue;
                }
                ConfigureImporter(importer, path);
                importer.SaveAndReimport();
                configured++;
            }
            EnsureAnimatorController();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            SessionState.SetBool(SetupStateKey, true);
            Debug.Log("Ataginsk: configured " + configured + " FBX models and normal-map textures.");
        }
        finally
        {
            setupRunning = false;
        }
    }

    private static bool IsNormalMapPath(string path)
    {
        string file = Path.GetFileName(path).ToLowerInvariant();
        // The current pipeline uses _normal; the Blender pack also uses _N.
        return file.IndexOf("_normal.", System.StringComparison.Ordinal) >= 0 ||
               file.IndexOf("_n.", System.StringComparison.Ordinal) >= 0;
    }

    private static bool IsDataMapPath(string path)
    {
        string file = Path.GetFileName(path).ToLowerInvariant();
        return file.IndexOf("_arm.", System.StringComparison.Ordinal) >= 0 ||
               file.IndexOf("_orm.", System.StringComparison.Ordinal) >= 0 ||
               file.IndexOf("_ms.", System.StringComparison.Ordinal) >= 0 ||
               file.IndexOf("_metallic", System.StringComparison.Ordinal) >= 0 ||
               file.IndexOf("_roughness", System.StringComparison.Ordinal) >= 0;
    }

    private static void ConfigureTextureImport(TextureImporter importer, string path, bool saveAndReimport)
    {
        bool normal = IsNormalMapPath(path);
        bool data = IsDataMapPath(path);
        TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        bool srgb = !normal && !data;
        if (importer.textureType == type && importer.sRGBTexture == srgb)
        {
            return;
        }
        importer.textureType = type;
        importer.sRGBTexture = srgb;
        if (saveAndReimport)
        {
            importer.SaveAndReimport();
        }
    }

    private static void ConfigureTextureImports()
    {
        // FindAssets searches imported assets, not importer objects.  Use the
        // Texture2D asset type and then obtain each file's TextureImporter.
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ModelsFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                ConfigureTextureImport(importer, path, true);
            }
        }
    }

    public static void ConfigureImporter(ModelImporter importer, string path)
    {
        bool character = IsCharacterPath(path);
        // The preparation pipeline uses FBX_SCALE_NONE. Its FBX files carry
        // unit conversion in both the node transforms and the file header;
        // preserve Convert Units until the size is checked in Unity 2022.3.
        // Do not add another 0.01/100 correction without an import test.
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.bakeAxisConversion = true;
        importer.isReadable = false;
        importer.addCollider = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.External;
        bool straxVisual = path.Replace('\\', '/').Contains("/Strax/");
        // Strax's manifest keys are the original FBX material names.  Keeping
        // those names lets the runtime visual loader assign the authored PBR
        // materials instead of renaming slots after their texture filenames.
        importer.materialName = straxVisual
            ? ModelImporterMaterialName.BasedOnMaterialName
            : ModelImporterMaterialName.BasedOnTextureName;
        importer.importCameras = false;
        importer.importLights = false;
        // Textures are isolated below Models/Textures/<asset>/ and have unique
        // filenames.  Everywhere also covers Unity versions whose default
        // local search does not descend into that asset-specific subfolder.
        importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
        importer.importAnimation = character;
        importer.animationType = character ? ModelImporterAnimationType.Human : ModelImporterAnimationType.None;
        importer.avatarSetup = character ? ModelImporterAvatarSetup.CreateFromThisModel : ModelImporterAvatarSetup.NoAvatar;
        importer.autoGenerateAvatarMappingIfUnspecified = character;
        // Keep all deform bones and the accessory bindings intact.
        importer.optimizeBones = false;
        importer.optimizeGameObjects = false;
    }

    public static void EnsureAnimatorController()
    {
        controllerScheduled = false;
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
        {
            return;
        }
        AnimationClip idle = FindClip("idle");
        AnimationClip walk = FindClip("walk");
        AnimationClip run = FindClip("run");
        AnimationClip punch = FindClip("punch");
        AnimationClip sit = FindClip("sit");
        AnimationClip arrest = FindClip("arrest");
        if (idle == null && walk == null && run == null && punch == null && sit == null && arrest == null)
        {
            return;
        }

        EnsureFolder(Path.GetDirectoryName(ControllerPath).Replace('\\', '/'));
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Running", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Punch", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState[] states =
        {
            AddState(machine, "idle", idle),
            AddState(machine, "walk", walk),
            AddState(machine, "run", run),
            AddState(machine, "punch", punch),
            AddState(machine, "sit", sit),
            AddState(machine, "arrest", arrest)
        };
        AnimatorState defaultState = null;
        foreach (AnimatorState state in states)
        {
            if (defaultState == null && state != null)
            {
                defaultState = state;
            }
        }
        if (defaultState != null)
        {
            machine.defaultState = defaultState;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void EnsureFolder(string path)
    {
        if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path))
        {
            return;
        }
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static AnimatorState AddState(AnimatorStateMachine machine, string name, AnimationClip clip)
    {
        if (clip == null)
        {
            return null;
        }
        AnimatorState state = machine.AddState(name);
        state.motion = clip;
        return state;
    }

    private static AnimationClip FindClip(string name)
    {
        string[] paths = { CharacterPath, ModelsFolder + "/character_civilian.fbx", ModelsFolder + "/character_taxi.fbx", ModelsFolder + "/character_bus.fbx", ModelsFolder + "/character_fsb.fbx" };
        foreach (string path in paths)
        {
            if (AssetDatabase.AssetPathToGUID(path) == null)
            {
                continue;
            }
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object asset in assets)
            {
                AnimationClip clip = asset as AnimationClip;
                if (clip == null)
                {
                    continue;
                }
                string clipName = clip.name.ToLowerInvariant();
                if (clipName == name || clipName.EndsWith("|" + name) || clipName.EndsWith("@" + name) || clipName.EndsWith("_" + name))
                {
                    return clip;
                }
            }
        }
        return null;
    }
}

/// <summary>Retries controller creation after a fresh project's model import.</summary>
[InitializeOnLoad]
public static class AtaginskSetupInitializer
{
    private static int retries;

    static AtaginskSetupInitializer()
    {
        EditorApplication.delayCall += WaitForModels;
    }

    private static void WaitForModels()
    {
        if (EditorApplication.isUpdating || EditorApplication.isCompiling)
        {
            if (retries++ < 120)
            {
                EditorApplication.delayCall += WaitForModels;
            }
            return;
        }
        if (!SessionState.GetBool(AtaginskSetup.SetupStateKey, false))
        {
            // Run once per editor session after the initial asset scan. This
            // prevents Play from starting with only procedural fallbacks.
            AtaginskSetup.SetupAll();
        }
        AtaginskSetup.EnsureAnimatorController();
        bool exists = AssetDatabase.LoadAssetAtPath<AnimatorController>(AtaginskSetup.ControllerPath) != null;
        if (!exists && retries++ < 120)
        {
            EditorApplication.delayCall += WaitForModels;
        }
    }
}
