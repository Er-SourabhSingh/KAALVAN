"""Builds the barking deer (kakar, Muntiacus vaginalis), an adult male: body, skeleton, movements, colours (SPEC-20, R-20.06).

Run:  blender -b --factory-startup -P kakar.py -- <output folder> [stills] [video] [export]
Coordinates in this file: f = forward, l = left, u = up, in metres. The animal looks along -Y.
Shaped from general knowledge of the species, not from a measured animal.
"""
import bpy, bmesh, json, math, os, shutil, sys
import numpy as np
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tigress_coat as T                                   # noise and texture helpers
ARGS = sys.argv[sys.argv.index('--') + 1:]; OUT = os.path.abspath(ARGS[0]); os.makedirs(OUT, exist_ok=True)
FPS = 30; T.SIZE = SIZE = 1024
P = lambda f, l, u: Vector((l, -f, u)); W = lambda f: f * .87 if f < .17 else f - .0221; UNW = lambda y: np.where(y < .1479, y / .87, y + .0221)      # a short body
B = lambda f, l, u: P(W(f), l, u); smooth = lambda t: (lambda x: x * x * (3 - 2 * x))(min(max(t, 0), 1)); rad = math.radians

HEAD_O, HEAD_PITCH = (.308, .632), rad(-24)
def H(a, l, u): c, s = math.cos(HEAD_PITCH), math.sin(HEAD_PITCH); return P(HEAD_O[0] + a * c - u * s, l, HEAD_O[1] + a * s + u * c)
def to_head(co): c, s = math.cos(HEAD_PITCH), math.sin(HEAD_PITCH); f, u = -co[..., 1] - HEAD_O[0], co[..., 2] - HEAD_O[1]; return np.stack([f * c + u * s, co[..., 0], -f * s + u * c], -1)

SPINE = {'root': ((-.33, .44), (-.33, .52), None), 'pelvis': ((-.33, .48), (-.20, .475), 'root'), 'spine1': ((-.20, .475), (-.03, .465), 'pelvis'), 'chest': ((-.03, .465), (.17, .45), 'spine1'),
         'neck1': ((.17, .45), (.26, .535), 'chest'), 'neck2': ((.26, .535), (.33, .617), 'neck1'), 'head': ((.33, .617), (.485, .552), 'neck2'), 'tail': ((-.42, .505), (-.475, .39), 'pelvis')}
FORE = [('scapula', .165, .050, .49), ('humerus', .215, .060, .385), ('radius', .130, .060, .320), ('metacarpal', .150, .056, .185), ('forehoof', .155, .053, .048), (None, .182, .053, .010)]
HIND = [('femur', -.335, .055, .465), ('tibia', -.250, .072, .335), ('metatarsal', -.385, .060, .228), ('hindhoof', -.355, .055, .048), (None, -.328, .055, .010)]
SPINE = {n: ((W(a[0]), a[1]), (W(b[0]), b[1]), p) for n, (a, b, p) in SPINE.items()}; FORE, HIND = ([(n, W(f), l, u) for n, f, l, u in c] for c in (FORE, HIND))
EAR = {s: (H(-.006, k * .038, .028), H(-.040, k * .085, .092)) for s, k in (('L', 1), ('R', -1))}

def armature():
    arm = bpy.data.armatures.new('KakarRig'); rig = bpy.data.objects.new('Kakar', arm); bpy.context.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
    def bone(n, a, b, p):
        e = arm.edit_bones.new(n); e.head, e.tail = a, b; e.align_roll(Vector((1, 0, 0)))
        if p: e.parent = arm.edit_bones[p]
    for n, (a, b, p) in SPINE.items(): bone(n, P(a[0], 0, a[1]), P(b[0], 0, b[1]), p)
    for sd, s in (('L', 1), ('R', -1)):
        for chain, p in ((FORE, 'chest'), (HIND, 'pelvis')):
            for (n, f, l, u), (_, f2, l2, u2) in zip(chain, chain[1:]): bone(f'{n}.{sd}', P(f, s * l, u), P(f2, s * l2, u2), p); p = f'{n}.{sd}'
        bone(f'ear.{sd}', *EAR[sd], 'head')
    arm.edit_bones['root'].use_deform = False; bpy.ops.object.mode_set(mode='OBJECT'); return rig

def loft(bm, rings, n=20):
    loops = [[bm.verts.new(c + side * (w * math.cos(a)) + up * ((hu if math.sin(a) > 0 else hd) * math.sin(a))) for a in (2 * math.pi * i / n for i in range(n))] for c, side, up, w, hu, hd in rings]
    for A, B in zip(loops, loops[1:]):
        for i in range(n): bm.faces.new((A[i], A[(i + 1) % n], B[(i + 1) % n], B[i]))
    bm.faces.new(loops[0][::-1]); bm.faces.new(loops[-1]); return loops
def curve(pts, k=4):
    out = []
    for i in range(len(pts) - 1):
        a, b, c, d = (pts[max(0, min(len(pts) - 1, j))] for j in (i - 1, i, i + 1, i + 2))
        for q in range(k): t = q / k; out.append(tuple(.5 * (2*b[n] + (c[n]-a[n])*t + (2*a[n]-5*b[n]+4*c[n]-d[n])*t*t + (3*b[n]-a[n]-3*c[n]+d[n])*t**3) for n in range(len(b))))
    return out + [tuple(pts[-1])]
