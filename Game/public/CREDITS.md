# Credits and asset licenses

The Unity models in `Assets/Resources/Models/` use CC0, CC-BY, MIT, and the
stated third-party terms below. The Blender preparation scripts do not modify
the downloaded sources. See [REALISTIC_ASSETS.md](REALISTIC_ASSETS.md) for the
exact source paths, LOD selection, and regeneration commands.

## Realistic replacement assets

### Asia 3D Assets — buildings and traffic light

- **Title/author:** “Asia 3D Assets” by **PandhuWibowo**.
- **Source:** https://github.com/PandhuWibowo/asia-3d-assets
- **License:** [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
- **Used for:** the apartment block, village house, shophouse, and traffic-light
  LOD meshes and their textures.
- **Changes:** selected upstream LODs; baked transforms, centred/grounded the
  static meshes, exported FBX/textures, and derived `house_playable.glb` by
  removing the porch/static door leaf and fitting the remaining exterior to the
  authored house footprint. The playable interior, door, interactions, and
  collision layout are not replaced.
- **Notices:** `Assets/Resources/Models/Licenses/Asia-3D-Assets-LICENSE.txt`,
  `Asia-3D-Assets-CREDITS.md`, and `Asia-3D-Assets-LICENSE-Rocketbox.txt`.
  The upstream credits also cover Poly Haven CC0 textures, Microsoft
  Rocketbox MIT components, CMU mocap terms, OpenStreetMap ODbL data, and MIT
  build scripts. These notices are mirrored in `Game/` and `public/licenses/`.

### Gurugram Life — realistic people and animation

- **Source:** https://github.com/rateeshtrivedi/python (`gurugram-life`).
- **Files:** `public/models/people-m.glb.gz` and `people-f.glb.gz`, decompressed
  for the local web/Unity pipeline.
- **Bodies and appearance:** MakeHuman / MPFB2 community assets, packaged by
  **humanforge 0.5.0**, [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
- **Animation:** **Quaternius Universal Animation Library**, CC0 1.0,
  retargeted by the upstream people builder.
- **Changes:** outfit/hair selection, hidden-body triangle filtering, FBX and
  texture export, runtime clothing colour changes, fitting/grounding, and
  gameplay animation playback. The web GLBs retain the source's fourteen clips
  and multiple outfits. The web run state uses `Sprint_Loop` (prepared as
  Unity `Run`); optional bone-attached cap, vest, apron, scarf, and badge
  overlays are original project geometry, not additional third-party assets.
- **Notices:** `Gurugram-Life-LICENSE-MakeHuman-CC0.txt` and
  `Gurugram-Life-LICENSE-Quaternius-CC0.txt` in the license directories and
  `public/licenses/`.

The remaining Unity models are derived from the following sources. The Blender
preparation script is `tools/unity_model_pipeline.py`; it does not modify the
downloaded sources.

## Kenney — Car Kit 3.1

- **Author:** Kenney, https://www.kenney.nl
- **Source used for this checkout:** https://github.com/Arslan12216775/kenney_car-kit
- **License:** Creative Commons Zero 1.0 (CC0), https://creativecommons.org/publicdomain/zero/1.0/
- **License copy:** `Assets/Resources/Models/Licenses/Kenney-CarKit-License.txt`
- **Used for:** `sedan`, `hatch`, `sport`, `suv`, `pickup`, `van`, and `police` bodies.
- **Changes:** wheel/tire meshes removed, front direction aligned to Unity +Z,
  dimensions fitted to the car profiles, transforms baked, bottom grounded at
  zero, and body meshes joined. The game creates its own four wheels.

## Quaternius — LowPoly Models

- **Author:** Quaternius, https://quaternius.com and https://www.patreon.com/quaternius
- **Source used for this checkout:** https://github.com/beep2bleep/FreeAssetsByKenneyNLandQuaternius
- **License:** CC0 1.0 Universal / Public Domain Dedication,
  https://creativecommons.org/publicdomain/zero/1.0/
- **License copy:** `Assets/Resources/Models/Licenses/Quaternius-License.txt`
- **Used for:** `bus`, `building1`, `building2`, and `building3` source geometry.
- **Changes:** bus orientation and dimensions fitted. Building modules preserve
  the source walls, windows, doors and roof, with metric scaling, grounding and
  signs. Building3 originally has three facade levels; the pipeline adds two
  levels by copying its real facade band and moves the original roof as a band
  to produce the requested five-floor module.

## Vuena — 8 Free Blocky Characters (legacy fallback)

- **Author:** Vuena
- **Source:** https://github.com/Vuena/free-low-poly-characters-cc0
- **License:** CC0 1.0 Universal (Public Domain Dedication),
  https://creativecommons.org/publicdomain/zero/1.0/legalcode
- **License copy:** `Assets/Resources/Models/Licenses/Vuena-License.txt`
- **Used for:** the legacy procedural/blocky humanoid fallback and its
  Mixamo-compatible skeleton; the current realistic Unity character FBX files
  instead use the MakeHuman/Quaternius sources described above.
- **Changes:** four legacy clothing variants, bone-skinned taxi/bus caps and
  FSB balaclava/white mask/vest, and newly authored Sit/Arrest takes in the
  legacy preparation path. The source pack does not contain Sit or Arrest;
  those two actions are generated by that pipeline rather than attributed to
  Vuena. They are not represented as takes in the replacement realistic FBX
  files.

## Tesla Cybertruck — hashikemu

- **Title:** “Tesla Cybertruck”
- **Author:** **hashikemu**
- **Original model:** https://skfb.ly/6QSBr
- **License:** Creative Commons Attribution 4.0 International (CC-BY 4.0),
  https://creativecommons.org/licenses/by/4.0/
- **Distribution used for this checkout:** `models/truck.glb` in
  https://github.com/AnthonE/oneshot (see the repository's `NOTICE`).
- **Changes:** the upstream preparation removed the far LOD/cracked-glass
  decal and separated the wheels. This project's pipeline removes all wheel
  meshes from the exported body, aligns and scales the body, grounds it, and
  writes isolated texture files. The game adds procedural wheels and physics.
- **Additional CC0 materials named by the upstream notice:** ambientCG
  **Metal009** and **Rubber004**, https://ambientcg.com (CC0).
- **Focused notice copy:** `Assets/Resources/Models/Licenses/Cybertruck-NOTICE.txt`.
  The upstream repository's MIT code license is not the Cybertruck's license.

The Cybertruck is **not** CC0. Its author attribution and CC-BY 4.0 license
must remain with redistributions of `cyber.fbx` and its textures.

## Engine and runtime

The project targets Unity 2022.3.62f2 LTS, Built-in Render Pipeline, and the
old Input Manager. No URP/HDRP, Cinemachine, TextMeshPro, Input System, or
other third-party runtime package is required by the Unity gameplay scripts.
Blender's FBX/GLTF importers and exporters are used only by the preparation
pipeline.
