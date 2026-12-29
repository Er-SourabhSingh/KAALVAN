"""Builds the grey tigress: body, skeleton and walk (SPEC-20, R-20.10).

Run:  blender -b --factory-startup -P tigress.py -- <output folder> [render]

Side-view coordinates used below: f = forward, l = left, u = up, in metres.
Blender and the FBX exporter expect the animal to look along -Y, so P() converts.
"""
import bpy, bmesh, sys, os, math, json
from mathutils import Vector, Matrix

ARGS = sys.argv[sys.argv.index('--') + 1:]
OUT = os.path.abspath(ARGS[0]); os.makedirs(OUT, exist_ok=True)
FPS, FRAMES = 30, 36                      # one stride = 1.2 s
SPEED, STANCE = 0.85, 0.64                # m/s; share of the stride a foot is down
STRIDE = SPEED * FRAMES / FPS
MAX_TRIS = 12000

P = lambda f, l, u: Vector((l, -f, u))
smooth = lambda t: t * t * (3 - 2 * t)

# ---------------------------------------------------------------- skeleton
SPINE = {                                  # name: (head, tail, parent)
    'root':   ((-.52, .70), (-.52, .80), None),
    'pelvis': ((-.52, .74), (-.36, .75), 'root'),
    'spine1': ((-.36, .75), (-.12, .75), 'pelvis'),
    'spine2': ((-.12, .75), (.12, .74), 'spine1'),
    'chest':  ((.12, .74), (.40, .74), 'spine2'),
    'neck':   ((.40, .74), (.70, .80), 'chest'),
    'head':   ((.70, .80), (1.02, .70), 'neck'),
    'tail1':  ((-.70, .76), (-.83, .70), 'pelvis'),
    'tail2':  ((-.83, .70), (-.93, .58), 'tail1'),
    'tail3':  ((-.93, .58), (-1.00, .44), 'tail2'),
    'tail4':  ((-1.00, .44), (-1.09, .32), 'tail3'),
    'tail5':  ((-1.09, .32), (-1.21, .26), 'tail4'),
    'tail6':  ((-1.21, .26), (-1.33, .28), 'tail5'),
}
FORE = [('scapula', .27, .085, .84), ('humerus', .43, .120, .64), ('radius', .225, .130, .46),
        ('metacarpal', .270, .120, .19), ('forepaw', .300, .120, .055), (None, .395, .120, .030)]
HIND = [('femur', -.52, .095, .72), ('tibia', -.32, .140, .45), ('metatarsal', -.62, .120, .25),
        ('hindpaw', -.575, .115, .050), (None, -.480, .115, .028)]

def build_armature():
    arm = bpy.data.armatures.new('TigressRig')
    rig = bpy.data.objects.new('Tigress', arm)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    def bone(name, a, b, parent):
        e = arm.edit_bones.new(name); e.head, e.tail = a, b
        e.align_roll(Vector((1, 0, 0)))
        if parent: e.parent = arm.edit_bones[parent]
    for n, (a, b, p) in SPINE.items(): bone(n, P(a[0], 0, a[1]), P(b[0], 0, b[1]), p)
    for side, s in (('L', 1), ('R', -1)):
        for chain, top in ((FORE, 'chest'), (HIND, 'pelvis')):
            parent = top
            for (n, f, l, u), (_, f2, l2, u2) in zip(chain, chain[1:]):
                bone(f'{n}.{side}', P(f, s * l, u), P(f2, s * l2, u2), parent); parent = f'{n}.{side}'
    arm.edit_bones['root'].use_deform = False
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig

# ---------------------------------------------------------------- body
def loft(bm, rings, n=20):
    """rings: (centre, side axis, up axis, half width, half up, half down)"""
    loops = []
    for c, side, up, w, hu, hd in rings:
        loops.append([bm.verts.new(c + side * (w * math.cos(a)) + up * ((hu if math.sin(a) > 0 else hd) * math.sin(a)))
                      for a in (2 * math.pi * i / n for i in range(n))])
    for A, B in zip(loops, loops[1:]):
        for i in range(n): bm.faces.new((A[i], A[(i + 1) % n], B[(i + 1) % n], B[i]))
    bm.faces.new(loops[0][::-1]); bm.faces.new(loops[-1])

