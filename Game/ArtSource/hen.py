"""Hen and cock of a hill village: body, 14 bones, colours, stand, peck, walk, run, fall (SPEC-25).

Run:  blender -b --factory-startup -P hen.py -- <output folder> <Hen|Cock> [stills] [export]
Built 4 times larger than life (a remesh needs size); the game shows it at a quarter. Shaped from general knowledge.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
text = open(os.path.join(HERE, 'kakar.py'), encoding='utf8').read(); tools = text.split('bpy.ops.wm.read_factory_settings(use_empty=True); scene')[0]; exec(compile(tools, 'kakar.py', 'exec'))
KIND = ARGS[1]; COCK = KIND == 'Cock'; X, Z = Vector((1, 0, 0)), Vector((0, 0, 1)); SIZE = T.SIZE = 512; low_ = KIND.lower()
BONES = dict(root=((0, 0, .70), (0, 0, .90), None), body=((-.25, 0, .82), (.25, 0, .92), 'root'), tail=((-.38, 0, .98), (-.72, 0, 1.30), 'body'), neck1=((.27, 0, 1.00), (.37, 0, 1.24), 'body'), neck2=((.37, 0, 1.24), (.41, 0, 1.44), 'neck1'), head=((.41, 0, 1.44), (.62, 0, 1.46), 'neck2'))
LEG = [('thigh', -.02, .13, .72), ('shin', .10, .12, .50), ('shank', -.08, .115, .28), ('toes', -.03, .11, .045), (None, .16, .11, .03)]
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene; scene.render.fps = FPS
arm = bpy.data.armatures.new('HenRig'); rig = bpy.data.objects.new(KIND, arm); scene.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
def bone(n, a, b, p):
    e = arm.edit_bones.new(n); e.head, e.tail = P(*a), P(*b); e.align_roll(X)
    if p: e.parent = arm.edit_bones[p]
for n, (a, b, p) in BONES.items(): bone(n, a, b, p)
for sd, s in (('L', 1), ('R', -1)):
    p = 'body'
    for (n, f, l, u), (_, f2, l2, u2) in zip(LEG, LEG[1:]): bone(f'{n}.{sd}', (f, s * l, u), (f2, s * l2, u2), p); p = f'{n}.{sd}'
arm.edit_bones['root'].use_deform = False; bpy.ops.object.mode_set(mode='OBJECT')

bm = bmesh.new(); k = 1.10 if COCK else 1.
loft(bm, [(P(f, 0, u), X, Z, w, hu, hd) for f, u, w, hu, hd in curve([(-.47, .99, .03, .05, .05), (-.42, .97, .10, .10, .12), (-.30, .92, .19, .16, .20), (-.12, .87, .245, .19, .25), (.06, .86, .245, .20, .26), (.20, .89, .205, .20, .25), (.31, .93, .135, .16, .19), (.37, .97, .05, .06, .08)], 3)])
loft(bm, [(P(f, 0, u), Vector((1, 0, 0)), Vector((0, -1, .35)).normalized() , w, a, b) for f, u, w, a, b in curve([(.20, .92, .16, .14, .16), (.29, 1.05, .125, .11, .13), (.345, 1.18, .090, .085, .095), (.375, 1.31, .070, .072, .072), (.40, 1.42, .060, .062, .060), (.41, 1.47, .035, .035, .035)], 3)])
ball(bm, P(.445, 0, 1.475), (.085, .062, .068)); tube(bm, [P(.47, 0, 1.475), P(.525, 0, 1.468), P(.575, 0, 1.452), P(.60, 0, 1.430)], [(.030, .030), (.026, .022), (.017, .013), (.005, .004)], 10)
for s in (1, -1):
    ball(bm, P(-.08, s * .205, .90), (.27, .065, .150)); ball(bm, P(.015, s * .125, .70), (.13, .080, .17)); tube(bm, [P(-.02, s * .13, .76), P(.06, s * .125, .60), P(.10, s * .12, .50)], [(.11, .085), (.070, .058), (.035, .032)], 12)
if COCK: q = [[(-.36, .98, .09, .07), (-.50, 1.18, .10, .05), (-.64, 1.36, .10, .035), (-.80, 1.40, .08, .028), (-.93, 1.28, .055, .02), (-.98, 1.12, .02, .01)], [(-.36, .94, .08, .06), (-.52, 1.06, .09, .05), (-.68, 1.14, .08, .035), (-.82, 1.08, .05, .02), (-.88, .97, .015, .01)]]
else: q = [[(-.36, .97, .13, .075), (-.47, 1.08, .15, .060), (-.58, 1.20, .15, .045), (-.68, 1.31, .11, .030), (-.72, 1.36, .03, .015)]]
for t in q: tube(bm, [P(f, 0, u) for f, u, _, _ in t], [(a, b) for *_, a, b in t], 14)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new(KIND + 'Body'); bm.to_mesh(me); bm.free(); body = bpy.data.objects.new(KIND + 'Body', me); scene.collection.objects.link(body); mod(body, 'REMESH', mode='VOXEL', voxel_size=.013); mod(body, 'SMOOTH', factor=.5, iterations=6)
body.data.calc_loop_triangles(); mod(body, 'DECIMATE', ratio=1700 / len(body.data.loop_triangles))
co = np.array([v.co[:] for v in body.data.vertices]); names = [b.name for b in arm.bones if b.use_deform and not b.name.startswith(('shank', 'toes'))]; R_ = dict(body=.24, tail=.08, neck1=.11, neck2=.07, head=.07, thigh=.08, shin=.045); w = []
for n in names:
    b = arm.bones[n]; a, d = np.array(b.head_local), np.array(b.tail_local - b.head_local); t = np.clip((co - a) @ d / (d @ d), 0, 1); dist = np.linalg.norm(co - a - t[:, None] * d, axis=1); x = 1 / (np.maximum(dist - R_[n.split('.')[0]], 0) + .03) ** 3
    if '.' in n: x = x * (co[:, 0] * (1 if n[-1] == 'L' else -1) > 0) * T.step(.86, .72, co[:, 2])
    w.append(x)
w = np.array(w); w /= w.sum(0); w[w < .04] = 0; w /= w.sum(0)
for n, x in zip(names, w):
    g = body.vertex_groups.new(name=n)
    for i in np.nonzero(x)[0]: g.add([int(i)], float(x[i]), 'REPLACE')
new = []; body.data.attributes.new('part', 'INT', 'FACE')
def add(name, bm, pid, bn):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m_ = bpy.data.meshes.new(name); bm.to_mesh(m_); bm.free(); o = bpy.data.objects.new(name, m_); scene.collection.objects.link(o); o.vertex_groups.new(name=bn).add(range(len(m_.vertices)), 1, 'REPLACE'); m_.attributes.new('part', 'INT', 'FACE').data.foreach_set('value', [pid] * len(m_.polygons)); new.append(o)
for sd, s in (('L', 1), ('R', -1)):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=.019); bmesh.ops.translate(bm, verts=bm.verts, vec=P(.468, s * .049, 1.490)); add('Eye', bm, 1, 'head')
    bm = bmesh.new(); tube(bm, [P(.10, s * .12, .53), P(.03, s * .1175, .41), P(-.07, s * .115, .285)], [(.026, .024), (.018, .018), (.021, .021)], 7); add('Shin', bm, 2, f'shin.{sd}')
    bm = bmesh.new(); tube(bm, [P(-.08, s * .115, .295), P(-.055, s * .1125, .16), P(-.03, s * .11, .035)], [(.021, .021), (.0165, .0165), (.021, .021)], 7); add('Shank', bm, 2, f'shank.{sd}')
    for a, L_ in ((0, .20), (26, .17), (-26, .17), (180, .09)):
        d = Matrix.Rotation(rad(a), 3, 'Z') @ P(1, 0, 0); c = P(-.03, s * .11, .028); bm = bmesh.new(); tube(bm, [c, c + d * L_ * .6 + Vector((0, 0, -.006)), c + d * L_ + Vector((0, 0, -.018))], [(.018, .016), (.012, .012), (.003, .003)], 6); add('Toe', bm, 2, f'toes.{sd}')
    bm = bmesh.new(); z = 1.6 if COCK else 1.; tube(bm, [P(.50, s * .024, 1.43), P(.497, s * .029, 1.43 - .03 * z), P(.485, s * .030, 1.43 - .065 * z)], [(.016, .008), (.022 * z ** .5, .010), (.006, .005)], 7); add('Wattle', bm, 3, 'head')
bm = bmesh.new(); z = 1.9 if COCK else 1.; top = [(.385, 1.515, .0), (.40, 1.535, .05), (.425, 1.53, .018), (.445, 1.54, .062), (.468, 1.53, .02), (.488, 1.532, .055), (.505, 1.518, .015), (.53, 1.50, .032), (.545, 1.485, .0)]; r1 = [[bm.verts.new(P(f, s * .012, u - .03)) for f, u, _ in top] for s in (1, -1)]; r2 = [bm.verts.new(P(f - h_ * .35 * z, 0, u + h_ * z)) for f, u, h_ in top]
for i in range(len(top) - 1): bm.faces.new((r1[0][i], r1[0][i + 1], r2[i + 1], r2[i])); bm.faces.new((r1[1][i + 1], r1[1][i], r2[i], r2[i + 1]))
add('Comb', bm, 3, 'head')
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in new + [body]]; bpy.context.view_layer.objects.active = body; bpy.ops.object.join()
for p in body.data.polygons: p.use_smooth = True
bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)

T.unwrap(body); me = body.data; me.calc_loop_triangles(); tri = np.array([t.vertices[:] for t in me.loop_triangles]); lp = np.array([t.loops[:] for t in me.loop_triangles]); uv = np.array([l.uv[:] for l in me.uv_layers[0].data])[lp]; pid = np.array([me.attributes['part'].data[t.polygon_index].value for t in me.loop_triangles]); co = np.array([v.co[:] for v in me.vertices]); no = np.array([v.normal[:] for v in me.vertices])
tid, bc = T.raster(uv, tri); m = tid >= 0; q = tid[m]; w = bc[m][..., None]; p = (co[tri[q]] * w).sum(1).astype(np.float32); n = (no[tri[q]] * w).sum(1); part = pid[q]; f, l, u = -p[:, 1], np.abs(p[:, 0]), p[:, 2]; st = T.step; C = lambda *c: np.array(c, np.float32); mix = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[:, None]; nz = lambda k: T.noise(p, k); full = lambda c: np.repeat(c[None], len(p), 0)
row = np.floor(f * 17); scale = np.abs(((f * 17) % 1) - .5) * 2; feather = .72 + .28 * scale + .22 * (T.noise(np.stack([row * .31, l * 9, u * 9], 1).astype(np.float32), 1.6) - .5)                      # rows of feathers along the body
brown, gold, dark, red, green, black = C(.120, .055, .022), C(.36, .17, .045), C(.028, .018, .012), C(.20, .040, .012), C(.010, .030, .022), C(.012, .010, .009)
if COCK:
    col = full(red) * (.8 + .4 * nz(5))[:, None]; col = mix(col, black, st(.90, .80, u) * (f > -.36)); col = mix(col, C(.42, .17, .025), st(1.00, 1.12, u) * (f > .12)); col = mix(col, C(.36, .12, .02), st(-.18, -.30, f) * st(.98, 1.06, u + .1 * (l > .05)) * (f > -.40) * .8); col = mix(col, green, st(-.38, -.44, f)); wing = (l > .19) & (np.abs(f + .1) < .27); col = mix(col, green * 1.2, wing * st(.05, .02, np.abs(u - .90)) * .9)
else: col = full(brown) * (.75 + .5 * nz(6))[:, None]; col = mix(col, gold, st(.98, 1.18, u) * (f > .12) * .75); col = mix(col, gold * .7, st(.86, .70, u) * .6); col = mix(col, dark, st(-.42, -.62, f) * .85); col = mix(col, dark, (nz(26) > .60) * .45)
col *= np.where(part == 0, feather * (.8 + .4 * nz(70)), 1)[:, None]; skin = C(.42, .035, .022); near = np.hypot(f - .47, u - 1.475); col = mix(col, skin, (part == 0) * st(.066, .050, near) * (l > .02)); col = mix(col, C(.30, .20, .085), (part == 0) * st(.525, .545, f) * (u > 1.38)); col[part == 1] = (.05, .018, .004); pu = (part == 1) & (np.hypot(f - .470, u - 1.490) < .0105); col[pu] = .004; col[part == 2] = C(.30, .20, .07); col[part == 3] = skin
col[part == 2] *= (.7 + .5 * nz(60))[part == 2][:, None]; col *= (.78 + .22 * np.clip(n[:, 2] * .5 + .75, 0, 1))[:, None]; lin = np.clip(col, 0, 1); srgb = np.where(lin < .0031308, lin * 12.92, 1.055 * lin ** (1 / 2.4) - .055); img = np.zeros((SIZE, SIZE, 4), np.float32); img[m, :3] = srgb; img[m, 3] = np.where(COCK & (part == 0) & (f < -.38), .5, np.choose(part, (.22, .92, .3, .35))); img = T.grow(img, m, 6)
im = bpy.data.images.new(low_, SIZE, SIZE, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'; im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(img.ravel()); im.filepath_raw = os.path.join(OUT, low_ + '_albedo.png'); im.file_format = 'PNG'; im.save()
body.modifiers.new('rig', 'ARMATURE').object = rig; low = body.copy(); low.data = body.data.copy(); low.name = KIND + 'Low'; scene.collection.objects.link(low); low.modifiers.clear(); mod(low, 'DECIMATE', ratio=.40); low.modifiers.new('rig', 'ARMATURE').object = rig

rest = {b.name: b.matrix_local.copy() for b in arm.bones}; par = {b.name: b.parent.name if b.parent else None for b in arm.bones}; order = [b.name for b in arm.bones]; ACT = {}
for pb in rig.pose.bones: pb.rotation_mode = 'QUATERNION'
L1, L2, L3 = ((P(*LEG[i + 1][1:]) - P(*LEG[i][1:])).length for i in range(3))
def clip(name, frames, fn, loop=True):
    act = bpy.data.actions.new(name); act.use_fake_user = True; rig.animation_data_create().action = act; prev = {}
    for fr in range(frames + 1):
        t = (fr % frames) / frames if loop else fr / frames; S = fn(t); pose = {}
        def base(n): p_ = par[n]; return (pose[p_] @ rest[p_].inverted() if p_ else Matrix()) @ rest[n]
        def local(n, yaw=0, pitch=0, roll=0, move=Vector()): m_ = base(n); R = Matrix.Rotation(rad(yaw), 4, 'Z') @ Matrix.Rotation(rad(pitch), 4, 'X') @ Matrix.Rotation(rad(roll), 4, 'Y'); o = m_.translation + move; m_ = R @ m_; m_.translation = o; pose[n] = m_
        def aim(n, a, b): m_ = base(n); m_ = m_.to_3x3().col[1].rotation_difference(b - a).to_matrix().to_4x4() @ m_; m_.translation = a; pose[n] = m_
        local('root', move=P(S.get('f', 0), S.get('l', 0), S.get('u', 0)))
        for n in ('body', 'tail', 'neck1', 'neck2', 'head'): local(n, *S.get(n, (0, 0, 0)))
        for sd, s in (('L', 1), ('R', -1)):
            ff, lift, back = S['feet'][sd]; foot = P(LEG[3][1] + ff, s * LEG[3][2], LEG[3][3] + lift); hock = foot + (Matrix.Rotation(rad(-back), 3, 'X') @ (P(*LEG[2][1:]) - P(*LEG[3][1:]))); hock.x = foot.x; cm = pose['body'] @ rest['body'].inverted(); hip = cm @ P(LEG[0][1], s * LEG[0][2], LEG[0][3]); d = hock - hip; dist = min(d.length, (L1 + L2) * .995); nn = d.normalized(); x = (L1 * L1 - L2 * L2 + dist * dist) / (2 * dist); hh = math.sqrt(max(0, L1 * L1 - x * x)); q_ = Vector((0, nn.z, -nn.y)); q_ = q_ if q_.y < 0 else -q_; kn = hip + nn * x + q_ * hh; an = hip + nn * dist
            aim('thigh.' + sd, hip, kn); aim('shin.' + sd, kn, an); aim('shank.' + sd, an, an + (foot - hock)); ft = an + (foot - hock); aim('toes.' + sd, ft, ft + Matrix.Rotation(rad(S.get('toe', {}).get(sd, 0)), 3, 'X') @ P(LEG[4][1] - LEG[3][1], 0, LEG[4][3] - LEG[3][3]))
        if 'after' in S: pose = {n: S['after'] @ m_ for n, m_ in pose.items()}
        for n in order:
            p_ = par[n]; r = rest[p_].inverted() @ rest[n] if p_ else rest[n]; m_ = r.inverted() @ ((pose[p_].inverted() @ pose[n]) if p_ else pose[n]); pb = rig.pose.bones[n]; pb.matrix_basis = m_; kq = pb.rotation_quaternion.copy()
            if n in prev and kq.dot(prev[n]) < 0: kq.negate(); pb.rotation_quaternion = kq
            prev[n] = kq; pb.keyframe_insert('rotation_quaternion', frame=fr)
            if n == 'root': pb.keyframe_insert('location', frame=fr)
    ACT[name] = act
F0 = dict(L=(.02, 0, 0), R=(-.02, 0, 0)); snap = lambda t, a: smooth((t - a) / .012)
def stand(t):                                                                                                  # a bird looks in jerks, not in curves
    y = 0; [y := y + d * snap(t, a) for a, d in ((.06, 28), (.15, -50), (.27, 40), (.38, -22), (.50, -26), (.61, 45), (.74, -30), (.88, 15))]; tilt = 12 * (snap(t, .27) - snap(t, .38)) - 10 * (snap(t, .61) - snap(t, .74)); return dict(u=.004 * s_(t, 4), neck1=(y * .2, 0, 0), neck2=(y * .3, 0, 0), head=(y * .5, 0, tilt), feet=F0, tail=(0, 2 * s_(t, 2), 0))
def peck(t):
    k = sum(pulse(t, a, .022) for a in (.18, .27, .36, .62, .70)); d = smooth(t / .10) * (1 - smooth((t - .46) / .06)) + smooth((t - .54) / .06) * (1 - smooth((t - .82) / .10)); return dict(u=-.05 * d, body=(0, 24 * d, 0), tail=(0, -10 * d, 0), neck1=(8 * s_(t), 62 * d + 12 * k, 0), neck2=(0, 34 * d + 6 * k, 0), head=(0, -30 * d + 6 * k, 0), feet=F0)
def going(v, n, stance, up, lean):
    half = v * n / FPS * stance / 2
    def fn(t):
        feet, toe = {}, {}
        for sd, ph in (('L', 0), ('R', .5)):
            q_ = (t - ph) % 1
            if q_ < stance: a = q_ / stance; feet[sd] = (half - 2 * half * a, 0, 18 * (1 - 2 * a) * -1); toe[sd] = 0
            else: a = (q_ - stance) / (1 - stance); g = a - math.sin(2 * math.pi * a) / (2 * math.pi) * .5; feet[sd] = (-half + 2 * half * g, up * math.sin(math.pi * a), 18 * (1 - 2 * a) + 22 * math.sin(math.pi * a)); toe[sd] = 60 * math.sin(math.pi * a)
        bob = ((2 * t) % 1); thrust = smooth(bob / .30) - bob                                                    # the head stays, then darts forward
        return dict(u=-.03 + .012 * s_(t, 2, .1), body=(4 * s_(t), lean, 4 * s_(t)), neck1=(-3 * s_(t), 6 + 26 * thrust, 0), neck2=(0, -4 - 10 * thrust, 0), head=(0, -lean - 2 - 14 * thrust, 0), tail=(5 * s_(t), 3 * s_(t, 2), 0), feet=feet, toe=toe)
    return fn
def fall(t):
    r, e = smooth(t / .55), smooth((t - .3) / .5); flap = math.exp(-4 * t) * math.sin(t * 40) * 9; return dict(u=-.12 * (1 - e) * r, neck1=(20 * e, 30 * e, 0), neck2=(24 * e, 20 * e, 0), head=(10 * e, 6 * e, 0), body=(flap, 0, 0), tail=(0, 14 * e, 0), feet=dict(L=(-.05 * e, .10 * e, 20 * e), R=(-.12 * e, .06 * e, 24 * e)), toe=dict(L=50 * e, R=55 * e), after=Matrix.Translation((0, 0, .88 * (1 - r) + .235 * r)) @ Matrix.Rotation(rad(88 * r), 4, 'Y') @ Matrix.Translation((0, 0, -.88)))
clip('Stand', 240, stand); clip('Eat', 120, peck); clip('Walk', 20, going(1.2, 20, .62, .10, 0)); clip('Run', 11, going(6., 11, .30, .16, 14)); clip('Fall', 26, fall, False)
print('REPORT', json.dumps(dict(triangles=sum(len(p.vertices) - 2 for p in body.data.polygons), low=sum(len(p.vertices) - 2 for p in low.data.polygons), unweighted=sum(1 for v in body.data.vertices if not v.groups))))

if 'stills' in ARGS:
    low.hide_render = True; m_ = bpy.data.materials.new('M'); m_.use_nodes = True; nd, lk = m_.node_tree.nodes, m_.node_tree.links; t = nd.new('ShaderNodeTexImage'); t.image = im; lk.new(t.outputs[0], nd['Principled BSDF'].inputs['Base Color']); im.colorspace_settings.name = 'sRGB'; body.data.materials.clear(); body.data.materials.append(m_)
    bpy.ops.mesh.primitive_plane_add(size=40); g = bpy.data.materials.new('G'); g.use_nodes = True; g.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.12, .105, .065, 1); bpy.context.object.data.materials.append(g)
    wd = bpy.data.worlds.new('W'); scene.world = wd; wd.use_nodes = True; wd.node_tree.nodes['Background'].inputs[0].default_value = (.42, .50, .56, 1); wd.node_tree.nodes['Background'].inputs[1].default_value = .75; sun = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN')); sun.data.energy = 3.5; sun.rotation_euler = (-Vector((.75, -.55, .75))).to_track_quat('-Z', 'Y').to_euler(); scene.collection.objects.link(sun); cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); scene.collection.objects.link(cam); scene.camera = cam; scene.render.engine = 'BLENDER_EEVEE_NEXT'; scene.eevee.taa_render_samples = 6; scene.view_settings.look = 'AgX - Medium High Contrast'; scene.view_settings.exposure = .4
    i = 0
    for k_, fr in (('Stand', 0), ('Stand', 50), ('Eat', 32), ('Walk', 0), ('Walk', 6), ('Run', 3), ('Fall', 8), ('Fall', 26)):
        rig.animation_data.action = ACT[k_]; scene.frame_set(fr); a, b = (Vector((5, -1.6, 1.8)), Vector((0, 0, .85))) if i != 1 else (Vector((2.2, -3.6, 1.8)), Vector((0, 0, .95))); cam.location = a; cam.rotation_euler = (b - a).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 70; scene.render.resolution_x, scene.render.resolution_y = 400, 360; scene.render.filepath = os.path.join(OUT, f'{low_}_{i}.png'); bpy.ops.render.render(write_still=True); i += 1
if 'export' in ARGS:
    ART = os.path.abspath(os.path.join(HERE, '..', 'Assets', '_Project', 'Art', 'Animals', KIND)); os.makedirs(ART, exist_ok=True); low.hide_render = False
    for o in (body, low): o.data.materials.clear(); o.data.materials.append(bpy.data.materials.get('HenSkin') or bpy.data.materials.new('HenSkin'))
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in (body, low, rig)]; bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=os.path.join(ART, KIND + '.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False, bake_anim=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_simplify_factor=0, mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y'); shutil.copy(os.path.join(OUT, low_ + '_albedo.png'), ART); print('EXPORTED', os.listdir(ART))
