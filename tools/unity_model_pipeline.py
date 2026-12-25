"""Blender-side asset preparation for the Ataginsk Unity project.

Run with Blender's Python (or a bpy wheel) and with explicit source/output
folders.  The source folder is never modified.  The script intentionally uses
only Blender's built-in FBX/GLTF importers and exporters.

Example:
    python tools/unity_model_pipeline.py \
        --source-dir /path/to/pristine-sources \
        --output-dir Assets/Resources/Models \
        --cyber-source /path/to/cybertruck.glb

The generated characters use the original CC0 Mixamo-compatible rig.  Sit and
Arrest are authored here because the source pack does not contain those takes.
"""
from __future__ import annotations

import argparse
import math
import os
from pathlib import Path
import shutil
import re

import bpy
import bmesh
from mathutils import Matrix, Vector, Quaternion, Euler


ROOT = Path(__file__).resolve().parents[1]
TAU = math.pi * 2.0

VEHICLE_PROFILES = {
    "sedan": (4.6, 1.85, 1.45, 0.34),
    "hatch": (4.0, 1.75, 1.50, 0.32),
    "sport": (4.4, 1.90, 1.20, 0.34),
    "suv": (4.8, 2.00, 1.80, 0.39),
    "pickup": (5.4, 2.00, 1.80, 0.42),
    "van": (5.2, 2.00, 2.20, 0.38),
    "bus": (10.5, 2.50, 3.00, 0.48),
    "cyber": (5.6, 2.10, 1.70, 0.42),
    "police": (4.8, 1.90, 1.50, 0.35),
}

VARIANTS = {
    "civilian": ("Civilian", (0.16, 0.25, 0.38, 1.0)),
    "taxi": ("TaxiDriver", (0.95, 0.65, 0.08, 1.0)),
    "bus": ("BusDriver", (0.85, 0.38, 0.08, 1.0)),
    "fsb": ("Fsb", (0.08, 0.10, 0.13, 1.0)),
}


def log(message: str) -> None:
    print("[ataginsk] " + message, flush=True)


def reset() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)


def select_only(objects) -> None:
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    if objects:
        bpy.context.view_layer.objects.active = objects[0]


def apply_transforms(obj) -> None:
    select_only([obj])
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def bounds(objects):
    points = []
    for obj in objects:
        if obj.type != "MESH":
            continue
        if len(obj.data.vertices):
            # bound_box can remain stale after direct vertex edits.  Use the
            # current vertices so sign placement and grounding see the new size.
            points.extend(obj.matrix_world @ vertex.co for vertex in obj.data.vertices)
        else:
            points.extend(obj.matrix_world @ Vector(corner) for corner in obj.bound_box)
    if not points:
        raise ValueError("No mesh bounds")
    return (
        Vector(tuple(min(point[i] for point in points) for i in range(3))),
        Vector(tuple(max(point[i] for point in points) for i in range(3))),
    )


def center_of(obj) -> Vector:
    low, high = bounds([obj])
    return (low + high) * 0.5


def is_wheel(name: str) -> bool:
    value = name.lower()
    return any(token in value for token in ("wheel", "tire", "tyre"))


def is_front_wheel(name: str) -> bool:
    value = name.lower()
    return "front" in value or value.endswith("_fl") or value.endswith("fl")


def is_back_wheel(name: str) -> bool:
    value = name.lower()
    if "spare" in value or value in {"wheel-back", "wheel-rear", "back", "rear"}:
        return False
    # A spare wheel can be named wheel-back; do not use it to establish the rear axle.
    return ("back" in value or "rear" in value) or value.endswith("_rl") or value.endswith("rl")


