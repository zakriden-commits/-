# Unity model integration — validation report

Date: 2026-12-25  
Branch: `arena/92e326e0-repo`  
Status: assets prepared; Blender/static checks and the Unity 2022.3.62 runtime C#
reference compile passed. **Unity Editor import, editor-script compilation, Play
mode and FPS acceptance remain unverified.**

## What was produced

- 17 FBX files in `Assets/Resources/Models/`: nine vehicle bodies, three building
  modules, four character variants, and the civilian compatibility key
  `character.fbx`.
- 31 isolated PNG textures under `Assets/Resources/Models/Textures/<asset>/`,
  plus four license/notice files: 52 model-directory files, approximately 11 MB.
- Reproducible Blender preparation script: `tools/unity_model_pipeline.py`.
- Unity editor import/controller setup: `Assets/Editor/AtaginskSetup.cs`.
  Importer material search is set to `Everywhere`; texture names are unique per
  asset to avoid ambiguous global lookup.
- Runtime integration in `ModelLibrary`, `CarVisual`, `CarControl`, `Humanoid`,
  player/jail/FSB code, while retaining the requested public API.
- `CREDITS.md`, including the required CC-BY attribution for the Cybertruck.
- Five diagnostic before/after mesh previews in `Documentation/Screenshots/`.
  These are software renders, **not Unity screenshots**.

## Checks actually completed here

### Blender re-import and portable texture audit

The final FBX files were imported again from the workspace with Blender 4.5
`bpy`. The final audit was run with both `/tmp/ataginsk-output` and
`/tmp/ataginsk-source` temporarily unavailable, so it could not pass by falling
back to those temporary paths. Result: `ERRORS []`. The final FBX binary
scan also found no `/tmp` or `/home/user` texture paths: references are relative
to each FBX and its isolated `Textures/` directory.

| Asset group | Result |
| --- | --- |
| Vehicle bodies | 9 FBX; no wheel/tire/tyre mesh remains; bottom Z = 0 within import tolerance |
| Buildings | 3 FBX; source walls/windows/doors/roof retained; bottom Z = 0 |
| Characters | 4 variants plus `character.fbx`; six clips per character |
| Clips | Idle/Walk/Run/Punch/Sit/Arrest present; names may have an FBX armature prefix |
| Accessories | FSB and driver-cap meshes have vertex groups and Armature modifiers |
| Textures | All image references resolved from the workspace in the portable Blender audit |
| Inventory | 17 FBX + 31 PNG + 4 license/notice files = 52 files, approximately 11 MB |
| Units | All 17 FBX files have `UnitScaleFactor = 1.0` and `OriginalUnitScaleFactor = 1.0` |

Measured rest-pose dimensions in Blender coordinates (X, Y, Z; Z is up):

| Asset | Dimensions (m) |
| --- | --- |
| sedan | 1.85 × 4.60 × 1.331 |
| hatch | 1.75 × 4.00 × 1.388 |
| sport | 1.90 × 4.40 × 1.081 |
| SUV | 2.00 × 4.80 × 1.664 |
| pickup | 2.00 × 5.40 × 1.653 |
| van | 2.00 × 5.20 × 2.067 |
| bus | 2.50 × 10.50 × 2.832 |
| cyber | 2.10 × 5.60 × 1.553 |
| police | 1.90 × 4.80 × 1.378 |
| building1 | 16.081 × 5.771 × 9.40 (3 source floors) |
| building2 | 11.979 × 4.901 × 12.40 (4 source floors) |
| building3 | 8.448 × 8.133 × 15.40 (3 source floors + 2 added floors) |

Building3's source contains three facade levels, not five. The pipeline copies
real facade geometry for the two added levels and moves the original roof as a
band; it does not replace the building with procedural boxes. The other two
building sources retain their original floor counts.

### Actual deformation, not just clip names

A second audit assigned each imported action and its Blender 4.5 action slot,
evaluated the depsgraph, and compared skinned mesh vertices at different frames.
All six clips produced vertex motion. Maximum start/mid vertex displacement was
approximately 0.135 m for Walk, 0.261 m for Run, 0.634 m for Punch, 0.332 m for
Sit, 0.556 m for Arrest and 0.049 m for Idle. Accessory skinning was present;
accessory vertices move when their bound bones are animated.

The Sit pose was inspected numerically: knees point toward the character's front,
shins remain vertical, and the lowest body vertex at the sampled sitting frame is
approximately `Z = +0.00194` (above the ground plane).

### C# syntax