def tube(bm, c, r, n=16, flat=None):
    """c: points in space, r: (depth, width) at each point."""
    rings = []
    for i, p in enumerate(c): d = (c[min(i + 1, len(c) - 1)] - c[max(i - 1, 0)]).normalized(); side = Vector((1, 0, 0)) if flat is None else flat; side = (side - d * side.dot(d)).normalized(); rings.append((p, side, d.cross(side), r[i][1], r[i][0], r[i][0]))
    return loft(bm, rings, n)
def limb(bm, pts, s): pts = curve(pts); tube(bm, [B(f, s * l, u) for f, l, u, _, _ in pts], [(p[3], p[4]) for p in pts])
def ball(bm, c, size):
    for v in bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1)['verts']: v.co = Vector((v.co.x * size[1], v.co.y * size[0], v.co.z * size[2])) + c

def flesh():
    X, Z = Vector((1, 0, 0)), Vector((0, 0, 1)); bm = bmesh.new()
    loft(bm, [(B(f, 0, u), X, Z, w, hu, hd) for f, u, w, hu, hd in curve([
        (-.450, .475, .022, .025, .035), (-.432, .472, .055, .052, .070), (-.375, .466, .086, .084, .105), (-.29, .457, .098, .108, .122), (-.17, .445, .103, .112, .128), (-.03, .432, .105, .108, .138),
        (.09, .422, .098, .106, .134), (.17, .424, .086, .106, .122), (.23, .435, .066, .086, .094), (.27, .445, .035, .045, .05)], 2)])
    nk = curve([(.11, .438, .074, .096, .108), (.18, .474, .067, .084, .096), (.24, .522, .057, .070, .078), (.29, .572, .049, .058, .061), (.322, .608, .044, .049, .049), (.340, .630, .034, .036, .036)], 2); c = [B(p[0], 0, p[1]) for p in nk]; rings = []
    for i, p in enumerate(nk): d = (c[min(i + 1, len(c) - 1)] - c[max(i - 1, 0)]).normalized(); up = d.cross(X); up = up if up.z > 0 else -up; rings.append((c[i], X, up, p[2], p[3], p[4]))
    loft(bm, rings)
    hu = (H(0, 0, 1) - H(0, 0, 0)).normalized()
    loft(bm, [(H(a, 0, u), X, hu, w, t, b) for a, u, w, t, b in curve([(-.050, -.002, .018, .018, .02), (-.032, 0, .036, .034, .036), (.005, .002, .045, .041, .047), (.045, 0, .044, .039, .049), (.078, -.007, .034, .031, .040), (.110, -.016, .0245, .0245, .030), (.142, -.022, .0200, .0205, .0235), (.163, -.024, .0165, .0165, .019), (.174, -.024, .009, .010, .011)], 2)])
    for s in (1, -1):
        ball(bm, H(.050, s * .031, .022), (.020, .012, .012)); ball(bm, H(.020, s * .028, -.026), (.032, .014, .022)); ball(bm, H(.162, s * .008, -.016), (.013, .009, .010))
        limb(bm, [(.150, .040, .475, .055, .030), (.180, .055, .400, .058, .036), (.145, .061, .325, .039, .027), (.143, .058, .255, .0215, .0185), (.150, .056, .190, .0165, .0155), (.152, .054, .120, .0108, .0100), (.154, .053, .062, .0125, .0118), (.166, .053, .030, .0135, .0125), (.176, .053, .004, .0165, .0140)], s)
        limb(bm, [(-.345, .040, .480, .078, .040), (-.320, .058, .415, .086, .046), (-.275, .070, .345, .062, .036), (-.310, .066, .285, .034, .023), (-.372, .060, .232, .0220, .0165), (-.368, .057, .160, .0132, .0115), (-.357, .055, .070, .0135, .0122), (-.345, .055, .032, .0142, .0130), (-.334, .055, .004, .0175, .0145)], s)
        tube(bm, [H(.052, s * .016, .030), H(.020, s * .021, .046), (H(-.015, s * .027, .072)), H(-.045, s * .032, .098)], [(.008, .008), (.0095, .009), (.0085, .0080), (.0085, .0080)])       # long hairy stems of the antlers
    tl = [(-.405, .515, .020, .030), (-.435, .490, .015, .032), (-.458, .445, .012, .030), (-.478, .395, .009, .022), (-.485, .372, .004, .009)]; tube(bm, [B(f, 0, u) for f, u, _, _ in tl], [(a, b) for *_, a, b in tl])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('KakarBody'); bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new('KakarBody', me); bpy.context.collection.objects.link(ob); bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    mod(ob, 'REMESH', mode='VOXEL', voxel_size=.0042); mod(ob, 'SMOOTH', factor=.5, iterations=14); carve(ob); return ob
def mod(ob, kind, **kw):
    bpy.context.view_layer.objects.active = ob; m = ob.modifiers.new('m', kind)
    for k, v in kw.items(): setattr(m, k, v)
    bpy.ops.object.modifier_apply(modifier='m')
EYE = (.050, .0400, .0105)
def carve(ob):
    me = ob.data; n = len(me.vertices); co = np.empty(n * 3, np.float32); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3); no = np.empty(n * 3, np.float32); me.vertices.foreach_get('normal', no); no = no.reshape(-1, 3); h = to_head(co); h[:, 1] = np.abs(h[:, 1]); near = lambda c, r: np.exp(-(((h - np.array(c)) / np.array(r)) ** 2).sum(-1))
    b = -.0060 * near(EYE, (.014, .016, .011)) - .0030 * near((.078, .030, .004), (.010, .012, .006)) - .0025 * near((.170, .009, -.018), (.005, .004, .004))
    b -= .0022 * np.exp(-((h[:, 2] - np.interp(h[:, 0], (.09, .13, .17), (-.030, -.034, -.033))) / .0022) ** 2) * (h[:, 0] > .095)
    b += .0030 * np.exp(-((h[:, 1] - .016) / .004) ** 2) * T.step(.10, .06, h[:, 0]) * T.step(.0, .03, h[:, 0]) * (h[:, 2] > .015)                    # ridges running down from the antlers
    me.vertices.foreach_set('co', (co + no * b[:, None]).ravel()); me.update()

