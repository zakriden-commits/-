# Unity and realistic-asset validation report

Date: 2026-12-25  
Branch: `arena/92e326e0-repo`  
Status: realistic web/Unity assets, humanoid gait integration, provenance, and the legacy-font fix are prepared. Static FBX checks, the PWA build, unit tests, deterministic browser gameplay checks, and an offline PWA reload pass. **Unity 2022.3 Editor import, editor-script compilation, Play Mode, and representative hardware full-composer FPS ≥40 remain unverified.**

## Current asset inventory

- 18 FBX files in `Assets/Resources/Models/`: nine vehicle bodies, four realistic character variants plus the civilian compatibility key, three replacement building modules, and `traffic_light.fbx`.
- 73 isolated PNG/JPG texture files under `Assets/Resources/Models/Textures/`.
- 10 license/notice files under `Assets/Resources/Models/Licenses/`, including the Asia 3D Assets and Gurugram Life notices.
- Seven web GLBs in `public/models/` and `Game/public/models/`: `people-m.glb`, `people-f.glb`, `kampung_house.glb`, `shophouse.glb`, `apartment_block.glb`, `traffic_light.glb`, and the derived `house_playable.glb`.
- Reproducible preparation tools: `tools/realistic_asset_pipeline.py` and `tools/make_playable_house.py`, mirrored under `Game/tools/`.
- Provenance: `REALISTIC_ASSETS.md` and `CREDITS.md`, mirrored into the Unity package and web `public/` output.

The realistic buildings and traffic light are decorative. The authored house/shop interiors, collision layout, doorways, interactions, and shopfront remain authoritative. `housePlayable` is an exterior-only overlay; procedural world and humanoid fallbacks remain available when an optional asset cannot be loaded.

## Font resolution

Both `Assets/Scripts/Core/Art.cs` and `Game/Assets/Scripts/Core/Art.cs` use:

```csharp
Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
```

The old `Arial.ttf` references are removed. Font commit `e0928e7` was pushed before the later realistic-asset working-tree changes.

## Static FBX and texture audit

A Blender 4.5 `bpy` re-import was run against the actual workspace files in `Assets/Resources/Models/`, not only a temporary export directory. All 18 FBX files imported successfully with `ERRORS []`. The audit checked mesh/polygon counts, dimensions, actions, image existence, packed images, and absolute `/tmp` or `/home/user` paths in the FBX bytes.

All five realistic character FBX files contain six actions: `Idle`, `Walk`, `Run`, `Punch`, `Sit`, and `Talk`. They do not contain `Jog` or `Arrest`; the web library retains its additional source clips, while the legacy procedural fallback retains its own pose path. This is a portable Blender/FBX check, not a Unity import or avatar-mapping test.

Replacement static models re-imported with these Blender-coordinate dimensions:

| Asset | Meshes | Polygons | Dimensions (m) |
| --- | ---: | ---: | --- |
| `building1.fbx` | 1 | 1,386 | 9.613 × 10.329 × 5.645 |
| `building2.fbx` | 1 | 3,428 | 4.5 × 12.64 × 13.48 |
| `building3.fbx` | 1 | 16,772 | 24 × 16.2 × 43.6 |
| `traffic_light.fbx` | 4 | 163 | 5.741 × 0.785 × 6.26 |

## PWA build, tests, and offline behavior

- `npm run build`: passed; `dist/game.js` is approximately 775.9 KB.
- `npm test`: all five suites passed (`world`, `hud`, `playthrough`, `wake`, and `features`).
- Browser asset probes loaded the realistic models, traffic-light materials, and 14 source animation clips without browser errors.
- The normal player selects Walk for ordinary movement and Sprint for actual sprint intent. NPC chase state is passed explicitly. Unity preparation maps `Sprint_Loop` to `Run`; `Jog_Fwd_Loop` remains a source/diagnostic clip rather than the gameplay run take.
- `sw.js` precaches all seven local GLBs in cache `islamwork-v5`. A Chromium probe waited for the service worker, reloaded online to obtain control, then reloaded with the browser context offline. The offline scene created 11 NPCs and both realistic character bases, loaded all seven model keys, and reported `errors: []`.

## Deterministic browser gameplay route

A Chromium probe drove the real `Game._updatePlaying` path at fixed 1/60-second steps with real keyboard and pointer-look input events. It did not teleport the player or manually toggle collision boxes. The route used the Easy difficulty preset.

Verified in the final run:

1. The scripted wake-up completed and the nightstand interaction awarded 120 ₴.
2. The closed house door blocked forward movement at the authored door collider.
3. Opening the door made the house → street route traversable.
4. The shop's automatic door opened and the shop entrance was traversable.
5. The player walked the authored aisles and collected all three required products.
6. The return-home route completed with the door closed, `stage: done`, `state: end`, three products, 120 ₴, and zero catches.
7. Traffic-light phases changed during the run, and the browser reported `errors: []`.