def ball(bm, c, size):
    r = bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1)
    for v in r['verts']: v.co = Vector((v.co.x * size[1], v.co.y * size[0], v.co.z * size[2])) + c

def curve(pts, k=4):
    """Catmull-Rom: turns a few measured points into a smooth outline."""
    out = []
    for i in range(len(pts) - 1):
        a, b, c, d = (pts[max(0, min(len(pts) - 1, j))] for j in (i - 1, i, i + 1, i + 2))
        for q in range(k):
            t = q / k
            out.append(tuple(.5 * (2*b[n] + (c[n]-a[n])*t + (2*a[n]-5*b[n]+4*c[n]-d[n])*t*t + (3*b[n]-a[n]-3*c[n]+d[n])*t**3) for n in range(len(b))))
    return out + [tuple(pts[-1])]

def limb(bm, pts, s):
    """pts: (f, l, u, half depth, half width)"""
    pts = curve(pts)
    c = [P(f, s * l, u) for f, l, u, _, _ in pts]; rings = []
    for i, p in enumerate(pts):
        d = (c[min(i + 1, len(c) - 1)] - c[max(i - 1, 0)]).normalized()
        side = Vector((1, 0, 0)); side = (side - d * side.dot(d)).normalized()
        rings.append((c[i], side, d.cross(side), p[4], p[3], p[3]))
    loft(bm, rings)

HEAD_O, HEAD_PITCH = (.69, .805), math.radians(-17)
HEAD_SIZE = 1.12
def H(a, l, u):
    a, l, u = a * HEAD_SIZE, l * HEAD_SIZE, u * HEAD_SIZE
    c, s = math.cos(HEAD_PITCH), math.sin(HEAD_PITCH)
    return P(HEAD_O[0] + a * c - u * s, l, HEAD_O[1] + a * s + u * c)