def parts(body):
    """Eyes, ears, antlers and the small tusks. Face attribute 'part': 1 eye, 2 antler, 3 ear, 4 tusk."""
    def add(name, bm, pid, bone):
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); o.vertex_groups.new(name=bone).add(range(len(me.vertices)), 1, 'REPLACE'); me.attributes.new('part', 'INT', 'FACE').data.foreach_set('value', [pid] * len(me.polygons)); return o
    body.data.attributes.new('part', 'INT', 'FACE'); new = []
    for sd, s in (('L', 1), ('R', -1)):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=.0128); bmesh.ops.translate(bm, verts=bm.verts, vec=H(EYE[0], s * (EYE[1] - .0088), EYE[2])); new.append(add('Eye', bm, 1, 'head'))
        bm = bmesh.new(); q = curve([H(-.043, s * .032, .096)[:] + (.0075,), H(-.056, s * .038, .120)[:] + (.0066,), H(-.074, s * .044, .150)[:] + (.0052,), H(-.082, s * .040, .176)[:] + (.0034,), H(-.074, s * .032, .192)[:] + (.0010,)], 2); tube(bm, [Vector(p[:3]) for p in q], [(p[3], p[3]) for p in q], 7); new.append(add('Antler', bm, 2, 'head'))
        bm = bmesh.new(); q = [H(-.050, s * .035, .108)[:] + (.0045,), H(-.040, s * .037, .122)[:] + (.0032,), H(-.036, s * .037, .132)[:] + (.0008,)]; tube(bm, [Vector(p[:3]) for p in q], [(p[3], p[3]) for p in q], 5); new.append(add('Tine', bm, 2, 'head'))
        bm = bmesh.new(); q = [H(.118, s * .0205, -.024)[:] + (.0028,), H(.115, s * .0235, -.037)[:] + (.0020,), H(.109, s * .0245, -.047)[:] + (.0004,)]; tube(bm, [Vector(p[:3]) for p in q], [(p[3], p[3] * .7) for p in q], 5); new.append(add('Tusk', bm, 4, 'head'))
        a, b = EAR[sd]; d = (b - a).normalized(); front = (H(1, s * .55, .1) - H(0, 0, 0)); front = (front - d * front.dot(d)).normalized(); side = d.cross(front); L = (b - a).length * 1.12; bm = bmesh.new(); rows = []
        for i in range(8):
            t = i / 7; w = .0245 * (max(math.sin(math.pi * (.10 + .87 * t) ** .82), 0) ** .75) + .001; r = []
            for k in range(7): x = k / 3 - 1; cup = .55 * w * (1 - x * x) * (1 - .4 * t); r.append(a - d * .006 + d * L * t + side * (w * x) - front * cup)
            rows.append(r)
        fr = [[bm.verts.new(p + front * .0012) for p in r] for r in rows]; bk = [[bm.verts.new(p - front * .0012) for p in r] for r in rows]
        for i in range(7):
            for k in range(6): bm.faces.new((fr[i][k], fr[i][k + 1], fr[i + 1][k + 1], fr[i + 1][k])); bm.faces.new((bk[i][k], bk[i + 1][k], bk[i + 1][k + 1], bk[i][k + 1]))
            for k in (0, 6): bm.faces.new((fr[i][k], fr[i + 1][k], bk[i + 1][k], bk[i][k]))
        new.append(add('Ear', bm, 3, f'ear.{sd}'))
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in new + [body]]; bpy.context.view_layer.objects.active = body; bpy.ops.object.join()
    for p in body.data.polygons: p.use_smooth = True

