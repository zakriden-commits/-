# Realistic asset provenance

Updated: 2026-12-25  
Branch: `arena/92e326e0-repo`

This file records the external sources used by the realistic replacement pass. The original downloads are not modified. The preparation scripts create the Unity FBX files and the derived playable-house exterior; the web loader uses local GLB files and retains procedural fallbacks if an optional request fails.

## Asia 3D Assets — buildings and traffic light

- **Title/author:** “Asia 3D Assets” by **PandhuWibowo**.
- **Source:** https://github.com/PandhuWibowo/asia-3d-assets
- **License:** [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The full license and the upstream credits are included under `Assets/Resources/Models/Licenses/` and mirrored in `Game/Assets/Resources/Models/Licenses/`.
- **Required credit:** “Asia 3D Assets” by PandhuWibowo, https://github.com/PandhuWibowo/asia-3d-assets, licensed under CC BY 4.0. Changes are described below.

The following pristine LOD GLBs were used (the triangle counts identify the selected upstream LOD):

| Upstream file | Used as | Local preparation |
| --- | --- | --- |
| `assets/buildings/apartment_block/apartment_block_lod2.glb` | `apartment_block.glb` → `building3.fbx` | Baked transforms, centred footprint, grounded at zero, exported as FBX; decorative background block only. |
| `assets/buildings/kampung_house/kampung_house_lod1.glb` | `kampung_house.glb` → `building1.fbx` | Baked transforms, centred footprint, grounded at zero; neighbouring-house facade only. |
| `assets/buildings/shophouse/shophouse_lod1.glb` | `shophouse.glb` → `building2.fbx` | Baked transforms, centred footprint, grounded at zero; decorative shophouse row. |
| `assets/street/traffic_light/traffic_light_lod2.glb` | `traffic_light.glb` → `traffic_light.fbx` | Baked transforms with the authored pole origin retained; separate red/amber/green signal materials are switched at runtime. |

The source repository's own `CREDITS.md` also identifies **Poly Haven** photo textures (CC0), **Microsoft Rocketbox** modified bodies/faces (MIT), **CMU motion capture** terms, OpenStreetMap data (ODbL), and MIT build scripts. Those upstream notices are preserved in `Assets/Resources/Models/Licenses/Asia-3D-Assets-CREDITS.md`, `Asia-3D-Assets-LICENSE-Rocketbox.txt`, and `Asia-3D-Assets-LICENSE-Tools-MIT.txt`. This checkout uses the building/street assets listed above, not the repository's character animation files.

### Derived playable-house exterior

`house_playable.glb` is a **new derivative** of the pristine full `kampung_house.glb`, not a replacement for the authored interior. `tools/make_playable_house.py` removes the porch and static door leaf, maps the remaining exterior to the existing house footprint, and exports a self-contained GLB. The game keeps the authored floors, walls, animated door, interactions, and collision layout authoritative. The mesh is only an exterior overlay; procedural geometry remains the fallback.

Regenerate it with Blender's Python module and a pristine full source GLB:

```bash
python tools/make_playable_house.py \
  --source /path/to/pristine/kampung_house.glb \
  --output /path/to/house_playable.glb
```

## Gurugram Life — realistic people and animation

- **Source repository:** https://github.com/rateeshtrivedi/python
- **Nested project:** `gurugram-life`
- **Files used:** `gurugram-life/public/models/people-m.glb.gz` and `people-f.glb.gz` (decompressed to local `people-m.glb` and `people-f.glb`).
- **Bodies, skin, clothes, hair, eyes:** MakeHuman / MPFB2 community assets, packaged by **humanforge 0.5.0**, [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
- **Animation:** **Quaternius Universal Animation Library**, [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/), retargeted by the upstream Gurugram Life people builder.
- **Upstream notices:** `Gurugram-Life-LICENSE-MakeHuman-CC0.txt` and `Gurugram-Life-LICENSE-Quaternius-CC0.txt` are included in the same license directories and in `public/licenses/`.

The upstream builder shapes average adult male/female bodies, fits clothing and hair, removes printed logos, creates facial hair from face geometry, and retargets the animation library. This project's `tools/realistic_asset_pipeline.py` additionally selects outfits/hair for the Unity character variants, filters body triangles hidden by the selected garment, retains six gameplay takes per Unity character, and exports FBX/textures. The web GLBs retain the source's fourteen animation clips and multiple outfits for runtime dressing. Runtime fitting, clothing colour changes, grounding, and gait playback are described in `src/core/realistic-humanoid.js`.

## Local changes and integration boundary

- LOD selection, metric scaling, grounding, transform baking, FBX export, texture isolation, and character variant preparation are reproducible with `tools/realistic_asset_pipeline.py`.
- The realistic buildings and traffic lights are decorative replacements. They do not replace the authored house/shop interiors, doorways, interaction positions, or collision shapes.
- `housePlayable` is an exterior-only overlay. If a model request fails, the existing procedural world and humanoid fallback remain available.
- The web run state uses the source `Sprint_Loop` take; Unity preparation maps that take to `Run`. Walk and Sprint playback rates are calibrated from measured stance speeds without changing movement input or velocity. `Jog_Fwd_Loop` remains in the web source library for diagnostics, but is not the gameplay run take.
- Optional cap/hat, vest/badge, apron, and scarf options are lightweight bone-attached overlays in `RealisticHumanoid`; the source garments remain visible and the procedural fallback retains its original accessories.
- The PWA service worker precaches all seven local GLBs, including both people libraries and the playable-house exterior, for offline launch.
- Both `Art.cs` copies resolve the old `Arial.ttf` reference to Unity's `LegacyRuntime.ttf`.
- See `CREDITS.md` for the older Kenney, Quaternius, Vuena, and Cybertruck assets that remain in the project.

## Validation boundary

The browser build, deterministic gameplay route, and offline reload checks are recorded in `UNITY_REPORT.md`. They are not Unity Editor validation or hardware FPS acceptance. Unity 2022.3 Editor import, editor-script compilation, Play Mode, and representative full-composer FPS ≥40 still require a Unity workstation/GPU.
