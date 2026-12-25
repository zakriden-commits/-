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
    private static bool controllerScheduled;

    private static bool IsCharacterPath(string path)
    {
        string file = Path.GetFileName(path).ToLowerInvariant();
        return file == "character.fbx" || file.StartsWith("character_", System.StringComparison.Ordinal) && file.EndsWith(".fbx", System.StringComparison.Ordinal);
    }

    private void OnPreprocessModel(GameObject model)
    {
        ModelImporter importer = assetImporter as ModelImporter;
        if (importer != null)
        {
            // This hook runs before the current FBX is imported, so the first
            // import already uses the required scale/rig/material settings.
            ConfigureImporter(importer, assetPath);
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
        string[] guids = AssetDatabase.FindAssets("t:ModelImporter", new[] { ModelsFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer != null)
            {
                ConfigureImporter(importer, path);
                importer.SaveAndReimport();
            }
        }
        EnsureAnimatorController();
        AssetDatabase.SaveAssets();
    }

    public static void ConfigureImporter(ModelImporter importer, string path)
    {
        bool character = IsCharacterPath(path);
        // Generated FBX files are metre-based.  Convert Units preserves their
        // baked scale; Scale Factor remains 1 (centimetre sources are baked
        // by tools/unity_model_pipeline.py before export).
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.bakeAxisConversion = true;
        importer.isReadable = false;
        importer.addCollider = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.External;
        // Textures are isolated below Models/Textures/<asset>/ and have unique
        // filenames.  Everywhere also covers Unity versions whose default
        // local search does not descend into that asset-specific subfolder.
        importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
        importer.materialName = ModelImporterMaterialName.BasedOnTextureName;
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
        AtaginskSetup.EnsureAnimatorController();
        bool exists = AssetDatabase.LoadAssetAtPath<AnimatorController>(AtaginskSetup.ControllerPath) != null;
        if (!exists && retries++ < 120)
        {
            EditorApplication.delayCall += WaitForModels;
        }
    }
}