def paint(body):
    T.unwrap(body); me = body.data; me.calc_loop_triangles(); nt = len(me.loop_triangles); tri = np.array([t.vertices[:] for t in me.loop_triangles]); lp = np.array([t.loops[:] for t in me.loop_triangles]); uv = np.array([l.uv[:] for l in me.uv_layers[0].data])[lp]; pid = np.array([me.attributes['part'].data[t.polygon_index].value for t in me.loop_triangles])
    co = np.array([v.co[:] for v in me.vertices]); no = np.array([v.normal[:] for v in me.vertices]); tid, bc = T.raster(uv, tri_uv := tri); m = tid >= 0; q = tid[m]; w = bc[m][..., None]; p = (co[tri[q]] * w).sum(1).astype(np.float32); n = (no[tri[q]] * w).sum(1); part = pid[q]
    f, l, u = UNW(-p[:, 1]), np.abs(p[:, 0]), p[:, 2]; h = to_head(p); hl = np.abs(h[:, 1]); st = T.step; nz = lambda k, sx=1, sy=1, sz=1: T.noise(p * np.array([sx, sy, sz], np.float32), k)
    red, dark, deep, white, black = (np.array(c, np.float32) for c in ((.225, .092, .036), (.105, .046, .021), (.055, .030, .018), (.66, .60, .50), (.012, .010, .009)))
    mix = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[:, None]; col = np.repeat(red[None], len(p), 0) * (.86 + .28 * nz(14))[:, None]
    legs = u < .36; trunk = (f > -.46) & (f < .28) & (u > .27)
    col = mix(col, dark, st(.475, .56, u) * st(.30, .20, f) * .78)                                                                  # darker back
    col = mix(col, white * .80, st(-.45, -.90, n[:, 2]) * trunk * st(.40, .33, u) * .9)                                                # belly
    col = mix(col, white, st(-.420, -.437, f) * st(.52, .47, u) * st(.33, .37, u) * (n[:, 1] > .1) * st(.055, .035, l))                             # rump
    tail = (f < -.425) & (l < .034) & (u < .52) & (u > .36); col = np.where((tail & (n[:, 1] < -.15))[:, None], white, col); col = np.where((tail & (n[:, 1] >= -.15) & (f < -.447))[:, None], red * .85, col)
    col = mix(col, dark, st(.31, .20, u) * .80 * (h[:, 0] < -.1)); col = mix(col, white * .62, st(.36, .30, u) * st(.22, .27, u) * st(.055, .040, l) * st(.2, .8, np.abs(n[:, 0])) * .5)             # legs, pale inside
    col = mix(col, white * .75, st(.030, .010, np.abs(u - .062)) * (u < .1) * (n[:, 1] < -.3) * .35); col = mix(col, black, st(.030, .022, u))                          # hooves
    throat = st(-.040, .012, h[:, 0] + .014 * nz(60) - .007) * (h[:, 0] < .13) * (part == 0); col = mix(col, white * .9, st(-.022, -.038, h[:, 2]) * throat * st(.47, .52, u)); neck = (f > .2) & ~((h[:, 0] > -.03) & (h[:, 2] > -.035)); col = mix(col, white * .75, neck * st(-.45, -.95, (n @ np.array([0, .62, .78]))) * st(.42, .56, u + .05 * nz(30)) * .75)
    face = (part == 0) & (h[:, 0] > -.05) & (u > .50); stem = face & (h[:, 2] > .034 + .0 * hl) & (h[:, 0] < .055); col = mix(col, red * 1.12, face * st(.02, .04, h[:, 2]) * st(.13, .08, h[:, 0]))
    line = np.abs(hl - (.008 + .115 * np.clip(.108 - h[:, 0], 0, .1))); col = mix(col, black * 1.6, face * st(.0062, .0032, line) * (h[:, 2] > .006) * st(.108, .098, h[:, 0]) * .92)                    # the dark V on the face
    col = mix(col, deep, face * st(.115, .150, h[:, 0]) * .75 * (h[:, 2] > -.036)); col = np.where((face & (h[:, 0] > .163) & (h[:, 2] > -.034))[:, None], black * 1.5, col); col = np.where((face & (np.abs(h[:, 2] - np.interp(h[:, 0], (.09, .13, .17), (-.030, -.034, -.033))) < .0016) & (h[:, 0] > .097))[:, None], black, col)
    er = np.sqrt((h[:, 0] - EYE[0]) ** 2 + (h[:, 2] - EYE[2]) ** 2); col = mix(col, black * 1.5, face * st(.0160, .0120, er) * (hl > .02) * .95); col = np.where((face & (np.hypot((h[:, 0] - .079) * .6 - (h[:, 2] - .003) * .3, (h[:, 2] - .003) * 1.5 + (h[:, 0] - .079) * .6) < .0050) & (hl > .015))[:, None], black * 1.4, col)       # eye rim and scent gland
    hair = nz(900, 1, .16, .5) * .55 + nz(420, 1, .2, .6) * .45; col = col * np.where(part == 0, .74 + .52 * hair, 1)[:, None]
    ear = part == 3; inner = (n * np.where(p[:, 0:1] > 0, 1, -1) * [1, 0, 0]).sum(1) + -n[:, 1] > .45; col[ear] = (np.where(inner[:, None], white * .55, (dark + red) * .5) * (.8 + .4 * nz(300))[:, None])[ear]
    col[part == 1] = (.010, .006, .004); an = part == 2; col[an] = (mix(np.repeat(np.array([[.17, .105, .058]], np.float32), len(p), 0), np.array((.52, .44, .32), np.float32), st(.140, .185, h[:, 2])) * (.7 + .6 * nz(260, 1, 1, .3))[:, None])[an]; col[part == 4] = (.62, .57, .45)
    shade = .80 + .20 * np.clip(n[:, 2] * .5 + .75, 0, 1); col *= shade[:, None]; lin = np.clip(col, 0, 1); srgb = np.where(lin < .0031308, lin * 12.92, 1.055 * lin ** (1 / 2.4) - .055)
    img = np.zeros((SIZE, SIZE, 4), np.float32); img[m, :3] = srgb; img[m, 3] = np.choose(part, (.14, .92, .35, .1, .5)); img = T.grow(img, m, 8); im = bpy.data.images.new('kakar_albedo', SIZE, SIZE, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'; im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(img.ravel()); im.filepath_raw = os.path.join(OUT, 'kakar_albedo.png'); im.file_format = 'PNG'; im.save()

# ---------------------------------------------------------------- movement
def mover(rig):
    rest = {b.name: b.matrix_local.copy() for b in rig.data.bones}; par = {b.name: b.parent.name if b.parent else None for b in rig.data.bones}; order = [b.name for b in rig.data.bones]; L = {b.name: b.length for b in rig.data.bones}
    for pb in rig.pose.bones: pb.rotation_mode = 'QUATERNION'
    stats = {}
    def clip(name, frames, fn, speed=0, stance=1, loop=True):
        act = bpy.data.actions.new(name); act.use_fake_user = True; rig.animation_data_create().action = act; worst = -9; prev = {}; tracks = {}
        for fr in range(frames + 1):
            t = (fr % frames) / frames if loop else fr / frames; S = fn(t); pose = {}
            def local(n, yaw=0, pitch=0, roll=0, move=Vector()):
                p = par[n]; m = (pose[p] @ rest[p].inverted() if p else Matrix()) @ rest[n]; R = Matrix.Rotation(rad(yaw), 4, 'Z') @ Matrix.Rotation(rad(pitch), 4, 'X') @ Matrix.Rotation(rad(roll), 4, 'Y'); o = m.translation + move; m = R @ m; m.translation = o; pose[n] = m
            def aim(n, a, b): p = par[n]; m = (pose[p] @ rest[p].inverted() if p else Matrix()) @ rest[n]; m = m.to_3x3().col[1].rotation_difference(b - a).to_matrix().to_4x4() @ m; m.translation = a; pose[n] = m
            local('root', move=P(S.get('f', 0), S.get('l', 0), S.get('u', 0)), pitch=S.get('pitch', 0))
            for n in ('pelvis', 'spine1', 'chest', 'neck1', 'neck2', 'head', 'tail', 'ear.L', 'ear.R'): local(n, *S.get(n, (0, 0, 0)))
            for sd, s in (('L', 1), ('R', -1)):
                for chain, key in ((HIND, 'h' + sd), (FORE, 'f' + sd)):
                    ff, lift, met, toe, *out = S['feet'][key]; front = chain is FORE; hoof = chain[-2]; nm = lambda n: f'{n}.{sd}'; rh = {n: P(a, s * b, c) for n, a, b, c in chain if n}; en = {chain[i][0]: P(chain[i + 1][1], s * chain[i + 1][2], chain[i + 1][3]) for i in range(len(chain) - 1)}
                    foot = P(hoof[1] + ff, s * hoof[2] * S.get('narrow', 1) + (out[0] if out else 0), hoof[3] + lift); mn, pn = chain[-3][0], chain[-2][0]; ankle = foot + Matrix.Rotation(rad(-met), 3, 'X') @ (rh[mn] - en[mn]); top = chain[0][0]; pr = 'chest' if front else 'pelvis'; cm = pose[pr] @ rest[pr].inverted()
                    if front: a = cm @ rh['scapula']; jd = Matrix.Rotation(rad(-min(max(ff, -.25), .25) * 60), 3, 'X') @ (cm.to_3x3() @ (en['scapula'] - rh['scapula'])); aim(nm('scapula'), a, a + jd); joint, up, lo = a + jd, 'humerus', 'radius'
                    else: joint, up, lo = cm @ rh['femur'], 'femur', 'tibia'
                    la, lb = L[nm(up)], L[nm(lo)]; d = ankle - joint; dist = min(d.length, (la + lb) * .999); worst = max(worst, d.length - la - lb); nn = d.normalized(); x = (la * la - lb * lb + dist * dist) / (2 * dist); hh = math.sqrt(max(0, la * la - x * x)); q = Vector((0, nn.z, -nn.y)); q = q if (q.y < 0) == (not front) else -q; kn = joint + nn * x + q * hh; an = joint + nn * dist
                    aim(nm(up), joint, kn); aim(nm(lo), kn, an); aim(nm(mn), an, an + (foot - ankle)); ft = an + (foot - ankle); aim(nm(pn), ft, ft + Matrix.Rotation(rad(-toe), 3, 'X') @ (en[pn] - rh[pn])); tracks.setdefault(key, []).append((t, -ft.y, ft.z))
            if 'after' in S: pose = {n: S['after'] @ m for n, m in pose.items()}                                                  # the whole body turned and moved
            for n in order:
                p = par[n]; r = rest[p].inverted() @ rest[n] if p else rest[n]; m = r.inverted() @ ((pose[p].inverted() @ pose[n]) if p else pose[n]); pb = rig.pose.bones[n]; pb.matrix_basis = m; k = pb.rotation_quaternion.copy()
                if n in prev and k.dot(prev[n]) < 0: k.negate(); pb.rotation_quaternion = k
                prev[n] = k; pb.keyframe_insert('rotation_quaternion', frame=fr)
                if n == 'root': pb.keyframe_insert('location', frame=fr)
        slip = {}
        if speed:
            for k, tr in tracks.items():
                q0 = fn.phase[k]; pts = [((t - q0) % 1, x) for t, x, _ in tr[:-1] if (t - q0) % 1 < stance * .97]; v = [x + speed * q * frames / FPS for q, x in pts]; slip[k] = round(100 * (max(v) - min(v)), 2)
        stats[name] = dict(frames=frames, too_short_cm=round(100 * max(worst, 0), 1), slip_cm=slip); return act
    return clip, stats

def gait(speed, frames, stance, phase, lift, fold, trunk, push=(26, 22)):
    half = speed * frames / FPS * stance / 2; mids = dict(f=.0, h=.0)
    def fn(t):
        S = trunk(t); feet = {}
        for k, ph in phase.items():
            q = (t - ph) % 1; fr = k[0] == 'f'; m0 = S.get('mid', {}).get(k[0], 0); land, off = (12, -push[0]) if fr else (6, -push[1])
            if q < stance: a = q / stance; x = half - 2 * half * a; up = 0; e = smooth((a - .5) / .5); met = land * (1 - a) + off * e; toe = 0
            else:
                a = (q - stance) / (1 - stance); g = a - math.sin(2 * math.pi * a) / (2 * math.pi) * .5; x = -half + 2 * half * g; up = lift * math.sin(math.pi * a ** .85) ** 1.2; met = off * (1 - smooth(a / .8)) + land * smooth((a - .4) / .6) - fold * (1 if fr else .35) * math.sin(math.pi * a); toe = -(55 if fr else 45) * math.sin(math.pi * a)
            feet[k] = (x + m0, up, met, toe)
        S['feet'] = feet; return S
    fn.phase = phase; return fn
STAND = dict(fL=(.02, 0, 0, 0), fR=(-.02, 0, 0, 0), hL=(-.03, 0, 0, 0), hR=(.03, 0, 0, 0)); s_ = lambda t, k=1, p=0: math.sin(2 * math.pi * (k * t + p)); pulse = lambda t, c, w: math.exp(-((t - c) / w) ** 2)
def walk_trunk(t): return dict(u=-.024 + .005 * s_(t, 2, .15), pelvis=(2.5 * s_(t, 1, .2), 0, 2 * s_(t)), spine1=(-2 * s_(t, 1, .2), .5 * s_(t, 2), -1), chest=(-1 * s_(t, 1, .2), .5 * s_(t, 2, .3), -1.5 * s_(t)), neck1=(0, 10 + 2.5 * s_(t, 2, .35), 0), neck2=(0, 8 + 2 * s_(t, 2, .4), 0), head=(0, -14 - 3 * s_(t, 2, .38), 0), tail=(3 * s_(t, 1, .4), 0, 0), narrow=.8, **{'ear.L': (6 * pulse(t, .5, .1), 0, 0), 'ear.R': (0, 0, 0)})
def run_trunk(t):
    e = s_(t, 1, .06)                                      # +1 stretched after the hind legs push, -1 gathered
    return dict(u=.030 * (-math.cos(4 * math.pi * (t - .09))) - .012, pitch=-6 * math.cos(2 * math.pi * (t - .20)), pelvis=(0, 5 * -e, 0), spine1=(0, 5 * e, 0), chest=(0, 3 * e, 0), neck1=(0, 14 - 4 * e, 0), neck2=(0, 10 - 3 * e, 0), head=(0, -18 + 6 * math.cos(2 * math.pi * (t - .20)), 0), tail=(0, 112, 0), narrow=.75, mid=dict(f=.01, h=-.01), **{'ear.L': (-18, 20, 0), 'ear.R': (18, 20, 0)})
def graze(t):
    b = s_(t, 9) * (.55 + .45 * s_(t, 1)); step = .012 * s_(t)
    return dict(u=-.034, f=.012, pelvis=(0, 2, 0), spine1=(0, 3, 0), chest=(0, 13, 0), neck1=(5 * s_(t), 56 + 1.5 * s_(t, 2), 0), neck2=(6 * s_(t), 50 + 1.5 * s_(t, 2, .1), 0), head=(4 * s_(t, 1, .1), -48 + 3.0 * b, 0), tail=(16 * (pulse(t, .30, .02) - pulse(t, .335, .02) + pulse(t, .37, .02)), 0, 0), feet=dict(fL=(.055, 0, 2, 0), fR=(-.035, 0, -3, 0), hL=(-.03, 0, 0, 0), hR=(.035, 0, 0, 0)), **{'ear.L': (14 * pulse(t, .62, .03), 0, 0), 'ear.R': (-14 * pulse(t, .20, .03), 0, 0)})
def stand(t):
    y = 26 * smooth((t - .08) / .10) - 52 * smooth((t - .42) / .14) + 26 * smooth((t - .82) / .12)
    return dict(u=-.004 + .0015 * s_(t, 3), neck1=(y * .30, 2, 0), neck2=(y * .35, 2, 0), head=(y * .45, -3 + 1.5 * s_(t, 2), 0), chest=(0, .5 * s_(t, 3), 0), tail=(10 * (pulse(t, .60, .02) - pulse(t, .63, .02)), 0, 0), feet=STAND, **{'ear.L': (16 * pulse(t, .25, .02) - 10 * pulse(t, .7, .05), 0, 0), 'ear.R': (-16 * pulse(t, .52, .02) + 10 * pulse(t, .3, .05), 0, 0)})
def alert(t):
    k = pulse(t, .55, .035); st = dict(STAND); st['fL'] = (.02 + .02 * k, .085 * k, -38 * k, -40 * k)      # one stamp of a forefoot
    return dict(u=.004, chest=(0, -2, 0), neck1=(0, -9 + .6 * s_(t, 3), 0), neck2=(0, -9, 0), head=(0, 12, 0), tail=(0, 30, 0), feet=st, **{'ear.L': (20, -8, 0), 'ear.R': (-20, -8, 0)})
def bark(t):
    k = pulse(t, .22, .07); r = pulse(t, .42, .12)
    S = alert(0); S.update(u=.004 - .012 * k, f=.010 * k, chest=(0, -2 + 4 * k, 0), neck1=(0, -9 + 13 * k - 4 * r, 0), neck2=(0, -9 + 10 * k - 3 * r, 0), head=(0, 12 - 26 * k + 5 * r, 0), tail=(0, 30 + 60 * k, 0)); return S

def faller(mid=.45, half=.100, legs=.055, neck=(20, 14, 6), nod=(8, 8, 0), drop=.15):
    """The legs give way, the body rolls on its left side, the head sinks. mid: height of the middle of the body, half: half its width."""
    def fall(t):
        a, r, e = smooth(t / .32), smooth((t - .16) / .44), smooth((t - .42) / .46); down = drop * a; z = (mid - down) * (1 - r) + half * r + .02 * math.sin(math.pi * r)
        low, high = half - .030 - legs, half - .075 + legs; low, high = max(low, -.02) * r, high * r; fold = a * (1 - .55 * e)
        feet = dict(fL=(.02 + .10 * e, .05 * r, 14 * a - 26 * fold * r, -20 * e, low), fR=(-.02 + .17 * e, .06 * r, 10 * a - 20 * fold * r, -20 * e, high), hL=(-.03 - .05 * e, .02 * r, 10 * a - 20 * e, -16 * e, low), hR=(.03 - .13 * e, .05 * r, 12 * a - 26 * e, -16 * e, high))
        S = dict(u=-down * (1 - .75 * e * r), neck1=(neck[0] * e, 12 * a + nod[0] * e, 0), neck2=(neck[1] * e, 8 * a + nod[1] * e, 0), head=(neck[2] * e, 6 * a + nod[2] * e, 0), pelvis=(-4 * e, 2 * a, 0), tail=(0, 10 * e, 0), feet=feet, **{'ear.L': (0, 12 * e, 0), 'ear.R': (0, 12 * e, 0)})
        S['after'] = Matrix.Translation((0, 0, z)) @ Matrix.Rotation(rad(86 * r), 4, 'Y') @ Matrix.Translation((0, 0, -(mid - down * (1 - .75 * e * r)))); return S
    return fall

bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene; scene.render.fps = FPS
rig = armature(); body = flesh(); bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig; bpy.ops.object.parent_set(type='ARMATURE_NAME')
def weigh():
    """Each point follows the bones it lies close to, measured from the surface of the flesh around each bone."""
    R_ = dict(pelvis=.095, spine1=.105, chest=.105, neck1=.070, neck2=.050, head=.045, tail=.018, scapula=.045, humerus=.045, radius=.028, metacarpal=.014, forehoof=.013, femur=.060, tibia=.032, metatarsal=.014, hindhoof=.014); co = np.array([v.co[:] for v in body.data.vertices]); names = [b.name for b in rig.data.bones if b.use_deform and not b.name.startswith('ear')]; w = []
    for n in names:
        b = rig.data.bones[n]; a, d = np.array(b.head_local), np.array(b.tail_local - b.head_local); k = np.clip((co - a) @ d / (d @ d), 0, 1); dist = np.linalg.norm(co - a - k[:, None] * d, axis=1); x = 1 / (np.maximum(dist - R_[n.split('.')[0]], 0) + .020) ** 3.2
        if '.' in n: s = 1 if n.endswith('L') else -1; x *= np.where(co[:, 2] > .30, T.step(.0, .070, co[:, 0] * s), co[:, 0] * s > 0)
        w.append(x)
    w = np.array(w); w /= w.sum(0); w[w < .02] = 0; w /= w.sum(0); body.vertex_groups.clear()
    for n, x in zip(names, w):
        g = body.vertex_groups.new(name=n)
        for i in np.nonzero(x)[0]: g.add([int(i)], float(x[i]), 'REPLACE')
weigh()
for g in [g for g in body.vertex_groups if g.name.startswith('ear')]: body.vertex_groups.remove(g)
for sd, o in (('.L', 1), ('.R', -1)):
    for g in [g for g in body.vertex_groups if g.name.endswith(sd)]: g.remove([v.index for v in body.data.vertices if v.co.x * o < -.008])
bpy.context.view_layer.objects.active = body; bpy.ops.object.mode_set(mode='WEIGHT_PAINT'); bpy.ops.object.vertex_group_smooth(group_select_mode='ALL', factor=.5, repeat=14, expand=0); bpy.ops.object.mode_set(mode='OBJECT')
hd = body.vertex_groups['head']; co = np.array([v.co[:] for v in body.data.vertices]); h = to_head(co); rigid = [int(i) for i in np.where((h[:, 0] > .02) & (co[:, 2] > .50) | (h[:, 2] > .05) & (co[:, 2] > .64))[0]]
for g in body.vertex_groups:
    if g != hd: g.remove(rigid)
hd.add(rigid, 1, 'REPLACE')
fine = body.copy(); fine.data = body.data.copy(); bpy.context.collection.objects.link(fine); fine.modifiers.clear()
arm = body.modifiers[0]; name = arm.name; body.modifiers.clear(); body.data.calc_loop_triangles(); mod(body, 'DECIMATE', ratio=4300 / len(body.data.loop_triangles))
bm = bmesh.new(); bm.from_mesh(body.data); ed = {e for f in bm.faces if to_head(np.array(f.calc_center_median()))[0] > -.03 and f.calc_center_median().z > .52 for e in f.edges}; bmesh.ops.subdivide_edges(bm, edges=list(ed), cuts=1, use_grid_fill=True); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3]); bm.to_mesh(body.data); bm.free(); mod(body, 'SHRINKWRAP', target=fine); bpy.data.objects.remove(fine)
parts(body); bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False); paint(body)
m1 = body.modifiers.new('rig', 'ARMATURE'); m1.object = rig
low = body.copy(); low.data = body.data.copy(); low.name = 'KakarLow'; bpy.context.collection.objects.link(low); low.modifiers.clear(); mod(low, 'DECIMATE', ratio=.34); low.modifiers.new('rig', 'ARMATURE').object = rig
clip, stats = mover(rig); W = dict(hL=0, fL=.22, hR=.5, fR=.72); R = dict(hL=0, hR=.05, fR=.40, fL=.47)
CLIPS = dict(Walk=(24, gait(.7, 24, .62, W, .045, 45, walk_trunk), .7, .62), Run=(14, gait(7., 14, .13, R, .12, 60, run_trunk, (44, 38)), 7., .13), Graze=(180, graze), Stand=(150, stand), Alert=(120, alert), Bark=(24, bark), Fall=(39, faller(), 0, 1, False))
ACT = {k: clip(k, *v) for k, v in CLIPS.items()}
tr = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons); bb = np.array([v.co[:] for v in body.data.vertices]); rep = dict(triangles=tr(body), low=tr(low), unweighted=sum(1 for v in body.data.vertices if not v.groups), back_m=round(float(bb[(np.abs(bb[:, 1] - .28) < .05), 2].max()), 2), shoulder_m=round(float(bb[(np.abs(bb[:, 1] + .12) < .03), 2].max()), 2), moves=stats); print('REPORT', json.dumps(rep, indent=0).replace('\n', ' '))

