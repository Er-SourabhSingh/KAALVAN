"""Village people and the Tahsildar: MakeHuman bodies (MPFB, CC0 output), clothes made here with the tools of corbett.py.

Run:  blender -b --factory-startup -P people.py -- <output folder> <MakeHuman system assets folder> <name> [stills [views]]
Writes <name>_high.blend, ready for corbett_bake.py. Labels: caps, bodice and skirt V, everything else R (HISTORICAL_RESEARCH.md section 4).
"""
import os, sys
sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh, math
import numpy as np
from mathutils import Vector, Matrix
import corbett as C
from corbett import coords, put, normals, weights, part, cut, smooth, hem, drape, bvh, mesh, lathe, rigid, copy_weights, clear
NAME = C.ARGS[0]; TALL = 1.80                                                        # the heights below are written for a body of 1.80 m

# age: 0.5 is 25 years, 1 is 90. Colours are linear.
WHITE, CREAM, GREY, BROWN, BLACK = (.42, .39, .33), (.36, .30, .20), (.17, .165, .16), (.115, .070, .042), (.022, .021, .024)
P = dict(
    Tahsildar=dict(sex=1, age=.66, weight=.62, muscle=.45, height=.42, seed=3, skin='middleage_asian_male/', tint=(.78, .62, .52), hair='short02', grey=.25, moustache=1, top='LongCoat', legs='Trousers', head='Cap', shoes=1, colours=dict(LongCoat=(.036, .040, .055), Trousers=WHITE, Cap=BLACK, Shoes=(.018, .016, .015))),
    Ganga=dict(sex=1, age=.56, weight=.36, muscle=.60, height=.33, seed=11, skin='young_asian_male/', tint=(.60, .45, .36), hair='short02', moustache=1, top='Shirt', legs='Loincloth', head='Cap', colours=dict(Shirt=CREAM, Loincloth=WHITE, Cap=GREY)),
    Bir=dict(sex=1, age=.86, weight=.34, muscle=.40, height=.30, seed=23, skin='old_asian_male/', tint=(.56, .60, .66), hair='short02', grey=1, moustache=1, top='Shirt', legs='Trousers', head='Turban', vest=1, colours=dict(Shirt=WHITE, Trousers=CREAM, Turban=(.30, .27, .22), Vest=BROWN)),
    Mohan=dict(sex=1, age=.50, weight=.40, muscle=.62, height=.40, seed=37, skin='young_asian_male/', tint=(.60, .45, .36), hair='short01', top='Shirt', legs='Trousers', head='Cap', vest=1, colours=dict(Shirt=GREY, Trousers=CREAM, Cap=BROWN, Vest=(.055, .060, .050))),
    Basanti=dict(sex=0, age=.55, weight=.42, muscle=.50, height=.34, seed=41, skin='young_asian_female/', tint=(.54, .40, .31), hair='short02', scalp=1, top='Bodice', legs='Skirt', veil=1, colours=dict(Bodice=(.040, .052, .10), Skirt=(.21, .035, .028), Veil=(.30, .19, .06))),
    Hira=dict(sex=0, age=.82, weight=.46, muscle=.42, height=.26, seed=53, skin='old_asian_female/', tint=(.60, .52, .47), hair='short02', scalp=1, grey=.8, top='Bodice', legs='Skirt', veil=1, colours=dict(Bodice=BROWN, Skirt=(.050, .046, .075), Veil=(.28, .26, .22))),
    Kishan=dict(sex=1, age=.63, weight=.30, muscle=.58, height=.44, seed=67, skin='middleage_asian_male/', tint=(.66, .52, .43), hair='short02', grey=.1, moustache=1, top='Shirt', legs='Loincloth', head='Turban', colours=dict(Shirt=GREY, Loincloth=CREAM, Turban=(.16, .035, .026))),
    Parvati=dict(sex=0, age=.49, weight=.36, muscle=.52, height=.38, seed=71, skin='young_asian_female/', tint=(.58, .43, .33), hair='short02', scalp=1, top='Bodice', legs='Skirt', veil=1, colours=dict(Bodice=(.13, .030, .036), Skirt=(.036, .062, .058), Veil=(.30, .16, .045))))
W = P[NAME]
C.COL.update(W['colours'])