A separate steady `KeyF` probe sampled six normal-input frames. Each frame had exactly one active `Sprint_Loop` action at weight 1; no harness alias or manual clip substitution was used, and `errors` was empty. This verifies gameplay logic, collision, and clip selection with the real loaded scene. It is not a real-time rAF/FPS measurement. Browser captures were inspected, but software-rendered visual output is not a substitute for GPU/Unity visual acceptance.

## Animation diagnostics

- Full visible idle mesh height measured approximately **1.797–1.8 m** after fitting, with soles near zero. The rest target is 1.8 m; outfit-specific grounding offsets are cached per source gender/outfit.
- Shoe-vertex contact diagnostics measured approximately **0.96–0.98 m/s** for Walk, **6.03–6.08 m/s** for the unused gameplay Jog source take, and **9.39–9.65 m/s** for Sprint at rate 1. Gameplay playback rates are calibrated to these stance speeds without changing movement velocity.
- The supplied Sitting take is a held seated pose: only 3 of 23 tracks change over time, while the hip and leg transforms hold the seated posture. Web sampling confirmed the lowered hips and bent legs. No replacement animation was invented. Unity Play Mode confirmation of that clip and avatar mapping remains outstanding.
- Optional cap/hat, vest/badge, apron, and scarf overlays are original lightweight geometry attached to the recorded Head/Spine rest transforms. They follow animation and do not replace the source garments or collision.

## Performance acceptance

The sandbox has no hardware GPU. Chromium used SwiftShader, and rAF stalled even though individual composer calls completed. A GPU-synchronized software probe at 400×300 measured a high-quality composer median of approximately **729.5 ms/frame**; this is not representative hardware performance and must not be reported as an FPS pass.

A representative full-composer **FPS ≥40** measurement on a mid-range GPU remains outstanding. Fast/direct rendering is available as a quality option, but it does not prove the high-quality composer target.

## Unity acceptance still required

No working local Unity 2022.3 Editor installation was available. The following are **not verified** and must not be reported as passed:

- Unity import of every FBX, texture, avatar mapping, and animation take.
- Unity Editor compilation of `Assets/Editor` and an empty console after reimport.
- Play Mode at the station, third-person camera, physical vehicles, braking/drift, sitting, and gameplay interactions.
- Unity material, foot-contact, animation-transition, accessory, HUD, audio, and post-processing appearance.
- Taxi/bus jobs, F12 purchases, FSB/jail/thief flow, and end-to-end Unity gameplay. The current realistic FBX files have no `Arrest` take; the legacy fallback remains available.
- Representative full-composer FPS ≥40 on a mid-range PC.
- Before/after Unity screenshots.

On a Unity 2022.3 workstation, open the project, run **Ataginsk → Setup models and animator** if the automatic initializer did not run, then perform the Play-mode and rendering checks above.

## Historical Unity notes

The earlier report recorded a successful Roslyn reference compile against Unity 2022.3.62 runtime modules at commit `aa2be6d`, plus Safe Mode fixes for vehicle/imgui modules, camera naming, camber, color, and editor API usage. That compile predates the current realistic-asset and font changes and is not current Editor acceptance. The workflow remains in the repository for future compile checks.

## Import and vehicle correction pass — 2026-12-25

The latest working-tree pass addresses two source-level causes visible in the
supplied Unity screenshots, without claiming an Editor/Play Mode pass:

- `AtaginskSetup.OnPreprocessModel` now has Unity's required no-argument
  signature. `OnPostprocessModel(GameObject)` remains the post-import callback.
  The previous pre-import signature could make Unity's reflection invocation
  fail with `TargetParameterCountException`.
- Texture setup now searches imported `Texture2D` assets rather than the
  non-asset `TextureImporter` type. Normal maps and packed ARM/ORM/MS data maps
  are configured as linear data before material creation where Unity invokes
  the preprocessor.
- FBX inspection found that the current `FBX_SCALE_NONE` pipeline stores unit
  conversion in both node transforms and the file header. The importer retains
  `Convert Units`; no extra 0.01/100 correction is applied without a Unity
  import test.
- Vehicle physics uses four child wheel objects under the car Rigidbody rather
  than trying to add four `WheelCollider` components to one GameObject. Setup
  reuses the child hierarchy after a domain reload and handles a failed
  `AddComponent` without dereferencing null.
- Root and `Game/` copies of both scripts are synchronized. The local downloaded
  source archives are ignored rather than included in the deliverable.

Static checks completed in this pass: both package manifests contain the five
required Unity modules, `git diff --check` passes, and all 18 current FBX files
have the expected `UnitScaleFactor=1` metadata. These checks do **not** verify
Unity editor-script compilation, material appearance, wheel handling, or
Play Mode. The Strax house/props remain an unintegrated candidate; its transform
and license review is still required before replacing any existing interior.

## Package

`Game.zip` is regenerated from the `Game/` project after the asset, provenance, report, and font changes. The archive excludes generated `dist/`, `node_modules/`, screenshots, logs, and local editor state; it includes the Unity assets, web GLBs, source mirrors, licenses, and reproducible tools. Archive verification checks required font, realistic model, provenance, license, and tool entries and runs `testzip` before replacing the deliverable.