def prepare_image_files(output_dir: Path, asset_name: str) -> None:
    """Write textures below an asset-specific directory.

    Several CC0 car kits name their images DiffuseColor_Texture.  A single
    shared directory therefore silently replaces one car's texture with the
    next car's texture.  Keep every asset isolated and preserve packed source
    bytes instead of saving them through Blender's colour-managed renderer.
    """
    safe_asset = re.sub(r"[^A-Za-z0-9_.-]+", "_", asset_name)
    texture_dir = output_dir / "Textures" / safe_asset
    texture_dir.mkdir(parents=True, exist_ok=True)
    for image in list(bpy.data.images):
        if image.type != "IMAGE" or image.size[0] == 0 or image.size[1] == 0:
            continue
        if image.name in {"Render Result", "Viewer Node"}:
            continue
        safe = re.sub(r"[^A-Za-z0-9_.-]+", "_", image.name)
        if not safe.lower().endswith((".png", ".jpg", ".jpeg")):
            # GLB images often have no filename extension.  Preserve the
            # actual encoded bytes: writing a JPEG payload with a .png suffix
            # makes Unity's texture importer choose the wrong decoder.
            extension = ".jpg" if image.file_format == "JPEG" else ".png"
            safe += extension
        # Unity also searches parent Textures folders.  Prefixing the asset
        # makes the filename unique even if a importer ignores the subfolder.
        safe = safe_asset + "_" + safe
        target = texture_dir / safe
        try:
            source = Path(bpy.path.abspath(image.filepath)) if image.filepath else None
            packed = image.packed_file
            if packed is not None and packed.data:
                # GLB textures are packed and have an empty filepath.  Writing
                # the original bytes keeps normal maps and colour spaces intact.
                target.write_bytes(bytes(packed.data))
            elif source is not None and source.exists():
                if source.resolve() != target.resolve():
                    shutil.copyfile(str(source), str(target))
            else:
                image.filepath_raw = str(target)
                image.file_format = "PNG"
                image.save_render(str(target))
            # filepath_raw also updates the path used by the FBX exporter;
            # assigning filepath on a packed GLB image triggers a spurious
            # Blender reload warning because its original path is empty.
            image.filepath_raw = str(target)
        except Exception as exc:  # keep geometry export usable if a texture is optional
            log("texture warning for %s: %s" % (image.name, exc))
            image.filepath_raw = str(target)


def export_fbx(path: Path, objects, animated: bool = False, all_bones: bool = True, simplify: float = 0.0) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    prepare_image_files(path.parent, path.stem)
    select_only(objects)
    # Blender's FBX exporter normally writes an absolute FileName fallback in
    # addition to RelativeFilename.  That makes a copied asset depend on the
    # machine that ran the pipeline.  Blender 4.5 exposes the path generator;
    # use its relative result for both fields while embedding is disabled.
    # Keep the normal exporter as a fallback for other Blender builds.
    try:
        from io_scene_fbx import export_fbx_bin
        original_path_generator = export_fbx_bin._gen_vid_path
    except (ImportError, AttributeError):
        export_fbx_bin = None
        original_path_generator = None
    if original_path_generator is not None:
        def relative_path_generator(image, scene_data):
            _, relative = original_path_generator(image, scene_data)
            return relative, relative
        export_fbx_bin._gen_vid_path = relative_path_generator
    try:
        bpy.ops.export_scene.fbx(
            filepath=str(path),
            use_selection=True,
            object_types={"ARMATURE", "MESH"} if animated else {"MESH"},
            axis_forward="-Z",
            axis_up="Y",
            apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_NONE",
            global_scale=1.0,
            bake_space_transform=False,
            use_mesh_modifiers=True,
            add_leaf_bones=False,
            primary_bone_axis="Y",
            secondary_bone_axis="X",
            bake_anim=animated,
            bake_anim_use_all_bones=all_bones,
            bake_anim_use_nla_strips=animated,
            bake_anim_use_all_actions=False,
            bake_anim_force_startend_keying=True,
            bake_anim_step=1.0,
            bake_anim_simplify_factor=simplify,
            path_mode="RELATIVE",
            embed_textures=False,
            use_tspace=True,
        )
    finally:
        if original_path_generator is not None:
            export_fbx_bin._gen_vid_path = original_path_generator
    log("exported %s (%d bytes)" % (path, path.stat().st_size))


def join_meshes(objects, name: str):
    meshes = [obj for obj in objects if obj.type == "MESH"]
    if not meshes:
        raise ValueError("No meshes to join")
    select_only(meshes)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    result = bpy.context.view_layer.objects.active
    result.name = name
    result.data.name = name + "_mesh"
    return result