def body():
    import random
    r = random.Random(W['seed']); face = {}
    for part_, pairs in {'nose': ('nose-scale-vert', 'nose-hump', 'nose-width1', 'nose-width2'), 'chin': ('chin-width', 'chin-prominent', 'chin-height'), 'forehead': ('forehead-scale-vert',), 'head': ('head-fat', 'head-scale-vert', 'head-scale-horiz'), 'mouth': ('mouth-upperlip-volume', 'mouth-lowerlip-volume', 'mouth-scale-horiz')}.items():
        for p in pairs: v = r.uniform(-.55, .55); face[f'{part_}/{p}-{"incr" if v > 0 else "decr"}'] = abs(v)
    for p in ('cheek-bones', 'cheek-volume'):
        v = r.uniform(-.5, .5)
        for s in 'lr': face[f'cheek/{s}-{p}-{"incr" if v > 0 else "decr"}'] = abs(v)
    face['head/head-' + r.choice(('oval', 'round', 'rectangular', 'invertedtriangular'))] = .35
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.preferences.addon_enable(module='bl_ext.user_default.mpfb'); HS, TS = C.mpfb('HumanService'), C.mpfb('TargetService')
    d = TS.get_default_macro_info_dict(); d.update(gender=float(W['sex']), age=W['age'], muscle=W['muscle'], weight=W['weight'], height=W['height'], proportions=.5, race=dict(asian=.40, caucasian=.50, african=.10)); o = HS.create_human(macro_detail_dict=d)
    for k, w in face.items():
        p = TS.target_full_path(k.split('/')[1])
        if p: TS.load_target(o, p, weight=w)
        else: print('MISSING TARGET', k)
    rig = HS.add_builtin_rig(o, 'game_engine'); TS.bake_targets(o); C.ASSET = {}
    for k, f in dict(Eyes='eyes/low-poly/low-poly', Brows='eyebrows/eyebrow012/eyebrow012' if W['sex'] else 'eyebrows/eyebrow001/eyebrow001', Lashes='eyelashes/eyelashes01/eyelashes01', Hair=f'hair/{W["hair"]}/{W["hair"]}').items():
        a = HS.add_mhclo_asset(os.path.join(C.SYS, f + '.mhclo'), o, asset_type=k, subdiv_levels=0, material_type='NONE', set_up_rigging=False); a.name = k; w = a.matrix_world.copy(); a.parent = None; a.data.transform(w); a.matrix_world = Matrix(); a.modifiers.clear(); a.data.materials.clear(); a.vertex_groups.clear(); rigid(a, 'head'); C.ASSET[k] = a
    o.name, rig.name = 'Body', NAME; [o.modifiers.remove(m) for m in list(o.modifiers)]; return o, rig

def score(o, *planes):
    """New edges along planes (point, direction), so that a later cut is a clean line."""
    bm = bmesh.new(); bm.from_mesh(o.data)
    for p, n in planes: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=p, plane_no=n)
    bm.to_mesh(o.data); bm.free()

def even(o, times=6):
    """Rounds the open edge of a cloth."""
    bm = bmesh.new(); bm.from_mesh(o.data)
    for _ in range(times):
        new = {}
        for v in bm.verts:
            n = [e.other_vert(v).co for e in v.link_edges if e.is_boundary]
            if len(n) == 2: new[v] = v.co * .5 + (n[0] + n[1]) * .25
        for v, p in new.items(): v.co = p
    bm.to_mesh(o.data); bm.free()

def hang(o, top, low, share=.62, knee=None):
    """Cloth below the hips follows both thighs softly; no hard border between the legs."""
    for v in o.data.vertices:
        k = min(max((top - v.co.z) / (top - low), 0), 1) * share
        if k <= 0: continue
        u = min(max(v.co.x / .34 + .5, 0), 1); u = u * u * (3 - 2 * u); [g.remove([v.index]) for g in o.vertex_groups]
        c = min(max((knee + .10 - v.co.z) / .20, 0), 1) if knee else 0                 # a long skirt follows the shins below the knee, so it does not sink when she squats
        for n, w in (('pelvis', 1 - k), ('thigh_l', k * u * (1 - c)), ('thigh_r', k * (1 - u) * (1 - c)), ('calf_l', k * u * c), ('calf_r', k * (1 - u) * c)): (o.vertex_groups.get(n) or o.vertex_groups.new(name=n)).add([v.index], w, 'REPLACE')