A tree-sitter C# parse was run over all 31 Unity C# files, including the editor
setup, after the latest `Sound.cs` and importer changes. Result: `ERRORS 0`.
This is a syntax check, **not** a Unity Editor or Play-mode test.

### Unity 2022.3 runtime C# reference compile

A GitHub Actions job compiled all 30 runtime scripts under `Assets/Scripts/`
against `UnityEngine.Modules` **2022.3.62** using `netstandard2.1`. The job
finished with `conclusion: success` and no C# compiler errors:

- Workflow: `.github/workflows/unity-compile.yml`
- Run: https://github.com/zakriden-commits/-/actions/runs/51809527487
- Runtime source checked at: `aa2be6db8a49d640d5a389158767deeb19554c9b`
- The same run also passed the required Unity module manifest check.

This is a real Roslyn/reference-assembly compile of the runtime code, but it is
not a Unity Editor import, an editor-assembly compile, or a Play-mode test. The
workflow remains in the repository to catch future runtime CS errors on this
branch.

### Diagnostic mesh previews

`Documentation/Screenshots/` contains sedan, humanoid and all three building
before/after pairs. They were generated by exporting Blender mesh data and using
a CPU depth-buffer rasterizer. They are useful for catching geometry/placement
problems, but do not verify Unity materials, avatar mapping, animation playback,
foot contact or rendering performance. In particular, the humanoid preview does
not sample the palette texture and is not a visual acceptance screenshot.

## External Unity Safe Mode feedback

The user opened the `Game/` project in Unity 2022.3.62f2 and supplied Safe Mode
console captures. The fixes cover the complete reported set, not just the first
screen of errors:

- Added `com.unity.modules.vehicles` `1.0.0` for `WheelCollider` (CS1069).
- Added `com.unity.modules.imgui` `1.0.0` for `GUI`, `GUIStyle` and `GUIContent`
  (CS0103/CS1069).
- Kept `Font`, `TextMesh`, `TextAnchor` and `TextAlignment` on Unity's
  TextRendering API. Do **not** add `com.unity.modules.textrendering` to the
  Unity 2022.3 manifest: that package is not available in this Editor version
  and would cause a package-resolution error.
- Added `tools/unity_compile/check_manifest.py` and a CI step that checks the
  required module dependencies in both project copies.
- Renamed the private `CameraRig.camera` field to `viewCamera` (CS0108).
- Removed `WheelCollider.targetCamber`; that member does not exist in Unity
  2022.3 (CS1061). Zero camber needs no assignment; visual camber belongs on a
  wheel `Transform` if requested later.
- Replaced nonexistent `Color.darkGray` with an explicit RGBA color (CS1117).
- Replaced `AssetDatabase.isScanning`, which is absent from the Unity 2022.3
  API, with `EditorApplication.isUpdating`/`isCompiling` in the editor setup.

The runtime reference compile described above passed after these changes. A full
Unity Editor reimport and an empty-console check are still required for the
editor assembly and imported assets.

## Unity acceptance still requiring a Unity 2022.3 installation

The sandbox has no Unity Editor, C# compiler, or Windows x64 runtime. Therefore
the following are **not verified** and must not be reported as passed:

- Unity import of every FBX and Humanoid avatar mapping;
- Unity Editor compilation of `Assets/Editor` and an empty console after reimport;
- Play at the station, third-person camera, ten physical cars, braking/drift;
- visual foot sliding, animation transitions, and accessory appearance in Unity;
- taxi/bus jobs, F12 purchases, FSB/jail/thief flow end to end;
- HUD/minimap/audio/post-processing rendering;
- FPS ≥40 on a mid-range PC;
- before/after Unity screenshots.

On a Unity workstation, open the project, run
**Ataginsk → Setup models and animator** if the automatic editor initializer did
not run, then perform Play-mode smoke tests and capture the requested screenshots.

## Reproduce the model preparation and audit

With Blender 4.5 Python/bpy available:

```bash
python tools/unity_model_pipeline.py \
  --source-dir /path/to/pristine-sources \
  --output-dir /path/to/generated-models \
  --cyber-source /path/to/cybertruck.glb
```

Copy the generated `.fbx` files and `Textures/` into
`Assets/Resources/Models/`, then import them in Unity. For a portable Blender
texture audit, temporarily make the original source/output directories
unavailable before re-importing the copied FBX files; relative FBX texture
references must resolve inside the workspace.

The final preparation run completed with zero export warnings/errors. The
portable re-import audit, syntax audit, and Unity 2022.3.62 runtime reference
compile described above are the checks that were actually run. Editor import,
editor compilation, and Play-mode acceptance remain outstanding.