def use(k):
    rig.animation_data.action = ACT[k]
    if ACT[k].slots: rig.animation_data.action_slot = ACT[k].slots[0]
def studio():
    low.hide_render = True; m = bpy.data.materials.new('Kakar'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; b = n['Principled BSDF']; t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(OUT, 'kakar_albedo.png')); t.image.alpha_mode = 'CHANNEL_PACKED'; l.new(t.outputs[0], b.inputs['Base Color']); r = n.new('ShaderNodeMath'); r.operation = 'SUBTRACT'; r.inputs[0].default_value = 1; l.new(t.outputs[1], r.inputs[1]); l.new(r.outputs[0], b.inputs['Roughness']); b.inputs['Specular IOR Level'].default_value = .3; body.data.materials.clear(); body.data.materials.append(m)
    me = bpy.data.meshes.new('Floor'); s = 30; me.from_pydata([(-s, -s, 0), (s, -s, 0), (s, s, 0), (-s, s, 0)], [], [(0, 1, 2, 3)]); g = bpy.data.objects.new('Floor', me); scene.collection.objects.link(g); m = bpy.data.materials.new('Floor'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; c = n.new('ShaderNodeTexCoord'); ck = n.new('ShaderNodeTexChecker'); ck.inputs['Scale'].default_value = 4; ck.inputs[1].default_value = (.13, .115, .07, 1); ck.inputs[2].default_value = (.10, .09, .055, 1); l.new(c.outputs['Object'], ck.inputs[0]); l.new(ck.outputs[0], n['Principled BSDF'].inputs['Base Color']); n['Principled BSDF'].inputs['Roughness'].default_value = 1; me.materials.append(m)
    w = bpy.data.worlds.new('W'); scene.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.42, .50, .56, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .75; sun = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN')); sun.data.energy = 3.5; sun.data.angle = .03; sun.data.color = (1, .90, .74); sun.rotation_euler = (-Vector((.75, -.55, .75))).to_track_quat('-Z', 'Y').to_euler(); scene.collection.objects.link(sun)
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); scene.collection.objects.link(cam); scene.camera = cam; scene.render.engine = 'BLENDER_EEVEE_NEXT'; scene.eevee.taa_render_samples = 6; scene.view_settings.view_transform = 'AgX'; scene.view_settings.look = 'AgX - Medium High Contrast'; scene.view_settings.exposure = .4; return cam, g
def shot(cam, path, f, t, lens, w, h): f, t = Vector(f), Vector(t); cam.location = f; cam.rotation_euler = (t - f).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens; scene.render.resolution_x, scene.render.resolution_y = w, h; scene.render.filepath = os.path.join(OUT, path); bpy.ops.render.render(write_still=True)
SIDE = ((2.6, -.35, .60), (0, -.02, .38), 66)
if 'stills' in ARGS or 'video' in ARGS: cam, floor = studio()
if 'stills' in ARGS:
    use('Stand'); scene.frame_set(0); shot(cam, 'k_side.png', *SIDE[:2], 72, 800, 600); shot(cam, 'k_front.png', (1.25, -2.0, .8), (0, 0, .40), 70, 800, 600); shot(cam, 'k_back.png', (-1.2, 2.1, .8), (0, 0, .40), 70, 800, 600); shot(cam, 'k_face.png', (.55, -1.05, .74), (.0, -.36, .66), 80, 800, 600)
    for k, fr in (('Walk', (0, 7, 15, 22)), ('Run', (0, 3, 7, 10)), ('Graze', (0,)), ('Alert', (66,)), ('Bark', (5,)), ('Stand', (45,)), ('Fall', (0, 10, 18, 26, 39))):
        use(k)
        for i, x in enumerate(fr): scene.frame_set(x); shot(cam, f'k_{k}_{i}.png', *SIDE, 400, 300)
if 'video' in ARGS:
    os.makedirs(os.path.join(OUT, 'kf'), exist_ok=True); i = 0
    for k, n, v in (('Graze', 60, 0), ('Alert', 80, 0), ('Bark', 48, 0), ('Run', 42, 7.), ('Walk', 60, .7)):
        use(k); L_ = CLIPS[k][0]
        for x in range(n): scene.frame_set((x + (30 if k == 'Alert' else 0)) % L_); floor.location.y = (v * x / FPS) % .5; shot(cam, f'kf/{i:04d}.png', *SIDE, 640, 480); i += 1
if 'export' in ARGS:
    ART = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', '_Project', 'Art', 'Animals', 'Kakar')); os.makedirs(ART, exist_ok=True); low.hide_render = False
    for o in (body, low): o.data.materials.clear(); o.data.materials.append(bpy.data.materials.get('KakarSkin') or bpy.data.materials.new('KakarSkin'))
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in (body, low, rig)]; bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=os.path.join(ART, 'Kakar.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False, bake_anim=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_simplify_factor=0, mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y'); shutil.copy(os.path.join(OUT, 'kakar_albedo.png'), ART); print('EXPORTED', os.listdir(ART))
