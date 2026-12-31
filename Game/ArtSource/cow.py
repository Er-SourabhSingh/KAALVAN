"""Builds a small hill cow with the tools of kakar.py: other bones, other flesh, other colours, calm movements (SPEC-24, section 7).

Run:  blender -b --factory-startup -P cow.py -- <output folder> [stills] [export]
All measures here are half of the real ones; the game shows her at twice this size (1.06 m at the shoulder).
Shaped from general knowledge of small Himalayan cattle, not from a measured animal.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
text = open(os.path.join(HERE, 'kakar.py'), encoding='utf8').read(); mark = 'bpy.ops.wm.read_factory_settings(use_empty=True); scene'; tools, work = text.split(mark); work = mark + work
def swap(a, b):
    global work
    assert work.count(a) >= 1, a
    work = work.replace(a, b)
exec(compile(tools, 'kakar.py', 'exec'))

HEAD_O, HEAD_PITCH = (.378, .560), rad(-46)
SPINE = {'root': ((-.33, .40), (-.33, .50), None), 'pelvis': ((-.33, .46), (-.20, .46), 'root'), 'spine1': ((-.20, .46), (-.03, .45), 'pelvis'), 'chest': ((-.03, .45), (.17, .44), 'spine1'),
         'neck1': ((.17, .44), (.29, .495), 'chest'), 'neck2': ((.29, .495), (.40, .558), 'neck1'), 'head': ((.40, .558), (.55, .40), 'neck2'), 'tail': ((-.43, .50), (-.49, .30), 'pelvis')}
FORE = [('scapula', .165, .060, .48), ('humerus', .215, .076, .375), ('radius', .130, .078, .310), ('metacarpal', .150, .072, .185), ('forehoof', .155, .069, .052), (None, .182, .069, .012)]
HIND = [('femur', -.335, .070, .455), ('tibia', -.250, .088, .330), ('metatarsal', -.385, .078, .222), ('hindhoof', -.355, .072, .052), (None, -.328, .072, .012)]
SPINE = {n: ((W(a[0]), a[1]), (W(b[0]), b[1]), p) for n, (a, b, p) in SPINE.items()}; FORE, HIND = ([(n, W(f), l, u) for n, f, l, u in c] for c in (FORE, HIND))
EAR = {s: (H(-.010, k * .046, .022), H(-.034, k * .118, .012)) for s, k in (('L', 1), ('R', -1))}
EYE = (.046, .0510, .0110)

def flesh():
    X, Z = Vector((1, 0, 0)), Vector((0, 0, 1)); bm = bmesh.new()
    loft(bm, [(B(f, 0, u), X, Z, w, hu, hd) for f, u, w, hu, hd in curve([
        (-.468, .440, .030, .050, .050), (-.448, .448, .076, .078, .105), (-.385, .445, .112, .088, .140), (-.30, .435, .120, .094, .152), (-.17, .420, .138, .102, .172), (-.03, .410, .142, .110, .178),
        (.09, .410, .126, .126, .168), (.15, .415, .108, .146, .162), (.21, .420, .084, .118, .140), (.255, .425, .052, .074, .095), (.285, .425, .020, .030, .040)], 2)])
    nk = curve([(.11, .425, .084, .112, .145), (.18, .445, .070, .094, .132), (.25, .480, .057, .078, .112), (.32, .520, .049, .062, .090), (.375, .550, .045, .052, .066), (.402, .566, .034, .036, .038)], 2); c = [B(p[0], 0, p[1]) for p in nk]; rings = []
    for i, p in enumerate(nk): d = (c[min(i + 1, len(c) - 1)] - c[max(i - 1, 0)]).normalized(); up = d.cross(X); up = up if up.z > 0 else -up; rings.append((c[i], X, up, p[2], p[3], p[4]))
    loft(bm, rings); hu = (H(0, 0, 1) - H(0, 0, 0)).normalized()
    loft(bm, [(H(a, 0, u), X, hu, w, t, b) for a, u, w, t, b in curve([(-.050, 0, .024, .022, .024), (-.032, 0, .048, .038, .040), (.010, 0, .056, .043, .050), (.055, -.002, .051, .040, .051), (.100, -.008, .041, .034, .043), (.145, -.012, .0345, .030, .036), (.180, -.014, .0355, .029, .033), (.204, -.015, .031, .024, .027), (.217, -.015, .014, .011, .013)], 2)])
    tube(bm, [B(f, 0, u) for f, u in ((.27, .372), (.245, .330), (.215, .292), (.18, .262))], [(.022, .010), (.034, .012), (.034, .013), (.018, .010)])                    # the loose skin under the neck
    ball(bm, B(-.245, 0, .272), (.055, .052, .036))
    for s in (1, -1):
        ball(bm, H(.040, s * .042, .023), (.022, .013, .012)); ball(bm, H(.015, s * .036, -.028), (.040, .017, .030)); ball(bm, H(.196, s * .017, .002), (.015, .012, .012)); ball(bm, H(-.026, s * .033, .034), (.018, .018, .016)); ball(bm, B(-.36, s * .075, .505), (.040, .028, .024))
        for f in (-.225, -.265): tube(bm, [B(f, s * .022, .245), B(f, s * .024, .225), B(f, s * .024, .212)], [(.008, .008), (.007, .007), (.004, .004)], 10)
        limb(bm, [(.150, .055, .460, .066, .040), (.178, .072, .385, .068, .045), (.150, .078, .310, .047, .035), (.145, .075, .245, .031, .027), (.150, .072, .186, .0255, .0240), (.152, .070, .120, .0170, .0165), (.154, .069, .068, .0205, .0195), (.164, .069, .034, .0215, .0210), (.172, .069, .004, .0255, .0240)], s)
        limb(bm, [(-.345, .060, .460, .098, .055), (-.325, .078, .395, .104, .057), (-.285, .088, .325, .072, .045), (-.315, .084, .270, .041, .031), (-.373, .078, .222, .0305, .0240), (-.368, .075, .155, .0200, .0185), (-.357, .072, .074, .0210, .0200), (-.345, .072, .036, .0225, .0220), (-.334, .072, .004, .0265, .0250)], s)
    tl = [(-.440, .512, .020, .022), (-.480, .480, .013, .014), (-.500, .400, .0095, .0095), (-.502, .310, .0085, .0085), (-.502, .250, .0125, .0125), (-.500, .200, .0170, .0170), (-.496, .150, .0060, .0060)]; tube(bm, [B(f, 0, u) for f, u, *_ in tl], [(a, b) for *_, a, b in tl])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('KakarBody'); bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new('KakarBody', me); bpy.context.collection.objects.link(ob); bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    mod(ob, 'REMESH', mode='VOXEL', voxel_size=.0044); mod(ob, 'SMOOTH', factor=.5, iterations=16); carve(ob); return ob

LIP = lambda a: np.interp(a, (.10, .15, .21), (-.026, -.034, -.030))
def carve(ob):
    me = ob.data; n = len(me.vertices); co = np.empty(n * 3, np.float32); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3); no = np.empty(n * 3, np.float32); me.vertices.foreach_get('normal', no); no = no.reshape(-1, 3); h = to_head(co); h[:, 1] = np.abs(h[:, 1]); near = lambda c, r: np.exp(-(((h - np.array(c)) / np.array(r)) ** 2).sum(-1))
    b = -.0060 * near(EYE, (.014, .016, .011)) - .0050 * near((.207, .017, -.002), (.006, .006, .005)); b -= .0024 * np.exp(-((h[:, 2] - LIP(h[:, 0])) / .0024) ** 2) * (h[:, 0] > .115) * (h[:, 0] < .23) * (co[:, 1] < -.36)
    f, l, u = UNW(-co[:, 1]), np.abs(co[:, 0]), co[:, 2]                                                                                                                     # hollows before the hip and between the ribs: she has been eating little
    b -= .010 * np.exp(-((f + .235) / .045) ** 2 - ((u - .470) / .038) ** 2) * (l > .05); rib = (f > -.20) & (f < .08) & (l > .08); b -= .0016 * rib * (.5 + .5 * np.cos((f + .16 * (u - .42)) * 2 * math.pi / .034)) * T.step(.29, .34, u) * T.step(.52, .47, u)
    me.vertices.foreach_set('co', (co + no * b[:, None]).ravel()); me.update()

def parts(body):
    """Eyes, ears and horns. Face attribute 'part': 1 eye, 2 horn, 3 ear."""
    def add(name, bm, pid, bone):
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); o.vertex_groups.new(name=bone).add(range(len(me.vertices)), 1, 'REPLACE'); me.attributes.new('part', 'INT', 'FACE').data.foreach_set('value', [pid] * len(me.polygons)); return o
    body.data.attributes.new('part', 'INT', 'FACE'); new = []
    for sd, s in (('L', 1), ('R', -1)):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=.0128); bmesh.ops.translate(bm, verts=bm.verts, vec=H(EYE[0], s * (EYE[1] - .0085), EYE[2])); new.append(add('Eye', bm, 1, 'head'))
        bm = bmesh.new(); q = curve([H(a, s * l, u)[:] + (r,) for a, l, u, r in ((-.026, .030, .036, .0135), (-.030, .056, .054, .0125), (-.022, .078, .080, .0100), (-.004, .086, .112, .0066), (.010, .080, .138, .0012))], 3); tube(bm, [Vector(p[:3]) for p in q], [(p[3], p[3]) for p in q], 9); new.append(add('Horn', bm, 2, 'head'))
        a, b = EAR[sd]; d = (b - a).normalized(); front = (H(1, s * .35, .15) - H(0, 0, 0)); front = (front - d * front.dot(d)).normalized(); side = d.cross(front); L = (b - a).length * 1.12; bm = bmesh.new(); rows = []
        for i in range(8):
            t = i / 7; w = .0225 * (max(math.sin(math.pi * (.10 + .87 * t) ** .82), 0) ** .75) + .001; rows.append([a - d * .006 + d * L * t + side * (w * x) - front * .55 * w * (1 - x * x) * (1 - .4 * t) for x in (k / 3 - 1 for k in range(7))])
        fr = [[bm.verts.new(p + front * .0012) for p in r] for r in rows]; bk = [[bm.verts.new(p - front * .0012) for p in r] for r in rows]
        for i in range(7):
            for k in range(6): bm.faces.new((fr[i][k], fr[i][k + 1], fr[i + 1][k + 1], fr[i + 1][k])); bm.faces.new((bk[i][k], bk[i + 1][k], bk[i + 1][k + 1], bk[i][k + 1]))
            for k in (0, 6): bm.faces.new((fr[i][k], fr[i + 1][k], bk[i + 1][k], bk[i][k]))
        new.append(add('Ear', bm, 3, f'ear.{sd}'))
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in new + [body]]; bpy.context.view_layer.objects.active = body; bpy.ops.object.join()
    for p in body.data.polygons: p.use_smooth = True

def paint(body):
    T.unwrap(body); me = body.data; me.calc_loop_triangles(); tri = np.array([t.vertices[:] for t in me.loop_triangles]); lp = np.array([t.loops[:] for t in me.loop_triangles]); uv = np.array([l.uv[:] for l in me.uv_layers[0].data])[lp]; pid = np.array([me.attributes['part'].data[t.polygon_index].value for t in me.loop_triangles])
    co = np.array([v.co[:] for v in me.vertices]); no = np.array([v.normal[:] for v in me.vertices]); tid, bc = T.raster(uv, tri); m = tid >= 0; q = tid[m]; w = bc[m][..., None]; p = (co[tri[q]] * w).sum(1).astype(np.float32); n = (no[tri[q]] * w).sum(1); part = pid[q]
    f, l, u = UNW(-p[:, 1]), np.abs(p[:, 0]), p[:, 2]; h = to_head(p); st = T.step; nz = lambda k, sx=1, sy=1, sz=1: T.noise(p * np.array([sx, sy, sz], np.float32), k); mix = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[:, None]
    brown, dark, white, black, pale = (np.array(c, np.float32) for c in ((.098, .046, .022), (.034, .019, .012), (.56, .51, .42), (.014, .011, .010), (.42, .33, .23))); col = np.repeat(brown[None], len(p), 0) * (.82 + .36 * nz(9))[:, None]
    face = (f > .36) & (h[:, 0] > -.05) & (part == 0); body_ = (part == 0) & ~face
    col = mix(col, dark, body_ * st(.24, .12, u) * .85); col = mix(col, dark, body_ * st(.04, .22, f) * .55); col = mix(col, dark, body_ * st(.495, .545, u) * .5)                      # darker legs, neck and back line
    col = mix(col, white, body_ * st(.05, .12, nz(6.5) + .22 * nz(26) - .755 + .42 * np.clip(.33 - u, -.2, .10) + .25 * np.clip(-f - .1, -.2, .2)) * (u > .20)); col = mix(col, white * .9, st(.270, .225, u) * (f < -.44) * (part == 0))          # white places at the belly, white tail end
    col = mix(col, pale * .8, body_ * st(-.5, -.95, n[:, 2]) * (u > .2) * (u < .3) * .5); col = mix(col, black, body_ * st(.040, .032, u) * (f > -.42))
    col = mix(col, dark, face * .5); col = mix(col, white, face * st(.017, .010, np.hypot(h[:, 1] * 1.25, (h[:, 0] - .030) * .55) + .008 * nz(70) - .004) * (h[:, 2] > .02)); col = mix(col, pale, face * st(.135, .160, h[:, 0]) * st(.205, .180, h[:, 0]) * .85); col = mix(col, black * 1.3, face * st(.176, .192, h[:, 0] + .004 * nz(90)))    # star, pale ring, black muzzle
    col = np.where((face & (np.abs(h[:, 2] - LIP(h[:, 0])) < .0016) & (h[:, 0] > .118))[:, None], black, col); er = np.hypot(h[:, 0] - EYE[0], h[:, 2] - EYE[2]); col = mix(col, black * 1.4, face * st(.0165, .0125, er) * (np.abs(h[:, 1]) > .025) * .95)
    hair = nz(700, 1, .2, .5) * .55 + nz(330, 1, .25, .6) * .45; col *= np.where(part == 0, .78 + .44 * hair, 1)[:, None]; dirt = nz(16) * st(.30, .10, u) * body_; col = mix(col, np.array((.16, .12, .08), np.float32), dirt * .45)
    ear = part == 3; col[ear] = (np.where((n[:, 1] < -.35)[:, None], pale * .7, brown * .8) * (.8 + .4 * nz(300))[:, None])[ear]; col[part == 1] = (.010, .006, .004); hn = part == 2; col[hn] = (mix(np.repeat(np.array([[.20, .17, .13]], np.float32), len(p), 0), black * 2, st(.085, .125, h[:, 2])) * (.75 + .5 * nz(240, 1, 1, .3))[:, None])[hn]
    col *= (.80 + .20 * np.clip(n[:, 2] * .5 + .75, 0, 1))[:, None]; lin = np.clip(col, 0, 1); srgb = np.where(lin < .0031308, lin * 12.92, 1.055 * lin ** (1 / 2.4) - .055); wet = face & (h[:, 0] > .188)
    img = np.zeros((SIZE, SIZE, 4), np.float32); img[m, :3] = srgb; img[m, 3] = np.where(wet, .55, np.choose(part, (.12, .92, .40, .1))); img = T.grow(img, m, 8); im = bpy.data.images.new('cow_albedo', SIZE, SIZE, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'; im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(img.ravel()); im.filepath_raw = os.path.join(OUT, 'cow_albedo.png'); im.file_format = 'PNG'; im.save()

SWISH = lambda t, *at: sum(34 * (pulse(t, a, .022) - pulse(t, a + .050, .022) + .6 * pulse(t, a + .095, .02)) for a in at)
FLICK = lambda t, *at: sum(22 * pulse(t, a, .012) for a in at)
def cow_stand(t):
    """She chews, looks round slowly, and drives flies away."""
    y = 15 * smooth((t - .20) / .12) - 27 * smooth((t - .52) / .16) + 12 * smooth((t - .84) / .12); chew = s_(t, 16) * (.4 + .6 * (s_(t, 2) > -.4))
    return dict(u=-.004 + .0012 * s_(t, 4), neck1=(y * .35, 3 + .6 * s_(t, 4), 0), neck2=(y * .35, 2, 0), head=(y * .3 + .7 * chew, -2 + .9 * abs(chew), .8 * chew), chest=(0, .4 * s_(t, 4), 0), tail=(SWISH(t, .10, .46, .74), 0, 0), feet=STAND, **{'ear.L': (FLICK(t, .15, .42, .78), 0, 0), 'ear.R': (-FLICK(t, .30, .60), 0, 0)})
def cow_eat(t):
    """Straw from the ground: pull, lift a little, chew."""
    b = s_(t, 7); y = 7 * s_(t)
    return dict(u=-.022, f=.010, pelvis=(0, 1, 0), spine1=(0, 2, 0), chest=(0, 9, 0), neck1=(y * .5, 37 + 1.6 * s_(t, 2), 0), neck2=(y * .5, 35 + 1.6 * s_(t, 2, .1), 0), head=(y * .4 + 2.2 * b, -34 + 3.5 * abs(b), 0), tail=(SWISH(t, .22, .66), 0, 0), feet=dict(fL=(.060, 0, 2, 0), fR=(-.035, 0, -3, 0), hL=(-.03, 0, 0, 0), hR=(.035, 0, 0, 0)), **{'ear.L': (FLICK(t, .35, .80), 0, 0), 'ear.R': (-FLICK(t, .12, .55), 0, 0)})
def cow_walk(t): S = walk_trunk(t); S.update(neck1=(0, 5 + 1.5 * s_(t, 2, .35), 0), neck2=(0, 4 + 1.5 * s_(t, 2, .4), 0), head=(0, -7 - 2 * s_(t, 2, .38), 0)); return S
def cow_run(t): S = run_trunk(t); S.update(u=S['u'] * .6 - .01, pitch=S['pitch'] * .6, neck1=(0, -2, 0), neck2=(0, -2, 0), head=(0, 2 + 3 * math.cos(2 * math.pi * (t - .2)), 0), tail=(0, 60, 0)); return S

swap("R_ = dict(pelvis=.095, spine1=.105, chest=.105, neck1=.070, neck2=.050, head=.045, tail=.018, scapula=.045, humerus=.045, radius=.028, metacarpal=.014, forehoof=.013, femur=.060, tibia=.032, metatarsal=.014, hindhoof=.014)", "R_ = dict(pelvis=.115, spine1=.135, chest=.135, neck1=.085, neck2=.060, head=.052, tail=.016, scapula=.055, humerus=.055, radius=.034, metacarpal=.020, forehoof=.020, femur=.080, tibia=.042, metatarsal=.021, hindhoof=.021)")
swap("(h[:, 0] > .02) & (co[:, 2] > .50) | (h[:, 2] > .05) & (co[:, 2] > .64)", "(h[:, 0] > .02) & (-co[:, 1] > .335)")
swap("to_head(np.array(f.calc_center_median()))[0] > -.03 and f.calc_center_median().z > .52", "to_head(np.array(f.calc_center_median()))[0] > -.03 and -f.calc_center_median().y > .345")
swap("4300 /", "5200 /"); swap("Walk=(24, gait(.7, 24, .62, W, .045, 45, walk_trunk), .7, .62), Run=(14, gait(7., 14, .13, R, .12, 60, run_trunk, (44, 38)), 7., .13), Graze=(180, graze), Stand=(150, stand), Alert=(120, alert), Bark=(24, bark), Fall=(39, faller(), 0, 1, False)", "Stand=(240, cow_stand), Eat=(200, cow_eat), Walk=(30, gait(.48, 30, .62, W, .038, 40, cow_walk), .48, .62), Run=(17, gait(2.6, 17, .26, R, .07, 55, cow_run, (40, 34)), 2.6, .26), Fall=(46, faller(mid=.41, half=.135, legs=.072, neck=(16, 14, 6)), 0, 1, False)")
swap("kakar_albedo", "cow_albedo"); swap("'Kakar.fbx'", "'Cow.fbx'"); swap("'Animals', 'Kakar'", "'Animals', 'Cow'"); swap("KakarLow", "CowLow"); swap("KakarSkin", "CowSkin")
swap("for k, fr in (('Walk', (0, 7, 15, 22)), ('Run', (0, 3, 7, 10)), ('Graze', (0,)), ('Alert', (66,)), ('Bark', (5,)), ('Stand', (45,)), ('Fall', (0, 10, 18, 26, 39))):", "for k, fr in (('Eat', (0, 60)), ('Stand', (28, 90)), ('Walk', (0, 8)), ('Run', (0, 8)), ('Fall', (12, 22, 46))):")
work = work.replace("rig = armature();", "rig = armature(); rig.name = 'Cow';", 1)
exec(compile(work, 'kakar.py (cow)', 'exec'))