def build_body():
    X, Z = Vector((1, 0, 0)), Vector((0, 0, 1)); bm = bmesh.new()
    loft(bm, [(P(f, 0, u), X, Z, w, hu, hd) for f, u, w, hu, hd in [
        (-.755, .73, .04, .05, .06), (-.72, .73, .095, .090, .12), (-.64, .735, .142, .118, .17), (-.52, .735, .158, .126, .19),
        (-.38, .72, .155, .130, .205), (-.24, .705, .155, .137, .225), (-.08, .695, .166, .144, .245),
        (.08, .685, .176, .154, .255), (.22, .680, .180, .172, .260), (.34, .680, .176, .182, .250),
        (.45, .690, .155, .165, .215), (.53, .700, .120, .125, .160), (.57, .71, .06, .07, .08)]])
    d = (P(.78, 0, .81) - P(.34, 0, .72)).normalized(); up = X.cross(d) * -1
    if up.z < 0: up = -up
    loft(bm, [(P(f, 0, u), X, up, w, hu, hd) for f, u, w, hu, hd in [
        (.32, .715, .150, .150, .190), (.44, .735, .150, .142, .195), (.56, .765, .138, .124, .170), (.68, .79, .124, .108, .145), (.78, .80, .10, .085, .11)]])
    hu = (H(0, 0, 1) - H(0, 0, 0))
    loft(bm, [(H(a, 0, u), X, hu.normalized(), w * HEAD_SIZE, t * HEAD_SIZE, b * HEAD_SIZE) for a, u, w, t, b in [
        (-.06, 0, .080, .070, .075), (-.02, 0, .118, .098, .105), (.04, .002, .138, .110, .122), (.10, .000, .138, .110, .126),
        (.150, -.006, .118, .098, .122), (.190, -.016, .092, .080, .108), (.225, -.024, .078, .066, .096),
        (.262, -.028, .074, .058, .090), (.290, -.032, .064, .048, .078), (.306, -.032, .040, .032, .050)]])
    for s in (1, -1):
        ball(bm, H(.060, s * .088, -.045), (.085, .062, .090))            # cheek ruff
        ball(bm, H(.262, s * .036, -.044), (.048, .044, .042))            # whisker pad
        ball(bm, H(.140, s * .048, .046), (.070, .040, .036))             # brow
        ball(bm, H(.268, 0, -.004), (.040, .030, .024))                   # nose
        loft(bm, [(H(.012 - .006 * i, s * (.092 + .006 * i), .070 + .013 * i), X, H(1, 0, 0) - H(0, 0, 0), w, .030, .024)
                  for i, w in enumerate((.050, .050, .047, .040, .028, .012))])  # round ear
        limb(bm, [(.24, .078, .77, .10, .050), (.31, .098, .72, .135, .070), (.38, .118, .65, .130, .082), (.33, .130, .56, .115, .080),
                  (.240, .133, .47, .086, .068), (.238, .132, .38, .072, .062), (.253, .127, .28, .058, .055),
                  (.268, .122, .19, .052, .052), (.283, .120, .12, .049, .053), (.305, .120, .06, .050, .058)], s)
        limb(bm, [(-.56, .078, .75, .11, .060), (-.50, .100, .69, .160, .082), (-.42, .124, .59, .152, .088), (-.350, .140, .48, .108, .074),
                  (-.37, .140, .42, .088, .062), (-.46, .133, .36, .074, .052), (-.555, .125, .30, .054, .041),
                  (-.615, .120, .245, .047, .039), (-.605, .118, .16, .041, .041), (-.580, .115, .06, .045, .052)], s)
        for f, l, k in ((.355, .120, 1.0), (-.522, .115, .92)):
            ball(bm, P(f - .01, s * l, .046), (.084 * k, .066 * k, .050))
            for t, fwd in ((-.043, .034), (-.015, .058), (.015, .058), (.043, .034)):
                ball(bm, P(f + fwd * k, s * (l + t * k), .030), (.040 * k, .0215 * k, .033))
    tail = [(-.66, .755, .066), (-.76, .735, .054), (-.83, .70, .046), (-.93, .58, .040), (-1.00, .44, .037), (-1.09, .32, .036), (-1.21, .26, .035), (-1.31, .275, .031), (-1.345, .283, .024)]
    limb(bm, [(f, 0, u, r, r) for f, u, r in tail], 1)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new('TigressBody'); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new('TigressBody', me); bpy.context.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    def apply(kind, **kw):
        m = ob.modifiers.new('m', kind)
        for k, v in kw.items(): setattr(m, k, v)
        bpy.ops.object.modifier_apply(modifier='m')
    apply('REMESH', mode='VOXEL', voxel_size=.0085)
    apply('SMOOTH', factor=.5, iterations=14)
    # An even mesh bends cleanly at the wrists; long thin triangles would wrinkle there.
    fine = ob.copy(); fine.data = ob.data.copy(); bpy.context.collection.objects.link(fine)
    size = .0200
    while True:
        keep = ob.data.copy(); apply('REMESH', mode='VOXEL', voxel_size=size)
        ob.data.calc_loop_triangles()
        if len(ob.data.loop_triangles) <= MAX_TRIS - 200: break
        ob.data = keep; size *= 1.02
    apply('SHRINKWRAP', target=fine); bpy.data.objects.remove(fine)
    for p in ob.data.polygons: p.use_smooth = True
    return ob

# ---------------------------------------------------------------- walk
def two_bone(a, c, la, lb, bend):
    """Middle joint between a and c in the side plane; bend = +1 forward, -1 backward."""
    d = c - a; dist = min(d.length, (la + lb) * .9995); n = d.normalized()
    x = (la * la - lb * lb + dist * dist) / (2 * dist); h = math.sqrt(max(0, la * la - x * x))
    q = Vector((0, n.z, -n.y)); q = q if (q.y < 0) == (bend > 0) else -q
    return a + n * x + q * h, d.length - (la + lb)

