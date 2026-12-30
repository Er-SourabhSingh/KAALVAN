"""Writes the painted tigress into the Unity project.

Run:  blender -b <output folder>/tigress.blend -P tigress_export.py -- <output folder>
Hair direction (tangent space) and length travel in UV2 and UV3; the fur shader reads them.
"""
import bpy, os, shutil, sys
import numpy as np

SRC = os.path.abspath(sys.argv[sys.argv.index('--') + 1])
ART = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', '_Project', 'Art', 'Animals', 'Tigress')); os.makedirs(ART, exist_ok=True)
body, rig = bpy.data.objects['TigressBody'], bpy.data.objects['Tigress']; me = body.data; n = len(me.vertices)
hair = np.empty(n * 3, np.float32); me.attributes['hair'].data.foreach_get('vector', hair); hair = hair.reshape(-1, 3); L = np.linalg.norm(hair, axis=1)
no = np.empty(n * 3, np.float32); me.vertices.foreach_get('normal', no); d = np.where(L[:, None] > 1e-6, hair / np.maximum(L, 1e-6)[:, None], no.reshape(-1, 3))
# Skinned meshes turn with the bones, so the direction is stored relative to normal and tangent in the shader; UV2 and UV3 carry it here.
me.calc_tangents(uvmap=me.uv_layers[0].name); loops = len(me.loops); vi = np.empty(loops, np.int32); me.loops.foreach_get('vertex_index', vi)
g = lambda a: (lambda x: (me.loops.foreach_get(a, x), x.reshape(-1, 3))[1])(np.empty(loops * 3, np.float32))
t, nn, b = g('tangent'), g('normal'), g('bitangent'); dl = d[vi]
uv2, uv3 = me.uv_layers.new(name='HairDir'), me.uv_layers.new(name='HairLen')
uv2.data.foreach_set('uv', np.stack([(dl * t).sum(1), (dl * b).sum(1)], -1).ravel().astype(np.float32))
uv3.data.foreach_set('uv', np.stack([(dl * nn).sum(1), L[vi]], -1).ravel().astype(np.float32)); me.free_tangents()
m = bpy.data.materials.new('Tigress'); me.materials.clear(); me.materials.append(m)
part = np.empty(len(me.polygons), np.int32); me.attributes['part'].data.foreach_get('value', part)
m2 = bpy.data.materials.new('TigressFace'); me.materials.append(m2)
for p, k in zip(me.polygons, part): p.material_index = int(k > 0)       # eyes, lids, ears and whiskers get no fur layers
rig.location = (0, 0, 0); bpy.context.scene.frame_set(0); bpy.context.scene.frame_end = bpy.context.scene.frame_start + int(bpy.context.scene['walk'][1])
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=os.path.join(ART, 'Tigress.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False,
                         bake_anim=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions='all' in sys.argv, bake_anim_simplify_factor=0, mesh_smooth_type='FACE', use_tspace=False, axis_forward='-Z', axis_up='Y')
for f in ('albedo', 'normal', 'fur'): shutil.copy(os.path.join(SRC, f'tigress_{f}.png'), ART)
print('EXPORTED', ART, os.listdir(ART))
