"""Prepare the realistic, externally sourced models for Unity and the PWA.

The source files are pristine downloads and are never modified.  Blender's
Python module is used for FBX conversion because Unity 2022.3 imports FBX,
whereas the web build uses the original glTF files.  Character exports keep
one outfit and one hairstyle, remove skin hidden by that outfit, and retain
all source animation clips.  The source GLBs are copied to the web directory
so its loader can offer several outfits without downloading a separate file
for every appearance.

Example (with bpy and its native runtime libraries available)::

    python tools/realistic_asset_pipeline.py \
      --source-dir /path/to/pristine-glbs \
      --unity-dir Assets/Resources/Models \
      --web-dir public/models

Expected source names are people-m.glb, people-f.glb, kampung_house.glb,
shophouse.glb, apartment_block.glb and traffic_light.glb.  See
REALISTIC_ASSETS.md for their upstream URLs and license notices.
"""
from __future__ import annotations

import argparse
import base64
import shutil
import struct
import tempfile
from pathlib import Path

import bpy
import bmesh
from mathutils import Matrix, Vector

from unity_model_pipeline import export_fbx, reset, select_only


ACTION_NAMES = {
    "Idle_Loop": "Idle",
    "Walk_Loop": "Walk",
    "Sprint_Loop": "Run",
    "Jog_Fwd_Loop": "Jog",
    "Punch_Jab": "Punch",
    "Punch_Cross": "PunchCross",
    "Sitting_Idle_Loop": "Sit",
    "Idle_Talking_Loop": "Talk",
    "Driving_Loop": "Drive",
    "Hit_Chest": "Hit",
    "Death01": "Death",
    "Jump_Loop": "Jump",
    "Swim_Fwd_Loop": "Swim",
    "Dance_Loop": "Dance",
}
# Unity only needs the gameplay takes.  The PWA keeps all fourteen clips in
# the original GLBs; avoiding a second copy of every take keeps the mirrored
# Unity packages small enough for phones and for the repository archive.
UNITY_ACTIONS = {"Idle", "Walk", "Run", "Punch", "Sit", "Talk"}

# The different outfits make the Unity variants visibly different while using
# the same CC0 MakeHuman body, skin weights and retargeted animation library.
CHARACTER_VARIANTS = {
    "civilian": {"outfit": "tee", "hair": 0, "beard": True},
    "taxi": {"outfit": "shirt", "hair": 1, "beard": False},
    "bus": {"outfit": "work", "hair": 2, "beard": False},
    "fsb": {"outfit": "office", "hair": 0, "beard": False},
}


def log(message: str) -> None:
    print("[realistic-assets] " + message, flush=True)


def mesh_objects() -> list:
    return [obj for obj in bpy.data.objects if obj.type == "MESH"]


def bounds(objects) -> tuple[Vector, Vector]:
    points = []
    for obj in objects:
        if obj.type != "MESH":
            continue
        points.extend(obj.matrix_world @ vertex.co for vertex in obj.data.vertices)
    if not points:
        raise ValueError("No mesh vertices to measure")
    return (
        Vector(tuple(min(point[i] for point in points) for i in range(3))),
        Vector(tuple(max(point[i] for point in points) for i in range(3))),
    )


def bake_static_transforms(objects, center_footprint: bool) -> None:
    """Bake glTF's node transforms into vertices and put the origin on ground."""
    for obj in objects:
        if obj.data.users > 1:
            obj.data = obj.data.copy()
        world = obj.matrix_world.copy()
        obj.data.transform(world)
        obj.parent = None
        obj.matrix_world = Matrix.Identity(4)
    low, high = bounds(objects)
    center = (low + high) * 0.5
    offset = Vector((
        -center.x if center_footprint else 0.0,
        -center.y if center_footprint else 0.0,
        -low.z,
    ))
    translation = Matrix.Translation(offset)
    for obj in objects:
        obj.data.transform(translation)
        obj.data.update()
    # Empty glTF nodes are not needed by Unity's static model importer.
    for obj in list(bpy.data.objects):
        if obj.type == "EMPTY":
            bpy.data.objects.remove(obj, do_unlink=True)