def animate(rig):
    rest = {b.name: b.matrix_local.copy() for b in rig.data.bones}
    par = {b.name: b.parent.name if b.parent else None for b in rig.data.bones}
    order = [b.name for b in rig.data.bones]                                      # parents come first
    L = {b.name: b.length for b in rig.data.bones}
    for pb in rig.pose.bones: pb.rotation_mode = 'QUATERNION'
    act = bpy.data.actions.new('Walk'); rig.animation_data_create().action = act
    worst = -9
    for frame in range(FRAMES + 1):
        t = frame / FRAMES; w = 2 * math.pi * t; pose = {}
        def local(name, yaw=0, pitch=0, roll=0, move=Vector()):
            """Follow the parent, then turn about the joint in armature axes."""
            p = par[name]; m = (pose[p] @ rest[p].inverted() if p else Matrix()) @ rest[name]
            R = Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Rotation(pitch, 4, 'X') @ Matrix.Rotation(roll, 4, 'Y')
            o = m.translation + move; m = R @ m; m.translation = o; pose[name] = m
        def aim(name, head, tail):
            p = par[name]; m = (pose[p] @ rest[p].inverted() if p else Matrix()) @ rest[name]
            q = m.to_3x3().col[1].rotation_difference(tail - head)
            m = q.to_matrix().to_4x4() @ m; m.translation = head; pose[name] = m
        sw = lambda ph, k=1: math.sin(k * w + ph)
        # Trunk: two small rises per stride, the pelvis and chest roll and yaw against each other.
        local('root', move=Vector((.010 * sw(-.6), 0, -.022 + .008 * sw(.9, 2))))
        local('pelvis', yaw=.060 * sw(1.1), roll=.045 * sw(-.5))
        local('spine1', yaw=-.050 * sw(1.1), pitch=.012 * sw(.4, 2), roll=-.030 * sw(-.5))
        local('spine2', yaw=-.050 * sw(1.1), roll=-.025 * sw(-.5))
        local('chest', yaw=.020 * sw(1.1), pitch=.010 * sw(1.9, 2), roll=-.030 * sw(1.0))
        local('neck', yaw=.012 * sw(1.1), pitch=.10 + .030 * sw(2.2, 2), roll=.015 * sw(1.0))
        local('head', yaw=.008 * sw(1.1), pitch=-.10 - .034 * sw(2.0, 2), roll=.015 * sw(1.0))
        for i in range(1, 7): local(f'tail{i}', yaw=(.05 + .022 * i) * sw(1.1 - .55 * i), pitch=.010 * sw(-.5 * i, 2))
        # Footfalls: left hind, left fore, right hind, right fore.
        for side, s, ph0 in (('L', 1, 0), ('R', -1, .5)):
            for chain, ph, front in ((HIND, ph0, False), (FORE, ph0 + .25, True)):
                q = (t - ph) % 1; half = STRIDE * STANCE / 2
                ball_ = chain[-2]; mid = (.335 if front else -.545)
                if q < STANCE:
                    k = q / STANCE; f = mid + half - 2 * half * k; lift = 0
                    e = smooth(max(0, (k - .62) / .38))
                    met = (math.radians(6 if front else -4) * (1 - k)) - e * math.radians(48 if front else 34); toe = 0
                else:
                    k = (q - STANCE) / (1 - STANCE); g = k - math.sin(2 * math.pi * k) / (2 * math.pi) * .55
                    # start and end with the speed of the ground, so the foot does not skid
                    f = mid - half + 2 * half * g; lift = (.075 if front else .065) * math.sin(math.pi * k ** .8) ** 1.3
                    fold = math.sin(math.pi * k) ** 1.0
                    a0 = -math.radians(48 if front else 34)
                    met = a0 * (1 - smooth(min(1, k / .85))) + math.radians(6 if front else -4) * smooth(max(0, (k - .5) / .5)) - fold * math.radians(38 if front else 8)
                    toe = -math.radians(40) * math.sin(math.pi * k) * (1 if k < .75 else (1 - k) / .25 * 1.0)
                inner = .90                                                          # cats place the feet close to the midline
                foot = P(f, s * ball_[2] * inner, ball_[3] + lift)
                rh = {n: P(ff, s * ll, uu) for n, ff, ll, uu in chain if n}
                ends = {chain[i][0]: P(chain[i + 1][1], s * chain[i + 1][2], chain[i + 1][3]) for i in range(len(chain) - 1)}
                name = lambda n: f'{n}.{side}'
                mname, pname = chain[-3][0], chain[-2][0]
                md = Matrix.Rotation(-met, 3, 'X') @ (rh[mname] - ends[mname])        # ball -> wrist / hock
                ankle = foot + md
                if front:
                    reach = (f - mid) / half
                    cm = pose['chest'] @ rest['chest'].inverted()
                    load = math.sin(math.pi * q / STANCE) if q < STANCE else -.55 * math.sin(math.pi * (q - STANCE) / (1 - STANCE))
                    top = cm @ rh['scapula'] + Vector((0, -.012 * reach, .020 * load))  # the shoulder blade slides up under load
                    sd = Matrix.Rotation(math.radians(13) * reach, 3, 'X') @ (cm.to_3x3() @ (ends['scapula'] - rh['scapula']))
                    if (Matrix.Rotation(math.radians(13), 3, 'X') @ Vector((0, 0, -1))).y > 0: sd = Matrix.Rotation(-math.radians(13) * reach, 3, 'X') @ (cm.to_3x3() @ (ends['scapula'] - rh['scapula']))
                    joint = top + sd; aim(name('scapula'), top, joint); up_, lo = 'humerus', 'radius'
                else:
                    joint = pose['pelvis'] @ rest['pelvis'].inverted() @ rh['femur']; up_, lo = 'femur', 'tibia'
                kn, over = two_bone(joint, ankle, L[name(up_)], L[name(lo)], -1 if front else 1)
                worst = max(worst, over)
                aim(name(up_), joint, kn); aim(name(lo), kn, ankle); aim(name(mname), ankle, foot)
                td = Matrix.Rotation(-toe, 3, 'X') @ (ends[pname] - rh[pname])
                aim(name(pname), foot, foot + td)
        for n in order:
            p = par[n]; r = rest[p].inverted() @ rest[n] if p else rest[n]
            m = r.inverted() @ ((pose[p].inverted() @ pose[n]) if p else pose[n])
            pb = rig.pose.bones[n]; pb.matrix_basis = m
            pb.keyframe_insert('rotation_quaternion', frame=frame)
            if n == 'root' or n.startswith('scapula'): pb.keyframe_insert('location', frame=frame)
    for fc in act.fcurves:
        for k in fc.keyframe_points: k.interpolation = 'LINEAR'
    return worst

