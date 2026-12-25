"""Create the decorative playable-house exterior from a pristine kampung_house.glb."""
import argparse
import os
from pathlib import Path

import bpy, bmesh
from mathutils import Matrix

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--source', type=Path, required=True, help='Pristine full kampung_house.glb')
parser.add_argument('--output', type=Path, required=True, help='Destination house_playable.glb')
args = parser.parse_args()
SOURCE = str(args.source.resolve())
OUTPUT = str(args.output.resolve())
os.makedirs(os.path.dirname(OUTPUT), exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SOURCE)
# Bake the glTF node transform into the single source mesh.
for obj in list(bpy.data.objects):
    if obj.type=='MESH':
        if obj.data.users>1: obj.data=obj.data.copy()
        obj.data.transform(obj.matrix_world)
        obj.parent=None
        obj.matrix_world=Matrix.Identity(4)

# Keep the main house, not its porch.  Bisect first so the cut is clean rather
# than a ragged set of whole triangles.
obj=next(o for o in bpy.data.objects if o.type=='MESH')
mesh=obj.data
bm=bmesh.new(); bm.from_mesh(mesh)
# These materials belong to the porch, not the playable house body.
porch_materials={'floor_tiles','wall_white','bulb'}
remove=[f for f in bm.faces if mesh.materials[f.material_index] and mesh.materials[f.material_index].name in porch_materials]
if remove: bmesh.ops.delete(bm,geom=remove,context='FACES')
# Remove the source door leaf; the game's animated door remains in that opening.
remove=[]
for f in bm.faces:
    mat=mesh.materials[f.material_index]
    if not mat or mat.name!='timber': continue
    center=f.calc_center_median()
    if abs(center.y+3.5)<0.18 and abs(center.x)<0.75 and center.z<2.7:
        remove.append(f)
if remove: bmesh.ops.delete(bm,geom=remove,context='FACES')
geom=list(bm.verts)+list(bm.edges)+list(bm.faces)
bmesh.ops.bisect_plane(bm,geom=geom,dist=0.00001,plane_co=(0,-3.6,0),plane_no=(0,-1,0),clear_outer=False,clear_inner=False)
remove=[f for f in bm.faces if f.calc_center_median().y < -3.6001]
if remove: bmesh.ops.delete(bm,geom=remove,context='FACES')
# Remove loose porch vertices/edges left by face deletion.
loose=[v for v in bm.verts if not v.link_faces]
if loose: bmesh.ops.delete(bm,geom=loose,context='VERTS')

# Piecewise-linear front elevation mapping.  The source door and right window
# land exactly on the game's existing front door (-3.4) and kitchen window
# (+2.3), while the overall body fills the authored -6..4 x -8..2 footprint.
keys=[(-4.82,-6.82),(-4.0,-6.0),(-3.3,-5.6),(-1.7,-4.4),(-0.7,-3.925),(0.7,-2.875),(1.7,1.8),(3.3,2.8),(4.0,4.0),(4.82,4.82)]
def map_x(x):
    if x<=keys[0][0]: return keys[0][1]+(x-keys[0][0])
    if x>=keys[-1][0]: return keys[-1][1]+(x-keys[-1][0])
    for (a,oa),(b,ob) in zip(keys,keys[1:]):
        if a<=x<=b:
            t=(x-a)/(b-a)
            return oa+(ob-oa)*t
    return x
for v in bm.verts:
    x,y,z=v.co
    v.co.x=map_x(x)
    # Blender -Y is glTF +Z.  Main source walls y=-3.5..3.5 become
    # world z=+2..-8, with the original ground plane retained.
    v.co.y=y*(10.0/7.0)+3.0
    v.co.z=z*0.8
bm.to_mesh(mesh); bm.free(); mesh.update()
# Export a self-contained glTF with the original PBR textures embedded.
bpy.ops.export_scene.gltf(filepath=OUTPUT,export_format='GLB',export_animations=False,export_apply=True,export_yup=True)
print('WROTE',OUTPUT,os.path.getsize(OUTPUT),'bytes',len(mesh.vertices),'vertices',len(mesh.polygons),'polygons')
print('BOUNDS',tuple(round(min(v.co[i] for v in mesh.vertices),3) for i in range(3)),tuple(round(max(v.co[i] for v in mesh.vertices),3) for i in range(3)))
