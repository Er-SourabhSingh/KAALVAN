"""The .500 double rifle and the Tahsildar's shotgun, made from measurements in HISTORICAL_EQUIPMENT.md (SPEC-22).

Run:  blender -b --factory-startup -P guns.py -- <output folder> [export]
The barrels point along -Y (forward in Unity), up is +Z. The origin is at the wrist of the stock, where the right hand holds it.
No maker's mark: the real one is not known. Lengths in metres.
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix
A = sys.argv[sys.argv.index('--') + 1:]; OUT = os.path.abspath(A[0]); os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
def mat(name, colour): m = bpy.data.materials.new(name); m.diffuse_color = (*colour, 1); return m
STEEL, WOOD, BRIGHT = mat('Steel', (.055, .06, .07)), mat('Wood', (.16, .075, .032)), mat('Bright', (.75, .72, .62))
P = lambda f, l, u: Vector((l, -f, u))

def skin(rings, n=16, caps=True):
    """rings: forward, side, up, half width, half height, squareness (2 = ellipse)"""
    bm = bmesh.new(); loops = []
    for f, l, u, w, h, k in rings:
        loop = []
        for i in range(n):
            a = 2 * math.pi * i / n; c, s = math.cos(a), math.sin(a); loop.append(bm.verts.new(P(f, l + w * math.copysign(abs(c) ** (2 / k), c), u + h * math.copysign(abs(s) ** (2 / k), s))))
        loops.append(loop)
    for a, b in zip(loops, loops[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    if caps: bm.faces.new(loops[0][::-1]); bm.faces.new(loops[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return bm
def put(bm, m, parts, smooth=35):
    me = bpy.data.meshes.new('p'); bm.to_mesh(me); bm.free(); me.materials.append(m); ob = bpy.data.objects.new('p', me); sc.collection.objects.link(ob)
    for p in me.polygons: p.use_smooth = True
    bpy.context.view_layer.objects.active = ob; ob.select_set(True); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(smooth)); ob.select_set(False); parts.append(ob); return ob
def box(f0, f1, w, u0, u1, m, parts, l=0): put(skin([(f0, l, (u0 + u1) / 2, w, (u1 - u0) / 2, 9), (f1, l, (u0 + u1) / 2, w, (u1 - u0) / 2, 9)], 12), m, parts)
def tube(f0, f1, l0, l1, u, r0, r1, bore, m, parts):
    """A barrel with a dark mouth."""
    k = [(f0, l0, u, r0, r0, 2), (f0 + (f1 - f0) * .12, l0 + (l1 - l0) * .12, u, r0 * .93, r0 * .93, 2), (f0 + (f1 - f0) * .4, l0 + (l1 - l0) * .4, u, r1 * 1.12, r1 * 1.12, 2), (f1, l1, u, r1, r1, 2), (f1, l1, u, bore, bore, 2), (f1 - .05, l1, u, bore, bore, 2)]
    put(skin(k, 18), m, parts)
def ring(f, u, rf, ru, thick, m, parts, a0=0, a1=360, l=0):
    pts = [(f + rf * math.cos(math.radians(a)), u + ru * math.sin(math.radians(a))) for a in range(a0, a1 + 1, 15)]; bm = bmesh.new(); loops = []
    for i, (x, z) in enumerate(pts):
        q = Vector((pts[min(i + 1, len(pts) - 1)][0] - pts[max(i - 1, 0)][0], pts[min(i + 1, len(pts) - 1)][1] - pts[max(i - 1, 0)][1])).normalized(); loops.append([bm.verts.new(P(x - q.y * thick * math.cos(b), l + thick * 1.6 * math.sin(b), z + q.x * thick * math.cos(b))) for b in (2 * math.pi * j / 6 for j in range(6))])
    for a, b in zip(loops, loops[1:]):
        for i in range(6): bm.faces.new((a[i], a[(i + 1) % 6], b[(i + 1) % 6], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); put(bm, m, parts)

def gun(name, barrel, radius, bore, rifle):
    parts = []; top = .046; b0 = .165
    # stock: butt, comb, wrist, head; drop at the heel 6 cm
    put(skin([(-.300, 0, -.058, .021, .062, 2.6), (-.292, 0, -.056, .022, .064, 2.6), (-.20, 0, -.036, .021, .050, 2.3), (-.11, 0, -.016, .019, .036, 2.1), (-.055, 0, -.004, .017, .024, 2), (0, 0, .004, .0165, .0205, 2), (.045, 0, .012, .019, .023, 2.4), (.075, 0, .018, .023, .027, 3.2)], 20), WOOD, parts)
    put(skin([(-.306, 0, -.058, .0205, .0615, 2.6), (-.299, 0, -.058, .0212, .0625, 2.6)], 20), STEEL, parts)
    # action and locks
    put(skin([(.070, 0, .014, .0235, .0235, 4), (.10, 0, .012, .0255, .027, 5), (.150, 0, .012, .026, .028, 5), (b0 + (0 if rifle else -.003), 0, .018, .026, .027, 5)], 20), STEEL, parts)
    for s in (1, -1): put(skin([(.030, s * .0195, .016, .003, .009, 2), (.060, s * .0238, .019, .004, .017, 2), (.115, s * .0262, .021, .003, .015, 2), (.140, s * .0262, .019, .002, .008, 2)], 14), STEEL, parts)
    box(.055, .105, .005, .036, .0415, STEEL, parts); put(skin([(.02, .003, .034, .004, .003, 2.5), (.06, 0, .0405, .006, .0025, 2.5)], 10), STEEL, parts)          # top lever
    for f in (.028, .052): ring(f + .012, -.012, .016, .016, .0018, STEEL, parts, 150, 235)                                                                  # two triggers
    ring(.045, -.014, .040, .030, .0021, STEEL, parts, 175, 365)
    # barrels side by side, rib, fore-end
    end = b0 + barrel
    for s in (1, -1): tube(b0, end, s * radius * 1.03, s * radius * .80, .024 if rifle else .0235, radius, radius * .70, bore, STEEL, parts)
    box(b0, end - .002, .0045, .030, .0405, STEEL, parts)
    put(skin([(b0 + .003, 0, .004, .025, .018, 2.8), (b0 + .10, 0, .002, .0235, .019, 2.5), (b0 + .20, 0, .006, .019, .014, 2.3), (b0 + .235, 0, .012, .012, .008, 2)], 18), WOOD, parts)
    # sights
    if rifle:
        f = b0 + .13; box(f, f + .003, .0018, .040, .0488, STEEL, parts, .0044); box(f, f + .003, .0018, .040, .0488, STEEL, parts, -.0044); box(f, f + .003, .0062, .040, .0466, STEEL, parts)
        box(end - .035, end - .012, .0035, .039, .042, STEEL, parts)
    put(skin([(end - .024, 0, .0515, .0014, .0014, 2), (end - .020, 0, .0515, .0014, .0014, 2)], 10), BRIGHT, parts)
    box(end - .0215, end - .0195, .0006, .040, .0508, STEEL, parts)
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); ob = bpy.context.object; ob.name = ob.data.name = name; ob.data.calc_loop_triangles()
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.cube_project(cube_size=.35); bpy.ops.object.mode_set(mode='OBJECT')
    print('REPORT', name, len(ob.data.loop_triangles), 'triangles, length', round(max(-v.co.y for v in ob.data.vertices) - min(-v.co.y for v in ob.data.vertices), 3), 'm', [m.name for m in ob.data.materials]); return ob
rifle = gun('Rifle500', .66, .0142, .0064, True); shotgun = gun('Shotgun12', .76, .0135, .0092, False)
# one brass cartridge, 76 mm long
c = []; put(skin([(0, 0, 0, .0077, .0077, 2), (.0015, 0, 0, .0077, .0077, 2), (.0016, 0, 0, .0066, .0066, 2), (.060, 0, 0, .0064, .0064, 2)], 14), BRIGHT, c); put(skin([(.060, 0, 0, .0062, .0062, 2), (.070, 0, 0, .0056, .0056, 2), (.076, 0, 0, .0032, .0032, 2)], 14), STEEL, c); bpy.ops.object.select_all(action='DESELECT'); [x.select_set(True) for x in c]; bpy.context.view_layer.objects.active = c[0]; bpy.ops.object.join(); shell = bpy.context.object; shell.name = shell.data.name = 'Cartridge'
if 'export' in A:
    ART = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', '_Project', 'Art', 'Equipment')); os.makedirs(ART, exist_ok=True)
    for ob in (rifle, shotgun, shell):
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.ops.export_scene.fbx(filepath=os.path.join(ART, ob.name + '.fbx'), use_selection=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y')
sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'MATERIAL'; sh.show_cavity = True; sh.show_specular_highlight = True; sc.render.image_settings.file_format = 'PNG'; shotgun.location = (0, 0, -.25); shell.location = (.0, .1, .15)
cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); sc.collection.objects.link(cam); sc.camera = cam
for i, (f, t, lens, w, h) in enumerate((((.27, 3, .3), (.27, 0, -.08), 75, 1200, 500), ((-.25, .55, .30), (.12, 0, .01), 50, 600, 420), ((-.13, 0, .0515), (.8, 0, .0515), 40, 600, 420))):
    f, t = P(*f), P(*t); cam.location = f; cam.data.clip_start = .01; cam.rotation_euler = (t - f).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens; sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.filepath = os.path.join(OUT, f'g{i}.png'); bpy.ops.render.render(write_still=True)
