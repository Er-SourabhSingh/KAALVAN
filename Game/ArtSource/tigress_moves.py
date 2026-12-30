"""More movements for the painted tigress: Run, Stand, Threat, Leap, Lie, Dead (SPEC-22). The walk comes from tigress.py.

Run:  blender -b <output folder>/tigress.blend -P tigress_moves.py -- <output folder> [check] [export]
check: a picture of every movement; export: writes Tigress.fbx with all movements into the Unity project.
Angles are in degrees; positive pitch turns the nose down. Feet are planted by two-bone IK, as in the walk.
"""
import bpy, math, os, sys, json
from mathutils import Matrix, Vector
HERE = os.path.dirname(os.path.abspath(__file__)); A = sys.argv[sys.argv.index('--') + 1:]; OUT = os.path.abspath(A[0]); FPS = 30
sc = bpy.context.scene; rig, body = bpy.data.objects['Tigress'], bpy.data.objects['TigressBody']; rad = math.radians; P = lambda f, l, u: Vector((l, -f, u)); smooth = lambda t: (lambda x: x * x * (3 - 2 * x))(min(1, max(0, t)))
FORE = [('scapula', .27, .085, .84), ('humerus', .43, .120, .64), ('radius', .225, .130, .46), ('metacarpal', .270, .120, .19), ('forepaw', .300, .120, .055), (None, .395, .120, .030)]
HIND = [('femur', -.52, .095, .72), ('tibia', -.32, .140, .45), ('metatarsal', -.62, .120, .25), ('hindpaw', -.575, .115, .050), (None, -.480, .115, .028)]
rest = {b.name: b.matrix_local.copy() for b in rig.data.bones}; par = {b.name: b.parent.name if b.parent else None for b in rig.data.bones}; order = [b.name for b in rig.data.bones]; L = {b.name: b.length for b in rig.data.bones}
SPINE = ('pelvis', 'spine1', 'spine2', 'chest', 'neck', 'head') + tuple(f'tail{i}' for i in range(1, 7)); stats = {}
for pb in rig.pose.bones: pb.rotation_mode = 'QUATERNION'

def clip(name, frames, fn, loop=True, speed=0, stance=1, phase=None):
    act = bpy.data.actions.new(name); act.use_fake_user = True; rig.animation_data_create().action = act; worst, prev, tracks = -9, {}, {}
    for fr in range(frames + 1):
        t = (fr % frames) / frames if loop else fr / frames; S = fn(t); pose = {}
        def local(n, yaw=0, pitch=0, roll=0, move=Vector()):
            p = par[n]; m = (pose[p] @ rest[p].inverted() if p else Matrix()) @ rest[n]; R = Matrix.Rotation(rad(yaw), 4, 'Z') @ Matrix.Rotation(rad(pitch), 4, 'X') @ Matrix.Rotation(rad(roll), 4, 'Y'); o = m.translation + move; m = R @ m; m.translation = o; pose[n] = m
        def aim(n, a, b): p = par[n]; m = (pose[p] @ rest[p].inverted() if p else Matrix()) @ rest[n]; m = m.to_3x3().col[1].rotation_difference(b - a).to_matrix().to_4x4() @ m; m.translation = a; pose[n] = m
        local('root', move=P(S.get('f', 0), 0, S.get('u', 0)), pitch=S.get('pitch', 0), roll=S.get('roll', 0))
        for n in SPINE: local(n, *S.get(n, (0, 0, 0)))
        for sd, s in (('L', 1), ('R', -1)):
            for chain, key in ((HIND, 'h' + sd), (FORE, 'f' + sd)):
                ff, lift, met, toe = S['feet'][key]; front = chain is FORE; paw = chain[-2]; nm = lambda n: f'{n}.{sd}'; rh = {n: P(a, s * b, c) for n, a, b, c in chain if n}; en = {chain[i][0]: P(chain[i + 1][1], s * chain[i + 1][2], chain[i + 1][3]) for i in range(len(chain) - 1)}
                foot = P(paw[1] + ff, s * paw[2] * S.get('narrow', 1), paw[3] + lift); mn, pn = chain[-3][0], chain[-2][0]; ankle = foot + Matrix.Rotation(rad(-met), 3, 'X') @ (rh[mn] - en[mn]); cm = pose['chest' if front else 'pelvis'] @ rest['chest' if front else 'pelvis'].inverted()
                if front:
                    a = cm @ rh['scapula'] + P(0, 0, .02 if lift < .01 else -.01); jd = Matrix.Rotation(rad(-min(max(ff, -.4), .5) * 55), 3, 'X') @ (cm.to_3x3() @ (en['scapula'] - rh['scapula'])); aim(nm('scapula'), a, a + jd); joint, up, lo = a + jd, 'humerus', 'radius'
                else: joint, up, lo = cm @ rh['femur'], 'femur', 'tibia'
                la, lb = L[nm(up)], L[nm(lo)]; d = ankle - joint; dist = max(abs(la - lb) + .01, min(d.length, (la + lb) * .998)); worst = max(worst, d.length - la - lb); nn = d.normalized(); x = (la * la - lb * lb + dist * dist) / (2 * dist); h = math.sqrt(max(0, la * la - x * x))
                q = Vector((0, nn.z, -nn.y)); q = q if (q.y < 0) == (not front) else -q; kn = joint + nn * x + q * h; an = joint + nn * dist
                aim(nm(up), joint, kn); aim(nm(lo), kn, an); ft = an + (foot - ankle); aim(nm(mn), an, ft); aim(nm(pn), ft, ft + Matrix.Rotation(rad(-toe), 3, 'X') @ (en[pn] - rh[pn])); tracks.setdefault(key, []).append((t, -ft.y))
        for n in order:
            p = par[n]; r = rest[p].inverted() @ rest[n] if p else rest[n]; m = r.inverted() @ ((pose[p].inverted() @ pose[n]) if p else pose[n]); pb = rig.pose.bones[n]; pb.matrix_basis = m; k = pb.rotation_quaternion.copy()
            if n in prev and k.dot(prev[n]) < 0: k.negate(); pb.rotation_quaternion = k
            prev[n] = k; pb.keyframe_insert('rotation_quaternion', frame=fr)
            if n == 'root' or n.startswith('scapula'): pb.keyframe_insert('location', frame=fr)
    slip = {}
    for k, tr in (tracks.items() if speed else ()):
        v = [x + speed * ((t - phase[k]) % 1) * frames / FPS for t, x in tr[:-1] if (t - phase[k]) % 1 < stance * .98]; slip[k] = round(100 * (max(v) - min(v)), 2) if v else None
    stats[name] = dict(frames=frames, too_short_cm=round(100 * max(worst, 0), 1), slip_cm=slip)