def measure(rig):
    """Slip of each planted foot on the ground, and the loop seam."""
    sc = bpy.context.scene; res = {}
    for side, ph0 in (('L', 0), ('R', .5)):
        for n, ph in (('hindpaw', ph0), ('forepaw', ph0 + .25)):
            xs, zs = [], []
            for fr in range(FRAMES):
                sc.frame_set(fr); q = (fr / FRAMES - ph) % 1
                h = rig.pose.bones[f'{n}.{side}'].head
                if q < STANCE: xs.append((q, -h.y + SPEED * q * FRAMES / FPS)); zs.append(h.z)
            res[f'{n}.{side}'] = dict(slip_cm=round(100 * (max(x for _, x in xs) - min(x for _, x in xs)), 2), rise_cm=round(100 * (max(zs) - min(zs)), 2))
    return res

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene; scene.render.fps = FPS; scene.frame_start, scene.frame_end = 0, FRAMES - 1
rig = build_armature(); body = build_body()
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
unweighted = sum(1 for v in body.data.vertices if not v.groups)
for side, other in (('.L', 1), ('.R', -1)):                      # a left bone must not pull the right leg
    for g in [g for g in body.vertex_groups if g.name.endswith(side) and 'scapula' not in g.name]:
        g.remove([v.index for v in body.data.vertices if v.co.x * other < -.01])
bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode='WEIGHT_PAINT')
bpy.ops.object.vertex_group_smooth(group_select_mode='ALL', factor=.5, repeat=5, expand=0)
bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
bpy.ops.object.mode_set(mode='OBJECT')
unweighted = sum(1 for v in body.data.vertices if not v.groups)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='OBJECT')
over = animate(rig)
body.data.calc_loop_triangles()
bb = [v.co for v in body.data.vertices]
report = dict(triangles=len(body.data.loop_triangles), vertices=len(bb), unweighted=unweighted, bones=len(rig.data.bones),
              nose_to_rump_m=round(max(-v.y for v in bb) + .755, 2), back_height_at_shoulder_m=round(max(v.z for v in bb if .15 < -v.y < .40), 2),
              leg_overreach_cm=round(100 * max(0, over), 2), stride_m=round(STRIDE, 2), feet=measure(rig))
print('REPORT', json.dumps(report)); json.dump(report, open(os.path.join(OUT, 'tigress_report.json'), 'w'), indent=1)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'tigress.blend'), check_existing=False)

# ---------------------------------------------------------------- preview
if 'render' in ARGS or 'stills' in ARGS:
    me = bpy.data.meshes.new('Ground'); bm = bmesh.new()
    mats = []
    for n, c in (('a', (.30, .32, .27, 1)), ('b', (.36, .38, .32, 1)), ('fur', (.56, .55, .52, 1))):
        m = bpy.data.materials.new(n); m.diffuse_color = c; mats.append(m)
    for i in range(-24, 40):
        for j in range(-8, 9):
            q = [bm.verts.new(P(.25 * (i + a), .25 * (j + b), 0)) for a, b in ((0, 0), (1, 0), (1, 1), (0, 1))]
            bm.faces.new(q).material_index = (i + j) % 2
    bm.to_mesh(me); g = bpy.data.objects.new('Ground', me); scene.collection.objects.link(g)
    me.materials.append(mats[0]); me.materials.append(mats[1]); body.data.materials.append(mats[2])
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); scene.collection.objects.link(cam); scene.camera = cam
    def look(frm, to):
        cam.location = frm; cam.rotation_euler = (to - frm).to_track_quat('-Z', 'Y').to_euler()
    scene.render.engine = 'BLENDER_WORKBENCH'; sh = scene.display.shading
    sh.light = 'STUDIO'; sh.color_type = 'MATERIAL'; sh.show_shadows = True; sh.shadow_intensity = .45; sh.show_cavity = True; sh.cavity_type = 'WORLD'
    scene.display.light_direction = (-.35, .45, .82)
    sh.background_type = 'VIEWPORT'; sh.background_color = (.62, .66, .66)
    scene.render.resolution_x, scene.render.resolution_y = 960, 540; scene.render.image_settings.file_format = 'PNG'
    side = (P(-.15, 6.0, .75), P(-.15, 0, .50)); front = (P(3.6, 2.6, 1.3), P(-.05, 0, .50))
    if 'stills' in ARGS:
        cam.data.lens = 85
        for name, view, fr in (('side0', side, 0), ('side9', side, 9), ('side18', side, 18), ('side27', side, 27), ('front0', front, 4), ('back', (P(-4, 2.4, 1.4), P(-.2, 0, .5)), 14)):
            scene.frame_set(fr); look(*view); scene.render.filepath = os.path.join(OUT, f'still_{name}.png'); bpy.ops.render.render(write_still=True)
    if 'render' in ARGS:
        cam.data.lens = 70; N = FRAMES * 3
        for i in (range(N) if "side" in ARGS else range(N, 2 * N) if "front" in ARGS else range(2 * N)):
            view = side if i < N else front; k = i % N
            scene.frame_set(k % FRAMES); step = P(SPEED * k / FPS, 0, 0)
            rig.location = step; look(view[0] + step, view[1] + step)
            scene.render.filepath = os.path.join(OUT, 'frames', f'{i:04d}.png'); bpy.ops.render.render(write_still=True)