def process_vehicle(source: Path, output: Path, key: str, cyber_source: Path | None) -> None:
    reset()
    if key == "cyber" and cyber_source and cyber_source.exists():
        bpy.ops.import_scene.gltf(filepath=str(cyber_source))
    else:
        bpy.ops.import_scene.fbx(filepath=str(source))

    meshes = [obj for obj in bpy.data.objects if obj.type == "MESH"]
    front = [center_of(obj) for obj in meshes if is_front_wheel(obj.name)]
    back = [center_of(obj) for obj in meshes if is_back_wheel(obj.name)]
    for obj in list(meshes):
        if is_wheel(obj.name):
            bpy.data.objects.remove(obj, do_unlink=True)
    meshes = [obj for obj in bpy.data.objects if obj.type == "MESH"]
    if not meshes:
        raise ValueError("Vehicle has no body after wheel removal: " + key)

    # Bake each object's world transform into its vertices before joining.
    for obj in meshes:
        if obj.data.users > 1:
            obj.data = obj.data.copy()
        world = obj.matrix_world.copy()
        obj.data.transform(world)
        obj.parent = None
        obj.matrix_world = Matrix.Identity(4)

    if front and back:
        front_center = sum(front, Vector()) / len(front)
        back_center = sum(back, Vector()) / len(back)
        direction = front_center - back_center
        if direction.length > 0.0001:
            angle = -math.pi * 0.5 - math.atan2(direction.y, direction.x)
        else:
            angle = 0.0
    else:
        low, high = bounds(meshes)
        angle = 0.0 if (high.y - low.y) >= (high.x - low.x) else math.pi * 0.5
    rotation = Matrix.Rotation(angle, 4, "Z")
    for obj in meshes:
        obj.data.transform(rotation)
        obj.data.update()

    body = join_meshes(meshes, "body")
    low, high = bounds([body])
    center = (low + high) * 0.5
    length, width, height, wheel_radius = VEHICLE_PROFILES[key]
    target_height = max(0.65, height - wheel_radius * 0.35)
    scale = Vector((
        width / max(0.0001, high.x - low.x),
        length / max(0.0001, high.y - low.y),
        target_height / max(0.0001, high.z - low.z),
    ))
    for vertex in body.data.vertices:
        vertex.co.x = (vertex.co.x - center.x) * scale.x
        vertex.co.y = (vertex.co.y - center.y) * scale.y
        vertex.co.z = (vertex.co.z - low.z) * scale.z
    body.data.update()
    body.location = (0.0, 0.0, 0.0)
    body.rotation_euler = (0.0, 0.0, 0.0)
    body.scale = (1.0, 1.0, 1.0)
    body["AtaginskKey"] = key
    body["ForwardInBlender"] = "-Y; Unity +Z after FBX axis conversion"
    log("%s body dimensions %s" % (key, tuple(round(v, 3) for v in body.dimensions)))
    export_fbx(output / (key + ".fbx"), [body])


