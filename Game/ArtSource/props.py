"""Village things, made by rules. Run: blender -b --factory-startup -P props.py
Drum: a two-headed barrel drum (dhol) worn at the belly. Origin between the wearer's feet, he looks along -Y. Form: general knowledge (label R)."""
import bpy, math, os
bpy.ops.wm.read_factory_settings(use_empty=True); V, F = [], []; seg = 18; Z = .92; Y = -.235
rows = [(-.215, .004), (-.215, .112), (-.200, .120), (-.12, .142), (0, .152), (.12, .142), (.200, .120), (.215, .112), (.215, .004)]
for x, r in rows: V += [(x, Y + r * math.cos(2 * math.pi * i / seg), Z + r * math.sin(2 * math.pi * i / seg)) for i in range(seg)]
for j in range(len(rows) - 1):
    for i in range(seg): k = (i + 1) % seg; F.append((j * seg + i, j * seg + k, (j + 1) * seg + k, (j + 1) * seg + i))
n = 14; b = len(V)                                                                   # the strap round the neck
for i in range(n + 1):
    q = math.pi * i / n; x, z, y = .205 * math.cos(q), Z + .12 + .42 * math.sin(q), Y + .02 + .20 * math.sin(q); V += [(x, y - .018, z), (x, y + .018, z)]
F += [(b + 2 * i, b + 2 * i + 1, b + 2 * i + 3, b + 2 * i + 2) for i in range(n)]
me = bpy.data.meshes.new('Drum'); me.from_pydata(V, [], F); o = bpy.data.objects.new('Drum', me); bpy.context.scene.collection.objects.link(o); [setattr(p, 'use_smooth', True) for p in me.polygons]; bpy.context.view_layer.objects.active = o; o.select_set(True)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.uv.smart_project(); bpy.ops.object.mode_set(mode='OBJECT')
ART = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', '_Project', 'Art', 'Equipment')); bpy.ops.export_scene.fbx(filepath=os.path.join(ART, 'Drum.fbx'), use_selection=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y'); print('REPORT Drum', sum(len(p.vertices) - 2 for p in me.polygons), 'triangles')