# ---------------------------------------------------------------- gallop: 9 m/s, two pushes and two flights in each stride
RUN, RN, DUTY = 9., 15, .17; PH = dict(hL=.00, hR=.09, fR=.44, fL=.56)
def run(t):
    w = 2 * math.pi; c = math.cos(w * (t - .04)); S = {}                        # c = 1: hind feet land, back is bent; -1: stretched
    S['u'] = -.055 + .040 * math.cos(2 * w * (t - .33)); S['pitch'] = 5 * math.sin(w * (t - .02)); S['narrow'] = .85
    S['pelvis'] = (0, -15 * c - 2, 0); S['spine1'] = (0, 11 * c, 0); S['spine2'] = (0, 9 * c, 0); S['chest'] = (0, 3 * c, 0)
    S['neck'] = (0, 9 - 5 * c - 4 * math.sin(w * t), 0); S['head'] = (0, -10 - 3 * c + 2 * math.sin(w * t), 0)
    for i in range(1, 7): S[f'tail{i}'] = (3 * math.sin(w * t - i * .5), (-16 if i < 3 else -7) + 6 * math.sin(w * t - i * .6), 0)
    reach = RUN * RN / FPS * DUTY / 2; S['feet'] = {}
    for k, ph in PH.items():
        q = (t - ph) % 1; front = k[0] == 'f'; mid = .06 if front else .12
        if q < DUTY: k_ = q / DUTY; S['feet'][k] = (mid + reach - 2 * reach * k_, 0, (10 if front else 4) * (1 - k_) - 50 * smooth((k_ - .4) / .6), 0); continue
        k_ = (q - DUTY) / (1 - DUTY); up = math.sin(math.pi * k_); g = smooth(k_) * 1.0
        # the foot swings on behind, folds, and comes down ahead with the speed of the ground
        f = mid - reach + 2 * reach * g - (.24 if front else .30) * math.sin(math.pi * min(1, k_ * 2.4)) * (1 - k_) + (.20 if front else .02) * math.sin(math.pi * max(0, (k_ - .45) / .55))
        S['feet'][k] = (f, (.20 if front else .10) * up ** 1.2, -50 * (1 - smooth(k_ / .8)) + (10 if front else 4) * smooth((k_ - .5) / .5) - (62 if front else 30) * up, -38 * up)
    return S
clip('Run', RN, run, speed=RUN, stance=DUTY, phase=PH)

# ---------------------------------------------------------------- still
def tail(S, t, k, base=0, swing=1): 
    for i in range(1, 7): S[f'tail{i}'] = (swing * (2 + 2.6 * i) * math.sin(2 * math.pi * k * t - i * .55), base + 2 * math.sin(2 * math.pi * k * t - i), 0)
def stand(t):
    b = math.sin(2 * math.pi * 3 * t); look = math.sin(2 * math.pi * t); S = dict(u=-.022 + .003 * b, spine2=(0, .5 * b, 0), chest=(2 * look, .6 * b, 0), neck=(9 * look, 2 - b * .4, 0), head=(11 * look, -3, 3 * look)); tail(S, t, 2, 0, .7)
    S['feet'] = dict(hL=(.05, 0, -3, 0), hR=(-.09, 0, -6, 0), fL=(-.03, 0, 2, 0), fR=(.07, 0, 5, 0)); return S