def filter_body_for_outfit(body, outfit: str) -> None:
    """Remove body triangles covered by the selected garment.

    The MakeHuman source stores a bit mask and an original-vertex index map in
    mesh extras.  Blender imports those as ID properties.  Filtering here (as
    opposed to merely hiding overlapping garments) prevents skin from poking
    through cuffs, hems and collars in both Unity and the web build.
    """
    mesh = body.data
    hide = mesh.get("hide")
    encoded_map = mesh.get("mhIndex")
    if not hide or not encoded_map or outfit not in hide:
        log("body mask unavailable for %s; retaining full body" % outfit)
        return
    mask = base64.b64decode(hide[outfit])
    raw_map = base64.b64decode(encoded_map)
    if len(raw_map) % 2:
        raise ValueError("Invalid MakeHuman vertex index map")
    vertex_map = struct.unpack("<%dH" % (len(raw_map) // 2), raw_map)

    def hidden(vertex_index: int) -> bool:
        mapped = vertex_map[vertex_index]
        return (mask[mapped >> 3] >> (mapped & 7)) & 1

    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    remove = [face for face in bm.faces if any(hidden(v.index) for v in face.verts)]
    if remove:
        bmesh.ops.delete(bm, geom=remove, context="FACES")
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    log("filtered %s body: %d vertices, %d polygons" %
        (outfit, len(mesh.vertices), len(mesh.polygons)))


def prepare_character_actions(armature) -> None:
    """Give clips Unity-friendly names and make every NLA take exportable."""
    for action in list(bpy.data.actions):
        if action.name in ACTION_NAMES:
            action.name = ACTION_NAMES[action.name]
        action.use_fake_user = True
    for action in list(bpy.data.actions):
        if action.name not in UNITY_ACTIONS:
            bpy.data.actions.remove(action)
    if armature.animation_data is None:
        armature.animation_data_create()
    animation_data = armature.animation_data
    animation_data.action = None
    for track in list(animation_data.nla_tracks):
        if not any(strip.action is not None and strip.action.name in UNITY_ACTIONS
                   for strip in track.strips):
            animation_data.nla_tracks.remove(track)
            continue
        # glTF import creates muted tracks.  Leaving them muted silently drops
        # takes from FBX, so explicitly enable each source clip.
        track.mute = False
        track.is_solo = False
        for strip in track.strips:
            if strip.action is not None:
                track.name = strip.action.name
                strip.name = strip.action.name
                strip.mute = False
                strip.influence = 1.0
    bpy.context.scene.render.fps = 24
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 61


def process_character(source: Path, unity_dir: Path, export_dir: Path, slug: str, variant: dict) -> None:
    reset()
    bpy.ops.import_scene.gltf(filepath=str(source))
    armature = next((obj for obj in bpy.data.objects if obj.type == "ARMATURE"), None)
    body = bpy.data.objects.get("body")
    if armature is None or body is None:
        raise ValueError("Character source must contain a rig and body: " + str(source))

    outfit = variant["outfit"]
    hair_index = variant["hair"]
    hair = next((obj for obj in mesh_objects()
                 if obj.name.startswith("hair__%d__" % hair_index)), None)
    if hair is None:
        raise ValueError("Character source has no hair index %d" % hair_index)
    filter_body_for_outfit(body, outfit)

    keep = {armature, body, hair}
    for obj in mesh_objects():
        name = obj.name
        if name in {"eyes", "brows", "lashes"}:
            keep.add(obj)
        elif name.startswith("outfit__%s__" % outfit):
            keep.add(obj)
        elif variant.get("beard") and name in {"beard", "moonchh"}:
            keep.add(obj)
    for obj in list(bpy.data.objects):
        if obj not in keep:
            bpy.data.objects.remove(obj, do_unlink=True)
    prepare_character_actions(armature)
    select_only(list(keep))
    # Export under one shared resource name.  The FBX then references one
    # shared Textures/character directory instead of duplicating the same
    # MakeHuman images for every gameplay variant.
    temporary_output = export_dir / "character.fbx"
    export_fbx(temporary_output, list(keep), animated=True, all_bones=False, simplify=0.1)
    output = unity_dir / ("character_" + slug + ".fbx")
    shutil.copyfile(temporary_output, output)
    log("character %s: outfit=%s hair=%s actions=%d" %
        (slug, outfit, hair.name, len(bpy.data.actions)))
    if slug == "civilian":
        shutil.copyfile(output, unity_dir / "character.fbx")


def process_static(source: Path, unity_dir: Path, key: str, center_footprint: bool = True) -> None:
    reset()
    bpy.ops.import_scene.gltf(filepath=str(source))
    objects = mesh_objects()
    if not objects:
        raise ValueError("Static source has no mesh: " + str(source))
    bake_static_transforms(objects, center_footprint)
    select_only(objects)
    export_fbx(unity_dir / (key + ".fbx"), objects, animated=False)
    low, high = bounds(objects)
    log("%s: %d meshes, dimensions %s" %
        (key, len(objects), tuple(round(high[i] - low[i], 3) for i in range(3))))


def copy_web_assets(source: Path, web_dir: Path) -> None:
    web_dir.mkdir(parents=True, exist_ok=True)
    names = [
        "people-m.glb", "people-f.glb", "kampung_house.glb",
        "shophouse.glb", "apartment_block.glb", "traffic_light.glb",
    ]
    for name in names:
        target = web_dir / name
        shutil.copyfile(source / name, target)
        log("web asset %s (%d bytes)" % (name, target.stat().st_size))


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source-dir", type=Path, required=True)
    parser.add_argument("--unity-dir", type=Path, required=True)
    parser.add_argument("--web-dir", type=Path, required=True)
    args = parser.parse_args()
    source = args.source_dir.resolve()
    unity_dir = args.unity_dir.resolve()
    web_dir = args.web_dir.resolve()
    unity_dir.mkdir(parents=True, exist_ok=True)
    (unity_dir / "Textures").mkdir(exist_ok=True)

    with tempfile.TemporaryDirectory(prefix="ataginsk-characters-") as temporary:
        export_dir = Path(temporary)
        for slug, variant in CHARACTER_VARIANTS.items():
            process_character(source / "people-m.glb", unity_dir, export_dir, slug, variant)
        shared_textures = export_dir / "Textures" / "character"
        if shared_textures.exists():
            shutil.copytree(shared_textures, unity_dir / "Textures" / "character", dirs_exist_ok=True)
    process_static(source / "kampung_house.glb", unity_dir, "building1")
    process_static(source / "shophouse.glb", unity_dir, "building2")
    process_static(source / "apartment_block.glb", unity_dir, "building3")
    # Keep the pole at its authored origin; the horizontal signal arm should
    # not be recentred as though it were a vehicle footprint.
    process_static(source / "traffic_light.glb", unity_dir, "traffic_light", center_footprint=False)
    copy_web_assets(source, web_dir)
    log("done")


if __name__ == "__main__":
    main()