def outside(o, inner, gap, z):
    """Pushes o out until it lies at least gap outside the inner cloth, below z."""
    t = bvh(inner); a = coords(o); my = a[:, 1].mean()
    for i in np.where(a[:, 2] < z)[0]:
        p, n, _, d = t.find_nearest(Vector(a[i]), .08)
        if not p: continue
        r = Vector((p.x, p.y - my, 0)).normalized(); s = (Vector(a[i]) - p).dot(r)
        if s < gap: a[i, :2] += np.array(r[:2]) * (gap - s)
    put(o, a)

def build():
    o, rig = body()
    c = coords(o); real = weights(o, 'body') > .5; height = c[real, 2].max(); k = height / TALL; full = part(o, 'Tights', weights(o, 'helper-tights') > .5); every = lambda q: np.ones(len(q.data.vertices), bool); print('height', round(height, 3), 'share', round(k, 3))
    collider = part(full, 'Collider', every(full)); new = lambda n: part(full, n, every(full)); parts, highs, extra = [], [], []
    male = W['top'] != 'Bodice'; neck = W.get('neck', 1.555) * k; mid = np.array([0, coords(full)[np.abs(coords(full)[:, 2] - 1.1 * k) < .03 * k][:, 1].mean()])
    # Legs first, so that the upper cloth can be laid over them.
    if W['legs'] in ('Trousers', 'Loincloth'):
        low = (.085 if W['legs'] == 'Trousers' else .40) * k; leg = new(W['legs']); cut(leg, 1.0 * k, False); cut(leg, low); smooth(leg, 5); a = coords(leg); n = normals(leg); t = np.clip((.86 * k - a[:, 2]) / (.46 * k), 0, 1); n[:, 2] *= .2
        wide = .030 if W['legs'] == 'Loincloth' else .024 - .012 * np.clip((.35 * k - a[:, 2]) / (.25 * k), 0, 1); b = a + n * (.005 + wide * t ** 1.2)[:, None]; q = a[:, 2] < .80 * k; b[q, 0] = np.sign(a[q, 0]) * np.maximum(np.abs(b[q, 0]), .006); put(leg, b)
        h = drape(leg, collider, lambda v: 1. if v.z > .93 * k else 0., .045, 22, 1); parts.append(leg); highs.append(h)
        for q in (leg, h): hang(q, .92 * k, .70 * k, .0)
    else:                                                                            # a loose skirt in many folds, from the waist to the ankle
        ring = coords(full); ring = ring[(np.abs(ring[:, 2] - 1.04 * k) < .02) & (np.abs(ring[:, 0]) < .22)]; rx, ry = np.abs(ring[:, 0]).max() + .020, (ring[:, 1].max() - ring[:, 1].min()) / 2 + .020; hips = coords(full); hips = hips[(np.abs(hips[:, 2] - .90 * k) < .06) & (np.abs(hips[:, 0]) < .3)]; hx, hy = np.abs(hips[:, 0]).max() + .02, (hips[:, 1].max() - hips[:, 1].min()) / 2 + .02; hc = (hips[:, 1].max() + hips[:, 1].min()) / 2
        rng = np.random.default_rng(W['seed']); seg = 120; rows = 11; V, F = [], []; ph = np.cumsum(rng.uniform(.6, 1.4, seg)); ph = ph / ph[-1] * 2 * math.pi * 19
        for j in range(rows):
            t = j / (rows - 1); z = (1.045 - .985 * t) * k; e = min(t / .17, 1); e = e * e * (3 - 2 * e); r1, r2 = rx + (hx - rx) * e + .155 * max(t - .17, 0), ry + (hy - ry) * e + .185 * max(t - .17, 0); f = .003 + .020 * min(t * 1.6, 1)
            for i in range(seg): q = 2 * math.pi * i / seg; w = 1 + f / .22 * math.sin(ph[i] + .7 * math.sin(t * 2 + i)); V.append((r1 * math.sin(q) * w, mid[1] * (1 - e) + hc * e - r2 * math.cos(q) * w, z + (.006 * math.sin(3 * q + W['seed']) if j == rows - 1 else 0)))
        for j in range(rows - 1):
            for i in range(seg): i2 = (i + 1) % seg; F.append((j * seg + i, (j + 1) * seg + i, (j + 1) * seg + i2, j * seg + i2))
        leg = mesh('Skirt', V, F); rigid(leg, 'pelvis'); hang(leg, .93 * k, .50 * k, .96, .47 * k); parts.append(leg)
    # Upper body.
    if male:
        long_ = W['top'] == 'LongCoat'; end = (.50 if long_ else .66) * k; sh = new(W['top']); cut(sh, neck, False); cut(sh, .885 * k); hem(sh, .885 * k, end, 9 if long_ else 6, .009 if long_ else .011); smooth(sh, 4); arm = weights(sh, 'arm_'); put(sh, coords(sh) + normals(sh) * (.010 + .010 * arm)[:, None]); top = coords(sh)[:, 2].max()
        h = drape(sh, collider, lambda v: 1. if v.z > top - .055 * k else 0., .030 if long_ else .050, 24, 1)
        for q in (sh, h): hang(q, .92 * k, end)
        [clear(q, lambda v: v.z > .84 * k) for q in (parts[0], highs[0])]; [outside(q, highs[0], .012, .90 * k) for q in (sh, h)]; smooth(sh, 5, lambda v: .74 * k < v.z < 1.04 * k); smooth(h, 14, lambda v: .74 * k < v.z < 1.04 * k); parts.append(sh); highs.append(h)
    else:                                                                            # fitted, short sleeves to the elbow
        sh = new('Bodice'); cut(sh, 1.47 * k, False); cut(sh, .97 * k); smooth(sh, 1); put(sh, coords(sh) + normals(sh) * .010); el = np.array(rig.data.bones['lowerarm_l'].head_local); el2 = np.array(rig.data.bones['lowerarm_l'].tail_local); d = (el2 - el) / np.linalg.norm(el2 - el); clear(sh, lambda v: abs(v.x) > .25 * k and (np.array((abs(v.x), v.y, v.z)) - el) @ d > .03); parts.append(sh)
    if W.get('vest'):
        v_ = new('Vest'); cut(v_, 1.52 * k, False); cut(v_, .885 * k); hem(v_, .885 * k, .84 * k, 1, .004); smooth(v_, 4); side = np.abs(np.array(rig.data.bones['upperarm_l'].head_local)[0]) + .004; score(v_, ((side, 0, 0), (1, 0, 0)), ((-side, 0, 0), (1, 0, 0))); clear(v_, lambda v: abs(v.x) > side + .0005); t = bvh(highs[-1]); a = coords(v_); n = normals(v_)
        for gap in (.013, .013, .013):                                               # smooth, then outside the shirt again
            for i in range(len(a)): p, m, _, d_ = t.find_nearest(Vector(a[i])); s = (Vector(a[i]) - p).dot(Vector(n[i])); a[i] += n[i] * max(gap - s, 0)
            put(v_, a)
            if gap: smooth(v_, 1); a = coords(v_); n = normals(v_)
        for i in range(len(a)): p, m, _, d_ = t.find_nearest(Vector(a[i])); s = (Vector(a[i]) - p).dot(Vector(n[i])); a[i] += n[i] * max(.011 - s, 0)
        put(v_, a); vz = 1.20 * k; score(v_, *[q for s in (1, -1) for q in (((s * .018, 0, 0), (1, 0, 0)), ((s * .018, 0, vz), (1, 0, -s * .30)))]); clear(v_, lambda v: v.y < mid[1] and abs(v.x) < .0175 + max(0, v.z - vz) * .30); even(v_, 3); parts.append(v_)
    # Collar band and buttons.
    if male:
        t = bvh(highs[-1]); bm = bmesh.new(); bm.from_mesh(sh.data); ring = np.array([v.co[:] for v in bm.verts if v.is_boundary and v.co.z > 1.3 * k and abs(v.co.x) < .12]); bm.free(); m = ring.mean(0); an = np.arctan2(ring[:, 0], -(ring[:, 1] - m[1])); od = np.argsort(an); seg = 36; th = np.linspace(-math.pi, math.pi, seg, False); rr = np.interp(th, an[od], np.hypot(ring[od, 0], ring[od, 1] - m[1]), period=2 * math.pi); zz = np.interp(th, an[od], ring[od, 2], period=2 * math.pi); V, F = [], []
        skn = bvh(o, real); reach = np.array([(skn.ray_cast(Vector((math.sin(q) * .4, m[1] - math.cos(q) * .4, z + .012)), Vector((-math.sin(q), math.cos(q), 0)))[3] or .3) for q, z in zip(th, zz)]); rr = np.minimum(rr, .4 - reach + .016); rr = (np.roll(rr, 1) + 2 * rr + np.roll(rr, -1)) / 4
        up = .034 if W['top'] == 'LongCoat' else .016
        for dr, dz in ((.020, -.030), (.006, -.004), (.001, up), (-.004, up), (-.006, -.01)): V += [(math.sin(q) * (r + dr), m[1] - math.cos(q) * (r + dr), z + dz) for q, r, z in zip(th, rr, zz)]
        for j in range(4):
            for i in range(seg): i2 = (i + 1) % seg; F.append((j * seg + i, j * seg + i2, (j + 1) * seg + i2, (j + 1) * seg + i))
        co = mesh('Collar', V, F); extra.append((co, None))
        for z in ((1.40, 1.31, 1.22, 1.13, 1.04, .95) if W['top'] == 'LongCoat' else (1.40, 1.33, 1.26)):
            hit = t.ray_cast(Vector((0, -.6, z * k)), Vector((0, 1, 0)))[0]
            if hit: bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=.006, depth=.005, location=hit + Vector((0, -.004, 0)), rotation=(math.pi / 2, 0, 0)); b = bpy.context.object; b.name = 'Button'; bpy.ops.object.transform_apply(); extra.append((b, None))
    if W.get('shoes'):
        sho = new('Shoes'); cut(sho, .10 * k, False); smooth(sho, 1); a = coords(sho); n = normals(sho); a += n * (.004 + .005 * np.clip((.10 * k - a[:, 2]) / .05, 0, 1))[:, None]; a[:, 2] = np.maximum(a[:, 2], .001); put(sho, a); parts.append(sho)
    # Head.
    hd = c[real & (weights(o, 'head') > .8)]; ztop = hd[:, 2].max(); zb = ztop - (.066 if W.get('head') == 'Cap' else .080); at = hd[(np.abs(hd[:, 2] - zb) < .012) & (np.abs(hd[:, 0]) < .09)]; cy = (at[:, 1].min() + at[:, 1].max()) / 2; rx, ry = np.abs(at[:, 0]).max() + .007, (at[:, 1].max() - at[:, 1].min()) / 2 + .008; tilt = lambda q: .010 * math.cos(q); ctr = (0, cy, zb)
    if W.get('head') == 'Cap':
        V, F = lathe([((0, cy, zb - .001), rx - .002, ry - .002, tilt), ((0, cy, zb), rx + .003, ry + .003, tilt), ((0, cy, zb + .040), rx + .002, ry + .002, tilt), ((0, cy, zb + .070), rx - .003, ry - .003, tilt), ((0, cy, zb + .079), rx - .014, ry - .014, tilt), ((0, cy, zb + .081), .02, .026, tilt)], 32); F.append(tuple(range(len(V) - 32, len(V)))); extra.append((mesh('Cap', V, F), 'head'))
    elif W.get('head') == 'Turban':
        seg, rows = 56, 15; V, F = [], []
        for j in range(rows):
            t = j / (rows - 1); up_ = max(0, (t - .5) / .5) * math.pi / 2; bulge = math.sin(math.pi * min(t * 1.1, 1)); z = zb - .012 + .062 * min(t * 2, 1) + .046 * math.sin(up_); r0 = max(math.cos(up_), .04)
            for i in range(seg): q = 2 * math.pi * i / seg; fold = .0055 * math.sin(6 * math.pi * t * 1.6 + 1.0 * math.sin(q + .6) * 3 + q); s = 1 + (.026 * bulge + fold * (t < .85)) / .09; V.append((rx * r0 * s * math.sin(q), cy - ry * r0 * s * math.cos(q), z + tilt(q) + .010 * math.sin(q) * (1 - t)))
        for j in range(rows - 1):
            for i in range(seg): i2 = (i + 1) % seg; F.append((j * seg + i, j * seg + i2, (j + 1) * seg + i2, (j + 1) * seg + i))
        F.append(tuple(range(len(V) - seg, len(V)))); extra.append((mesh('Turban', V, F), 'head'))
    if W.get('head'): clear(C.ASSET['Hair'], lambda v: v.z > zb + .008)
    if W.get('scalp'):                                                               # oiled hair with a parting, tied into one long plait
        line = lambda v: v[2] > ztop - .046 - .125 * min(max((v[1] - (cy - ry * .80)) / (ry * 1.1), 0), 1) ** 1.25 and v[1] > cy - ry * 1.02
        hs = part(o, 'Strands', real & (weights(o, 'head') > .5) & np.array([line(v) for v in c])); a = coords(hs); n = normals(hs); a += n * (.007 + .006 * np.clip(np.abs(a[:, 0]) / .03, 0, 1) * (a[:, 2] > ztop - .05))[:, None]; put(hs, a); smooth(hs, 3); even(hs, 12); rigid(hs, 'head'); parts.append(hs); V, F = [], []; seg = 10; rows = 34; a = coords(hs); back = a[:, 1].max(); z0 = ztop - .150
        for j in range(rows):
            t = j / (rows - 1); z = z0 - .40 * k * t; r = (.017 - .009 * t) * (1 + .22 * math.sin(j * 1.9)); y = back - .012 + .050 * math.sin(min(t * 2.2, 1) * math.pi * .5)
            for i in range(seg): q = 2 * math.pi * i / seg; V.append((r * math.sin(q) + .004 * math.sin(j * .95), y - r * math.cos(q), z))
        for j in range(rows - 1):
            for i in range(seg): i2 = (i + 1) % seg; F.append((j * seg + i, (j + 1) * seg + i, (j + 1) * seg + i2, j * seg + i2))
        pl = mesh('StrandsPlait', V, F); copy_weights(pl, part(o, 'PlaitSource', real & (c[:, 1] > cy) & (c[:, 2] > 1.0 * k) & (np.abs(c[:, 0]) < .08)), ['head', 'neck', 'spine_03', 'spine_02']); bpy.data.objects.remove(bpy.data.objects['PlaitSource']); bpy.data.objects.remove(pl) if W.get('veil') else parts.append(pl); bpy.data.objects.remove(C.ASSET.pop('Hair'))
    if W.get('veil'):                                                                # one long cloth over the head; it falls by itself in the simulation
        cap = part(o, 'VeilBody', real); [cap.vertex_groups.remove(g) for g in list(cap.vertex_groups)]; hair = bpy.data.objects['Strands'].copy(); hair.data = hair.data.copy(); bpy.context.scene.collection.objects.link(hair); bpy.ops.object.select_all(action='DESELECT'); hair.select_set(True); cap.select_set(True); bpy.context.view_layer.objects.active = cap; bpy.ops.object.join(); a = coords(cap); a[a[:, 2] > 1.25 * k] += 0; put(cap, a)
        nx, ny = 44, 46; wx, y0, y1 = .43, -.075, .60; V = [(-wx + 2 * wx * i / nx, cy + y0 + (y1 - y0) * j / ny, ztop + .012 + .02 * abs(i / nx - .5)) for j in range(ny + 1) for i in range(nx + 1)]; F = [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(ny) for i in range(nx)]
        ve = mesh('Veil', V, F); s = cap.modifiers.new('col', 'COLLISION'); cap.collision.thickness_outer = .010; cap.collision.cloth_friction = 40; g = ve.vertex_groups.new(name='pin'); g.add([j * (nx + 1) + i for j in range(0, 9) for i in range(nx // 2 - 3, nx // 2 + 4)], .6, 'REPLACE'); m = ve.modifiers.new('c', 'CLOTH'); st = m.settings; st.quality = 5; st.mass = .25; st.tension_stiffness = st.compression_stiffness = 15; st.shear_stiffness = 5; st.bending_stiffness = .3; st.air_damping = 4; st.vertex_group_mass = 'pin'; st.pin_stiffness = .3; m.collision_settings.distance_min = .006; m.collision_settings.collision_quality = 4; m.collision_settings.use_self_collision = True; m.collision_settings.self_distance_min = .006; m.point_cache.frame_end = 60
        for f in range(1, 61): bpy.context.scene.frame_set(f)
        ev = ve.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); a = np.empty(len(ev.vertices) * 3); ev.vertices.foreach_get('co', a); a = a.reshape(-1, 3).copy(); ve.modifiers.clear(); ve.vertex_groups.clear(); g = a.reshape(ny + 1, nx + 1, 3)
        for _ in range(3):                                                           # the edge of a real cloth is not jagged
            g[1:-1] = (g[:-2] + 2 * g[1:-1] + g[2:]) / 4; g[:, 1:-1] = (g[:, :-2] + 2 * g[:, 1:-1] + g[:, 2:]) / 4
        tb = bvh(sh)
        for i in range(len(a)):                                                      # never through the bodice
            p, nn, _, d_ = tb.find_nearest(Vector(a[i]), .05)
            if p:
                nn = nn if nn.dot(p - Vector((0, cy, p.z))) > 0 else -nn; s_ = (Vector(a[i]) - p).dot(nn)
                if s_ < .012: a[i] += np.array(nn) * (.012 - s_)
        put(ve, a); bpy.context.scene.frame_set(1); print('veil from', a.min(0).round(2), 'to', a.max(0).round(2)); bpy.data.objects.remove(cap)
        copy_weights(ve, part(o, 'VeilSource', real & (c[:, 2] > 1.0 * k) & (np.abs(c[:, 0]) < .25)), ['head', 'neck', 'spine_03', 'spine_02', 'spine_01', 'clavicle']); bpy.data.objects.remove(bpy.data.objects['VeilSource']); parts.append(ve)
    for ob, bone in extra: rigid(ob, bone) if bone else copy_weights(ob, sh, ['spine_01', 'spine_02', 'spine_03', 'pelvis', 'thigh', 'clavicle', 'neck'])
    for ob in parts + [e[0] for e in extra]:                                         # everything faces outwards
        n = normals(ob); a = coords(ob); m = a.mean(0)
        if ob.name in ('Skirt', 'Cap', 'Turban', 'Collar') and ((a - m)[:, :2] * n[:, :2]).sum() < 0: ob.data.flip_normals()
        if ob.name == 'Veil' and n[a[:, 2] > ztop - .02][:, 2].mean() < 0: ob.data.flip_normals()
    if W.get('moustache'):
        face = bvh(o, real & (weights(o, 'head') > .5)); lips = c[weights(o, 'lips') > .5]; lz = lips[:, 2].max(); nx, nz = 12, 4; V, F, U = [], [], []
        for j in range(nz + 1):
            for i in range(nx + 1): u, v = 2 * i / nx - 1, j / nz; x = u * .036; z = lz + .0145 - .0035 * abs(u) - .013 * u * u - v * (.0150 - .004 * abs(u)); q = face.ray_cast(Vector((x, -.6, z)), Vector((0, 1, 0)))[0]; V.append((x, q.y - (.0008 + .0062 * math.sin(math.pi * (.15 + .75 * v)) * (1 - abs(u) ** 3)), z)); U.append(((u + 1) / 2, 1 - v))
        for j in range(nz):
            for i in range(nx): a_ = j * (nx + 1) + i; F.append((a_, a_ + nx + 1, a_ + nx + 2, a_ + 1))
        mo = mesh('Moustache', V, F); uv = mo.data.uv_layers.new(name='UVMap'); [setattr(uv.data[l.index], 'uv', U[l.vertex_index]) for l in mo.data.loops]; rigid(mo, 'head'); C.ASSET['Moustache'] = mo
    # Skin: only what the clothes leave open, with a small overlap.
    skin = part(o, 'Skin', real); keepb = [weights(skin, 'head') > .3, weights(skin, 'hand_', 'index', 'middle', 'ring', 'pinky', 'thumb') > .3, (weights(skin, 'foot_', 'ball_') > .5) & (not W.get('shoes'))]; keep = keepb[0] | keepb[1] | keepb[2]; a = coords(skin); n = normals(skin); trees = [(bvh(p), .45 if p.name == 'Skirt' else .10) for p in parts if p.name[:4] not in ('Veil', 'Stra')]; see = keep.copy()
    for i in np.where(~keep)[0]: see[i] = not any(t.ray_cast(Vector(a[i]) - Vector(n[i]) * .004, Vector(n[i]), r)[0] for t, r in trees)
    for _ in range(3):
        g = see.copy()
        for e in skin.data.edges:
            i, j = e.vertices
            if see[i] or see[j]: g[i] = g[j] = True
        see = g
    if not male: see &= ~((a[:, 2] < 1.32 * k) & (a[:, 2] > .30 * k) & (weights(skin, 'arm_', 'hand_', 'index', 'middle', 'ring', 'pinky', 'thumb') < .5))   # bodice and skirt cover her from chest to shin: no skin under them that could show through
    if W.get('shoes'): see &= weights(skin, 'foot_', 'ball_', 'calf') < .2
    sk = part(skin, 'Skin2', see); bpy.data.objects.remove(skin); sk.name = 'Skin'; bm = bmesh.new(); bm.from_mesh(sk.data); from_ = C.BVHTree.FromBMesh(bm); rng = np.random.default_rng(1); dirs = [Vector(q / np.linalg.norm(q)) for q in rng.normal(size=(48, 3))]; cover = zb + .02 if W.get('head') else 9
    gone = [f for f in bm.faces if f.calc_center_median().z > cover or f.calc_center_median().z > 1.42 * k and not any(q.dot(f.normal) > .05 and from_.ray_cast(f.calc_center_median() + f.normal * .0008, q, .4)[0] is None for q in dirs)]; bmesh.ops.delete(bm, geom=gone, context='FACES'); bm.to_mesh(sk.data); bm.free()
    for q in (o, collider, full): bpy.data.objects.remove(q)
    garments = parts + [e[0] for e in extra]
    for ob in [sk] + list(C.ASSET.values()) + garments + highs:
        for p in ob.data.polygons: p.use_smooth = True
        ob.parent = rig; ob.modifiers.new('rig', 'ARMATURE').object = rig
        for g in list(ob.vertex_groups):
            if g.name not in rig.data.bones: ob.vertex_groups.remove(g)
    bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
    for b in rig.data.edit_bones:
        if b.name != 'Root': b.use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')
    for ob in [sk] + list(C.ASSET.values()) + garments: print('%-11s %6d triangles' % (ob.name, sum(len(p.vertices) - 2 for p in ob.data.polygons)))
    for h in highs: bpy.data.objects[h.name.replace('_high', '')].hide_render = True
    sc = bpy.context.scene; sc['person'] = NAME; sc['share'] = float(k); sc['colours'] = {n: list(v) for n, v in {**W['colours'], 'Strands': tuple(x + (.30 - x) * W.get('grey', 0) for x in (.014, .010, .009)), 'Collar': W['colours'][W['top']] if male else (0, 0, 0), 'Button': (.12, .10, .07)}.items()}

if __name__ == '__main__':
    build(); g = W.get('grey', 0); mix = lambda a, b: tuple(x + (y - x) * g for x, y in zip(a, b)); dark = mix((.32, .26, .24), (2.6, 2.6, 2.7)); f = [q for q in os.listdir(os.path.join(C.SYS, 'skins', W['skin'])) if 'diffuse' in q and q.endswith('.png')][0]; hp = [q for q in os.listdir(os.path.join(C.SYS, 'hair', W['hair'])) if q.endswith('diffuse.png') or q == W['hair'] + '.png'][0]; br = 'eyebrow012' if W['sex'] else 'eyebrow001'
    C.TEX.update(Skin='skins/' + W['skin'] + f, Eyes='eyes/materials/brown_eye.png', Brows=f'eyebrows/{br}/{br}.png', Hair=f'hair/{W["hair"]}/{hp}'); C.TINT.update(Skin=W['tint'], Eyes=(.55, .48, .44), Brows=mix((.28, .22, .19), (1.6, 1.6, 1.6)), Hair=dark, Moustache=mix((.35, .33, .36), (3.2, 4.2, 6)))
    if not W.get('moustache'): del C.TEX['Moustache']
    if W.get('scalp'): del C.TEX['Hair']
    C.COL.update({n: tuple(v) for n, v in bpy.context.scene['colours'].items()})
    C.pictures(); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(C.OUT, NAME.lower() + '_high.blend'))
    if 'stills' in C.ARGS:
        k = bpy.context.scene['share']; C.VIEWS.update({n: ((p[0], p[1], p[2] * k), (q[0], q[1], q[2] * k), *r) for n, (p, q, *r) in C.VIEWS.items()}); C.stills(C.look(), C.ARGS[C.ARGS.index('stills') + 1:], NAME.lower() + '_')