clip('Stand', 120, stand)
def threat(t):
    b = math.sin(2 * math.pi * 5 * t); S = dict(u=-.19 + .006 * b, pitch=3, pelvis=(0, -5, 0), spine2=(0, 2 + b, 0), chest=(1.5 * math.sin(2 * math.pi * t), 2 + b, 0), neck=(2 * math.sin(2 * math.pi * t), 10, 0), head=(0, -17 + 1.5 * b, 4 * math.sin(2 * math.pi * t))); tail(S, t, 4, 2, 1.5)
    S['feet'] = dict(hL=(.16, 0, 8, 0), hR=(-.02, 0, -2, 0), fL=(.10, 0, 8, 0), fR=(-.04, 0, 0, 0)); return S
clip('Threat', 90, threat)
def leap(t):                                                                     # from a crouch, stretched, to landing
    s = smooth(t / .3) * (1 - smooth((t - .62) / .38)); c = 1 - s; S = dict(u=-.20 * c, pitch=-20 * s, pelvis=(0, -14 * c, 0), spine1=(0, 8 * c - 4 * s, 0), spine2=(0, 7 * c - 4 * s, 0), neck=(0, -4 * s + 8 * c, 0), head=(0, 6 * s - 12 * c, 0)); tail(S, t * .5, 1, -10 * s, .5)
    S['feet'] = dict(hL=(.18 * c - .42 * s, .16 * s, 6 * c - 70 * s, -30 * s), hR=(.10 * c - .36 * s, .13 * s, 4 * c - 66 * s, -30 * s), fL=(.08 * c + .36 * s, .42 * s, 6 * c - 10 * s, -20 * s), fR=(.02 * c + .28 * s, .36 * s, 4 * c - 20 * s, -20 * s)); return S
clip('Leap', 24, leap, loop=False)

# ---------------------------------------------------------------- on the rock
FEET = dict(hL=(.27, 0, 80, 0), hR=(.24, 0, 80, 0), fL=(.36, 0, 82, 0), fR=(.30, 0, 80, 0))
def lie(t):
    b = math.sin(2 * math.pi * 4 * t); S = dict(u=-.455 + .004 * b, spine2=(0, .6 * b, 0), chest=(0, 1 + .8 * b, 0), neck=(6 * math.sin(2 * math.pi * t), -8, 0), head=(6 * math.sin(2 * math.pi * t), 2, 0), narrow=1.25, feet=FEET); tail(S, t, 1, -3, .8); S['tail1'] = (S['tail1'][0], -22, 0); return S
clip('Lie', 120, lie)
LAST = lie(0)
def dead(t):                                                                     # the head sinks to the rock; nothing more
    k = smooth(t / .75); j = smooth(t / .45); S = dict(LAST); S.update(u=-.455 - .02 * k, chest=(0, 1 + 5 * k, 7 * k), spine2=(0, 1 * k, 5 * k), neck=(9 * k, -8 + 38 * j, 8 * k), head=(8 * k, 2 + 12 * k, 16 * k))
    for i in range(1, 7): y, p, r = LAST[f'tail{i}']; S[f'tail{i}'] = (y * (1 - k) + 6 * k, p, r)
    return S
clip('Dead', 45, dead, loop=False)
print('REPORT', json.dumps(stats))

if 'check' in A:
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_cavity = True; sh.show_shadows = True; sc.render.resolution_x, sc.render.resolution_y = 480, 300; sc.render.image_settings.file_format = 'PNG'
    m = bpy.data.materials.new('Look'); m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(OUT, 'tigress_albedo.png')); m.node_tree.nodes.active = t; body.data.materials.clear(); body.data.materials.append(m)
    bpy.ops.mesh.primitive_plane_add(size=8); g = bpy.data.materials.new('G'); g.diffuse_color = (.3, .28, .2, 1); bpy.context.object.data.materials.append(g)
    cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); sc.collection.objects.link(cam); sc.camera = cam; f, to = P(.6, 5, 1.0), P(-.1, 0, .48); cam.data.lens = 62; cam.location = f; cam.rotation_euler = (to - f).to_track_quat('-Z', 'Y').to_euler()
    i = 0
    for n, frs in (('Run', (0, 2, 4, 6)), ('Run', (8, 10, 12, 14)), ('Stand', (0, 30)), ('Threat', (0, 20)), ('Leap', (0, 9, 14, 24)), ('Lie', (0, 40)), ('Dead', (18, 45))):
        rig.animation_data.action = bpy.data.actions[n]
        for fr in frs: sc.frame_set(fr); sc.render.filepath = os.path.join(OUT, f'm_{i:02d}.png'); bpy.ops.render.render(write_still=True); i += 1
if 'export' in A:
    rig.animation_data.action = bpy.data.actions['Walk']; bpy.data.actions['Walk'].use_fake_user = True
    sys.argv = sys.argv[:sys.argv.index('--') + 1] + [OUT, 'all']; exec(compile(open(os.path.join(HERE, 'tigress_export.py')).read(), 'tigress_export.py', 'exec'), dict(__file__=os.path.join(HERE, 'tigress_export.py'), __name__='export'))