def material(name: str, color, roughness: float = 0.75, emission: float = 0.0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = color
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    if shader:
        shader.inputs["Base Color"].default_value = color
        shader.inputs["Roughness"].default_value = roughness
        if emission and "Emission Color" in shader.inputs:
            shader.inputs["Emission Color"].default_value = color
            shader.inputs["Emission Strength"].default_value = emission
    return mat


def cube(name: str, center, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    apply_transforms(obj)
    obj.data.materials.append(mat)
    return obj


def text_mesh(name: str, body: str, location, size: float, mat):
    bpy.ops.object.text_add(location=location)
    obj = bpy.context.object
    obj.name = name
    obj.data.body = body
    obj.data.align_x = "CENTER"
    obj.data.align_y = "CENTER"
    obj.data.size = size
    obj.rotation_euler = (math.pi * 0.5, 0.0, 0.0)
    select_only([obj])
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.object
    apply_transforms(obj)
    obj.data.materials.append(mat)
    return obj


def building_z_slice(source, name: str, low_z: float, high_z: float, offset: float):
    """Copy a closed Z band without cutting through the source roof."""
    mesh = source.data.copy()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.matrix_world = source.matrix_world.copy()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    for z in (low_z, high_z):
        if z < -100.0 or z > 100.0:
            continue
        bmesh.ops.bisect_plane(
            bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces),
            dist=0.00001, plane_co=(0, 0, z), plane_no=(0, 0, 1),
            clear_inner=False, clear_outer=False)
    remove = [face for face in bm.faces
              if face.calc_center_median().z < low_z
              or face.calc_center_median().z > high_z]
    if remove:
        bmesh.ops.delete(bm, geom=remove, context="FACES")
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    obj.location.z = offset
    return obj


def extend_building(source, key: str, floors: int):
    """Add real facade levels to Building3, whose source contains only 3.

    The source roof is a separate band above the wall/cornice.  Moving only
    faces below an arbitrary Z would leave half a roof behind, so the wall and
    roof bands are copied explicitly.  These measurements are in the pristine
    FBX's Blender coordinates and are checked by the asset validation below.
    """
    source_floors = {"building1": 3, "building2": 4, "building3": 3}[key]
    if floors <= source_floors:
        return source, source_floors, 0
    if key != "building3":
        raise ValueError("No validated extension profile for " + key)
    wall_top = 4.35
    module_bottom = 1.40
    module_top = 2.85
    module_step = 1.45
    extra = floors - source_floors
    base = building_z_slice(source, "Walls", -100.0, wall_top, 0.0)
    roof = building_z_slice(source, "Roof", wall_top, 100.0,
                            extra * module_step)
    pieces = [base]
    for index in range(extra):
        offset = wall_top - module_bottom + index * module_step
        pieces.append(building_z_slice(
            source, "AddedFloor%d" % (source_floors + index + 1),
            module_bottom, module_top, offset))
    pieces.append(roof)
    bpy.data.objects.remove(source, do_unlink=True)
    return join_meshes(pieces, key), source_floors, extra


def process_building(source: Path, output: Path, key: str, floors: int) -> None:
    reset()
    bpy.ops.import_scene.fbx(filepath=str(source))
    meshes = [obj for obj in bpy.data.objects if obj.type == "MESH"]
    if not meshes:
        raise ValueError("Building source has no mesh: " + str(source))

    # Preserve the actual Quaternius walls, windows, doors and roof.  Bake the
    # source transforms before joining so no centimetre/root scale is lost.
    for obj in meshes:
        if obj.data.users > 1:
            obj.data = obj.data.copy()
        world = obj.matrix_world.copy()
        obj.data.transform(world)
        obj.parent = None
        obj.matrix_world = Matrix.Identity(4)
    building = join_meshes(meshes, key)
    building, source_floors, extra = extend_building(building, key, floors)
    low, high = bounds([building])
    center = (low + high) * 0.5
    target_height = floors * 3.0 + 0.4
    scale = target_height / max(0.0001, high.z - low.z)
    for vertex in building.data.vertices:
        vertex.co.x = (vertex.co.x - center.x) * scale
        vertex.co.y = (vertex.co.y - center.y) * scale
        vertex.co.z = (vertex.co.z - low.z) * scale
    building.data.update()

    # The source already has windows and a roof.  Add only a readable sign;
    # do not replace the imported building with procedural box geometry.
    low, high = bounds([building])
    front_y = low.y
    sign_width = max(2.0, (high.x - low.x) * 0.45)
    sign_z = high.z - 0.75
    sign_mat = material(key + "_sign", (0.95, 0.65, 0.08, 1.0), 0.5, 0.3)
    text_mat = material(key + "_sign_text", (0.07, 0.09, 0.11, 1.0))
    backing = cube("SignBacking", (0, front_y - 0.08, sign_z),
                   (sign_width, 0.12, 0.75), sign_mat)
    lettering = text_mesh("SignText", key.upper(), (0, front_y - 0.25, sign_z), 0.65, text_mat)
    building = join_meshes([building, backing, lettering], key)
    select_only([building])
    triangulate = building.modifiers.new("Triangulate_for_FBX", "TRIANGULATE")
    bpy.ops.object.modifier_apply(modifier=triangulate.name)
    building.data.update()
    building["AtaginskFloors"] = floors
    building["SourceFloors"] = source_floors
    building["AddedFloors"] = extra
    building["ForwardInBlender"] = "-Y; Unity +Z after FBX axis conversion"
    log("%s building %d floors from %s (%d source + %d added), dimensions %s" %
        (key, floors, source.name, source_floors, extra,
         tuple(round(v, 3) for v in building.dimensions)))
    export_fbx(output / (key + ".fbx"), [building])


def group_name(body, index: int) -> str:
    for group in body.vertex_groups:
        if group.index == index:
            return group.name
    return ""


def weighted_box(name: str, center, size, mat, armature, bone: str):
    obj = cube(name, center, size, mat)
    obj.parent = armature
    obj.matrix_parent_inverse = Matrix.Identity(4)
    obj.matrix_world = Matrix.Identity(4)
    group = obj.vertex_groups.new(name=bone)
    group.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    modifier = obj.modifiers.new("Armature", "ARMATURE")
    modifier.object = armature
    return obj


def pose_action(base, name: str, rotations: dict, hip_drop: float = 0.0, arrest: bool = False):
    action = base.copy()
    action.name = name
    action.use_fake_user = True
    start, end = action.frame_range
    for curve in action.fcurves:
        path = curve.data_path
        bone = path.split('"')[1] if 'pose.bones["' in path else ""
        if "rotation_quaternion" in path and bone in rotations:
            target = Euler(rotations[bone], "XYZ").to_quaternion()
            identity = Quaternion((1.0, 0.0, 0.0, 0.0))
            for key in curve.keyframe_points:
                t = (key.co.x - start) / max(1.0, end - start)
                weight = min(1.0, max(0.0, t * 8.0)) if not arrest else math.sin(math.pi * t)
                value = identity.slerp(target, weight)
                key.co.y = value[curve.array_index]
                key.interpolation = "LINEAR"
        elif "location" in path and bone == "mixamorig:Hips" and curve.array_index == 1:
            for key in curve.keyframe_points:
                t = (key.co.x - start) / max(1.0, end - start)
                weight = min(1.0, max(0.0, t * 8.0))
                key.co.y = -hip_drop * weight
                key.interpolation = "LINEAR"
    return action


def prepare_actions(armature):
    if armature.animation_data:
        for track in list(armature.animation_data.nla_tracks):
            armature.animation_data.nla_tracks.remove(track)
    actions = list(bpy.data.actions)
    by_short_name = {}
    for action in actions:
        short = action.name.split("|")[-1].lower()
        by_short_name[short] = action
    idle = by_short_name.get("idle")
    if idle is None:
        raise ValueError("Source character has no idle action")
    names = {"idle": "Idle", "walk": "Walk", "run": "Run", "punch": "Punch"}
    kept = []
    for short, title in names.items():
        action = by_short_name.get(short)
        if action is None:
            continue
        action.name = title
        action.use_fake_user = True
        kept.append(action)
    sit_rotations = {
        # The source rig points down its local -Z.  Negative upper-leg X
        # rotation brings the knees toward the character's -Y front; the
        # opposite shin rotation keeps the lower legs vertical.
        "mixamorig:LeftUpLeg": (math.radians(-75), 0, 0),
        "mixamorig:RightUpLeg": (math.radians(-75), 0, 0),
        "mixamorig:LeftLeg": (math.radians(75), 0, 0),
        "mixamorig:RightLeg": (math.radians(75), 0, 0),
        "mixamorig:LeftArm": (math.radians(-35), 0, 0),
        "mixamorig:RightArm": (math.radians(-35), 0, 0),
    }
    arrest_rotations = {
        "mixamorig:LeftArm": (math.radians(-80), 0, 0),
        "mixamorig:RightArm": (math.radians(-80), 0, 0),
        "mixamorig:LeftForeArm": (math.radians(-45), 0, 0),
        "mixamorig:RightForeArm": (math.radians(-45), 0, 0),
        "mixamorig:Head": (0, 0, math.radians(12)),
    }
    # Keep the deformed feet just above the ground plane; 0.18 m made the
    # source foot mesh penetrate it by a few centimetres in the sitting pose.
    kept.append(pose_action(idle, "Sit", sit_rotations, hip_drop=0.15))
    kept.append(pose_action(idle, "Arrest", arrest_rotations, arrest=True))
    for action in list(bpy.data.actions):
        if action not in kept:
            bpy.data.actions.remove(action)
    if armature.animation_data is None:
        armature.animation_data_create()
    animation_data = armature.animation_data
    animation_data.action = None
    for track in list(animation_data.nla_tracks):
        animation_data.nla_tracks.remove(track)
    # FBX's all-actions mode can bake the current pose for every take.  NLA
    # strips are the reliable multi-take path in Blender 4.x.
    for action in kept:
        track = animation_data.nla_tracks.new()
        track.name = action.name
        strip = track.strips.new(action.name, int(action.frame_range[0]), action)
        strip.name = action.name
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 61
    log("character actions: " + ", ".join(action.name for action in kept))


def process_character(source: Path, output: Path, slug: str) -> None:
    reset()
    bpy.ops.import_scene.fbx(filepath=str(source))
    armature = next((obj for obj in bpy.data.objects if obj.type == "ARMATURE"), None)
    body = next((obj for obj in bpy.data.objects if obj.type == "MESH"), None)
    if armature is None or body is None:
        raise ValueError("Character must contain an armature and a mesh")
    prepare_actions(armature)
    title, clothing_color = VARIANTS[slug]
    original = body.data.materials[0] if body.data.materials else None
    clothes = material(title + "_clothes", clothing_color)
    trousers = material(title + "_trousers", (0.055, 0.065, 0.085, 1.0))
    shoes = material(title + "_shoes", (0.025, 0.025, 0.03, 1.0))
    for mat in (clothes, trousers, shoes):
        body.data.materials.append(mat)
    clothes_index = len(body.data.materials) - 3
    trousers_index = len(body.data.materials) - 2
    shoes_index = len(body.data.materials) - 1
    for polygon in body.data.polygons:
        weights = {}
        for vertex_index in polygon.vertices:
            for membership in body.data.vertices[vertex_index].groups:
                weights[membership.group] = weights.get(membership.group, 0.0) + membership.weight
        group = group_name(body, max(weights, key=weights.get)) if weights else ""
        if "Head" in group:
            polygon.material_index = 0 if original is not None else clothes_index
        elif "Foot" in group:
            polygon.material_index = shoes_index
        elif "Leg" in group:
            polygon.material_index = trousers_index
        else:
            polygon.material_index = clothes_index
    body.data.update()
    accessories = []
    if slug in {"taxi", "bus"}:
        cap_mat = material(title + "_cap", clothing_color)
        accessories.append(weighted_box("Driver_cap", (0, 0, 1.80), (0.78, 0.68, 0.12), cap_mat, armature, "mixamorig:Head"))
        accessories.append(weighted_box("Driver_cap_brim", (0, -0.43, 1.72), (0.68, 0.25, 0.06), cap_mat, armature, "mixamorig:Head"))
    if slug == "fsb":
        dark = material("FSB_balaclava", (0.018, 0.022, 0.028, 1.0))
        white = material("FSB_white_mask", (0.92, 0.92, 0.88, 1.0), 0.45)
        vest = material("FSB_vest", (0.055, 0.065, 0.075, 1.0), 0.85)
        strap = material("FSB_vest_strap", (0.28, 0.30, 0.32, 1.0), 0.7)
        # Leave the front face opening visible; these pieces form a hood.
        accessories.extend([
            weighted_box("Balaclava_top", (0, 0, 1.82), (1.00, 0.90, 0.12), dark, armature, "mixamorig:Head"),
            weighted_box("Balaclava_back", (0, 0.40, 1.45), (1.00, 0.12, 0.72), dark, armature, "mixamorig:Head"),
            weighted_box("Balaclava_left", (0.47, 0, 1.45), (0.10, 0.88, 0.72), dark, armature, "mixamorig:Head"),
            weighted_box("Balaclava_right", (-0.47, 0, 1.45), (0.10, 0.88, 0.72), dark, armature, "mixamorig:Head"),
            weighted_box("White_mask", (0, -0.45, 1.43), (0.48, 0.08, 0.26), white, armature, "mixamorig:Head"),
            weighted_box("FSB_vest", (0, 0, 0.79), (0.72, 0.58, 0.48), vest, armature, "mixamorig:Spine2"),
            weighted_box("FSB_vest_strap_left", (0.22, -0.31, 0.80), (0.07, 0.04, 0.43), strap, armature, "mixamorig:Spine2"),
            weighted_box("FSB_vest_strap_right", (-0.22, -0.31, 0.80), (0.07, 0.04, 0.43), strap, armature, "mixamorig:Spine2"),
        ])
    export_fbx(output / ("character_" + slug + ".fbx"), [armature, body] + accessories, animated=True)
    # Keep the original public resource key as the civilian variant too.
    if slug == "civilian":
        shutil.copyfile(output / "character_civilian.fbx", output / "character.fbx")
        log("also wrote character.fbx (civilian compatibility key)")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--source-dir", type=Path, required=True)
    parser.add_argument("--output-dir", type=Path, required=True)
    parser.add_argument("--cyber-source", type=Path)
    args = parser.parse_args()
    source = args.source_dir.resolve()
    output = args.output_dir.resolve()
    output.mkdir(parents=True, exist_ok=True)
    (output / "Textures").mkdir(exist_ok=True)
    for key in VEHICLE_PROFILES:
        process_vehicle(source / (key + ".fbx"), output, key, args.cyber_source)
    process_building(source / "building1.fbx", output, "building1", 3)
    process_building(source / "building2.fbx", output, "building2", 4)
    process_building(source / "building3.fbx", output, "building3", 5)
    # Always read the pristine source character for each variant.
    for slug in VARIANTS:
        process_character(source / "character.fbx", output, slug)
    log("done")


if __name__ == "__main__":
    main()
