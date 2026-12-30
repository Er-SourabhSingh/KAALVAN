"""Corbett: body from MakeHuman (MPFB add-on, CC0 output), clothes made here.

Run:  blender -b --factory-startup -P corbett.py -- <output folder> <MakeHuman system assets folder> [stills [names]]
Writes corbett_high.blend: detailed cloth from a cloth simulation, and the light meshes under it.
The person faces -Y, x is his left. Units are metres.
"""
import bpy, bmesh, importlib, math, os, sys
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

OUT = os.path.abspath(sys.argv[sys.argv.index('--') + 1]); SYS = os.path.abspath(sys.argv[sys.argv.index('--') + 2]); ARGS = sys.argv[sys.argv.index('--') + 3:]; os.makedirs(OUT, exist_ok=True)
SOLE = .016
HEM_COAT, HEM_SHORTS, STOCK_TOP, ANKLE = .785, .555, .475, .105      # heights before the soles are added

# Face: long, lean, weathered. A game character of the right age, not a portrait.
FACE = {'head/head-oval': .35, 'head/head-fat-decr': .5, 'head/head-scale-vert-incr': .15, 'nose/nose-scale-vert-incr': .3, 'nose/nose-hump-incr': .3, 'nose/nose-width1-decr': .25,
        'chin/chin-prominent-incr': .3, 'chin/chin-width-decr': .15, 'eyebrows/eyebrows-trans-down': .3, 'forehead/forehead-scale-vert-incr': .15, 'ears/l-ear-scale-incr': .25, 'ears/r-ear-scale-incr': .25,
        'cheek/l-cheek-volume-decr': .5, 'cheek/r-cheek-volume-decr': .5, 'cheek/l-cheek-bones-incr': .3, 'cheek/r-cheek-bones-incr': .3, 'mouth/mouth-upperlip-volume-decr': .35, 'mouth/mouth-lowerlip-volume-decr': .3}

def mpfb(name):
    return getattr(importlib.import_module('bl_ext.user_default.mpfb.services.' + name.lower()), name)

def person():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.preferences.addon_enable(module='bl_ext.user_default.mpfb')
    HS, TS = mpfb('HumanService'), mpfb('TargetService')
    d = TS.get_default_macro_info_dict(); d.update(gender=1., age=.58, muscle=.52, weight=.40, height=.47, proportions=.6, race=dict(asian=0., caucasian=1., african=0.))
    o = HS.create_human(macro_detail_dict=d)
    for k, w in FACE.items():
        p = TS.target_full_path(k.split('/')[1])
        if p: TS.load_target(o, p, weight=w)
        else: print('MISSING TARGET', k)
    rig = HS.add_builtin_rig(o, 'game_engine'); TS.bake_targets(o)
    global ASSET; ASSET = {}
    for k, f in dict(Eyes='eyes/low-poly/low-poly.mhclo', Brows='eyebrows/eyebrow012/eyebrow012.mhclo', Lashes='eyelashes/eyelashes01/eyelashes01.mhclo', Hair='hair/short04/short04.mhclo').items():
        a = HS.add_mhclo_asset(os.path.join(SYS, f), o, asset_type=k, subdiv_levels=0, material_type='NONE', set_up_rigging=False); a.name = k; w = a.matrix_world.copy(); a.parent = None; a.data.transform(w); a.matrix_world = Matrix(); a.modifiers.clear(); a.data.materials.clear(); a.vertex_groups.clear(); a.vertex_groups.new(name='head').add(range(len(a.data.vertices)), 1, 'REPLACE'); ASSET[k] = a
    o.name, rig.name = 'Body', 'Corbett'
    for m in list(o.modifiers): o.modifiers.remove(m)
    return o, rig

def coords(o): a = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)
def put(o, a): o.data.vertices.foreach_set('co', np.asarray(a, np.float32).ravel()); o.data.update()
def normals(o): a = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get('normal', a); return a.reshape(-1, 3)
def weights(o, *words):
    ids = {g.index for g in o.vertex_groups if any(w in g.name for w in words)}
    return np.array([sum(g.weight for g in v.groups if g.group in ids) for v in o.data.vertices])

def part(o, name, keep):
    """A copy of the object with only the vertices in keep."""
    n = o.copy(); n.data = o.data.copy(); n.name = name; n.parent = None; bpy.context.scene.collection.objects.link(n)
    bm = bmesh.new(); bm.from_mesh(n.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not keep[v.index]], context='VERTS'); bm.to_mesh(n.data); bm.free(); return n

def cut(o, z, above=True):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, z), plane_no=(0, 0, 1), clear_inner=above, clear_outer=not above)
    bm.to_mesh(o.data); bm.free()

def smooth(o, times, keep=None):
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
    vs = [v for v in bm.verts if not v.is_boundary and (keep is None or keep(v.co))]
    for _ in range(times): bmesh.ops.smooth_vert(bm, verts=vs, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.to_mesh(o.data); bm.free()

def hem(o, z0, z1, steps, flare):
    """Extends the open lower edge from height z0 down to z1."""
    bm = bmesh.new(); bm.from_mesh(o.data); edge = [e for e in bm.edges if e.is_boundary and all(abs(v.co.z - z0) < .004 for v in e.verts)]
    cx = np.mean([v.co[:] for e in edge for v in e.verts], 0)
    for i in range(steps):
        r = bmesh.ops.extrude_edge_only(bm, edges=edge); vs = [g for g in r['geom'] if isinstance(g, bmesh.types.BMVert)]; edge = [g for g in r['geom'] if isinstance(g, bmesh.types.BMEdge)]
        for v in vs:
            d = Vector((v.co.x - cx[0], v.co.y - cx[1], 0)); v.co += d.normalized() * flare; v.co.z = z0 + (z1 - z0) * (i + 1) / steps
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()

def drape(o, collider, pin, grow, frames, level):
    """Cloth simulation. Extra cloth (grow) makes real folds. Returns the detailed object; o gets the same shape."""
    n = len(o.data.vertices); hi = o.copy(); hi.data = o.data.copy(); hi.name = o.name + '_high'; bpy.context.scene.collection.objects.link(hi)
    s = hi.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = level; bpy.context.view_layer.objects.active = hi; bpy.ops.object.modifier_apply(modifier='s')
    g = hi.vertex_groups.new(name='pin')
    for v in hi.data.vertices:
        w = pin(v.co)
        if w > 0: g.add([v.index], w, 'REPLACE')
    if not collider.modifiers.get('col'): collider.modifiers.new('col', 'COLLISION'); collider.collision.thickness_outer = .004; collider.collision.cloth_friction = 12
    c = hi.modifiers.new('c', 'CLOTH'); st = c.settings; st.vertex_group_mass = 'pin'; st.quality = 4; st.mass = .35; st.tension_stiffness = st.compression_stiffness = 25; st.shear_stiffness = 8; st.bending_stiffness = 1.2; st.air_damping = 3
    st.shrink_min = -grow; st.pin_stiffness = 1; c.collision_settings.distance_min = .004; c.collision_settings.collision_quality = 4; c.point_cache.frame_end = frames
    sc = bpy.context.scene
    import time; t0 = time.time()
    for f in range(1, frames + 1): sc.frame_set(f)
    print('simulated', o.name, round(time.time() - t0), 's', flush=True)
    dg = bpy.context.evaluated_depsgraph_get(); ev = hi.evaluated_get(dg).to_mesh(); a = np.empty(len(ev.vertices) * 3); ev.vertices.foreach_get('co', a); a = a.reshape(-1, 3).copy()
    hi.modifiers.clear(); put(hi, a); hi.vertex_groups.remove(hi.vertex_groups['pin']); put(o, a[:n]); sc.frame_set(1)
    print(o.name, 'low', n, 'high', len(a), 'moved up to', round(float(np.abs(coords(o)).max()), 2)); return hi

def bvh(o, keep=None):
    a = [Vector(c) for c in coords(o)]; return BVHTree.FromPolygons(a, [tuple(p.vertices) for p in o.data.polygons if keep is None or all(keep[i] for i in p.vertices)])

def mesh(name, verts, faces, smooth_=True):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    for p in me.polygons: p.use_smooth = smooth_
    return o

def band(name, rays, wide, tree, off, thick, rows=2):
    """A strap lying on the cloth. rays: list of (origin, direction, side vector)."""
    V, F, n = [], [], len(rays)
    prof = [(-.5, 0), (-.5, 1), (0, 1.25), (.5, 1), (.5, 0)]
    pts = []
    for o_, d, s in rays:
        hit = max(((o_ + s * wide * k, tree.ray_cast(o_ + s * wide * k, d)) for k in (-.5, 0, .5)), key=lambda h: -(h[1][3] if h[1][0] else 9)); pts.append(hit[1][3] if hit[1][0] else np.nan)
    r = np.array(pts); ok = ~np.isnan(r); idx = np.arange(n); r = np.interp(idx, idx[ok], r[ok], period=n)
    for _ in range(3): r = np.minimum(r, (np.roll(r, 1) + r + np.roll(r, -1)) / 3 + .0005)
    for (o_, d, s), t in zip(rays, r):
        for a, b in prof: V.append(o_ + d * (t - off - thick * b) + s * wide * a)
    k = len(prof)
    for i in range(n):
        j = (i + 1) % n
        for q in range(k - 1): F.append((i * k + q, i * k + q + 1, j * k + q + 1, j * k + q))
    return mesh(name, V, F)

def patch(name, tree, x0, x1, z0, z1, off, nx=5, nz=6, y=-.6, point=0., rim=.001):
    """A pocket, flap or strip on the front of the coat, with its edge folded down to the cloth."""
    V, F = [], []
    for j in range(nz + 1):
        for i in range(nx + 1):
            x, z = x0 + (x1 - x0) * i / nx, z0 + (z1 - z0) * j / nz
            if point and j == 0: z -= point * (1 - abs(2 * i / nx - 1))
            h = tree.ray_cast(Vector((x, y, z)), Vector((0, 1, 0))); edge = i in (0, nx) or j in (0, nz)
            V.append((x, h[0].y - (rim if edge else off), z) if h[0] else (x, -.1, z))
    for j in range(nz):
        for i in range(nx): a = j * (nx + 1) + i; F.append((a, a + 1, a + nx + 2, a + nx + 1))
    o = mesh(name, V, F); a = coords(o); g = a[:, 1].reshape(nz + 1, nx + 1)
    for _ in range(2): g[1:-1, 1:-1] = np.minimum(g[1:-1, 1:-1], (g[:-2, 1:-1] + g[2:, 1:-1] + g[1:-1, :-2] + g[1:-1, 2:]) / 4)
    a[:, 1] = g.ravel(); put(o, a); return o

def clear(o, gone):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if gone(v.co)], context='VERTS'); bm.to_mesh(o.data); bm.free()

def copy_weights(o, src, names=None, only=None):
    """Weights from the nearest cloth, so straps and pockets follow it. names: use only these bones."""
    from mathutils.kdtree import KDTree
    k = KDTree(len(src.data.vertices)); [k.insert(v.co, v.index) for v in src.data.vertices]; k.balance(); gn = {g.index: g.name for g in src.vertex_groups}
    for v in o.data.vertices:
        if only:
            if not only(v.co): continue
            for g in o.vertex_groups: g.remove([v.index])
        t = {}
        for _, i, d in k.find_n(v.co, 4):
            for g in src.data.vertices[i].groups: t[gn[g.group]] = t.get(gn[g.group], 0) + g.weight / (d + .003)
        if names: t = {n: w for n, w in t.items() if any(q in n for q in names)} or {names[0]: 1}
        s = sum(t.values())
        for n, w in t.items(): (o.vertex_groups.get(n) or o.vertex_groups.new(name=n)).add([v.index], w / s, 'REPLACE')

def skirt(o, top):
    """Coat and shorts move together where they overlap, so the shorts never come through; further down the shorts follow the legs fully."""
    for v in o.data.vertices:
        k = min(max((top - v.co.z) / (top - HEM_COAT), 0), 1) * .55; low = min(max((HEM_COAT - v.co.z) / .10, 0), 1); k += (1 - k) * low
        if k <= 0: continue
        u = min(max(v.co.x / .30 + .5, 0), 1); u = u * u * (3 - 2 * u); u += ((v.co.x > 0) - u) * low
        for g in o.vertex_groups: g.remove([v.index])
        for n, w in (('pelvis', 1 - k), ('thigh_l', k * u), ('thigh_r', k * (1 - u))): (o.vertex_groups.get(n) or o.vertex_groups.new(name=n)).add([v.index], w, 'REPLACE')

def rigid(o, bone): o.vertex_groups.clear(); o.vertex_groups.new(name=bone).add(range(len(o.data.vertices)), 1, 'REPLACE')

def lathe(rings, seg=36):
    V, F = [], []
    for (c, rx, ry, dz) in rings:
        for i in range(seg):
            a = 2 * math.pi * i / seg; V.append((c[0] + rx * math.sin(a), c[1] - ry * math.cos(a), c[2] + dz(a)))
    for r in range(len(rings) - 1):
        for i in range(seg): j = (i + 1) % seg; F.append((r * seg + i, r * seg + j, (r + 1) * seg + j, (r + 1) * seg + i))
    return V, F

def build():
    o, rig = person(); c = coords(o); bones = {b.name: (np.array(b.head_local), np.array(b.tail_local)) for b in rig.data.bones}
    body = weights(o, 'body') > .5; tights = part(o, 'Tights', weights(o, 'helper-tights') > .5)
    print('height', round(c[body, 2].max(), 3), 'tights', tights.data and [round(x, 3) for x in (*coords(tights).min(0), *coords(tights).max(0))])
    collider = part(tights, 'Collider', np.ones(len(tights.data.vertices), bool))
    cloth = {}; low = []; high = []
    # Coat: loose, buttoned, to the upper thigh.
    coat = part(tights, 'Coat', np.ones(len(tights.data.vertices), bool)); cut(coat, 1.505, False); cut(coat, .885); hem(coat, .885, HEM_COAT, 6, .0105); smooth(coat, 4)
    a = coords(coat); n = normals(coat); arm = weights(coat, 'arm_'); put(coat, a + n * (.012 + .008 * arm)[:, None])
    top = coords(coat)[:, 2].max(); hem_ = lambda v: 1. if v.z > top - .055 else 0.
    cloth['coat'] = coat; high.append(drape(coat, collider, hem_, .042, 24, 1))
    mid0 = coords(coat).mean(0)
    # Shorts: wide, ending above the knee.
    sh = part(tights, 'Shorts', np.ones(len(tights.data.vertices), bool)); cut(sh, 1.0, False); cut(sh, HEM_SHORTS); smooth(sh, 5)
    a = coords(sh); n = normals(sh); t = np.clip((.86 - a[:, 2]) / (.86 - HEM_SHORTS), 0, 1); side = np.sign(a[:, 0]); n[:, 2] *= .2
    b = a + n * (.004 + .030 * t ** 1.5)[:, None]; leg = a[:, 2] < .80; b[leg, 0] = side[leg] * np.maximum(np.abs(b[leg, 0]), .006); put(sh, b)
    high.append(drape(sh, collider, lambda v: 1. if v.z > .93 else 0., .03, 22, 1)); cloth['shorts'] = sh
    skirt(coat, .92); skirt(sh, .92); [clear(q, lambda v: v.z > .87) for q in (sh, high[1])]
    for q in (sh, high[1]):                                              # tucked in under the coat
        a = coords(q); k = np.clip((a[:, 2] - HEM_COAT + .03) / .05, 0, 1); put(q, a - normals(q) * (.010 * k)[:, None])
    t = bvh(high[1])
    for q in (coat, high[0]):                                            # the coat always lies outside the shorts
        a = coords(q)
        for i in np.where(a[:, 2] < .90)[0]:
            p, n_, _, d = t.find_nearest(Vector(a[i]))
            if p and p.z < .868:
                n_ = Vector((p.x, p.y - mid0[1], 0)).normalized() if n_.dot(Vector((p.x, p.y - mid0[1], 0))) < 0 else n_; s_ = (Vector(a[i]) - p).dot(n_)
                if s_ < .013: a[i, :2] += np.array(n_[:2]) * (.013 - s_)
        put(q, a)
    # Stockings, and their turned-down tops.
    st = part(tights, 'Stockings', np.ones(len(tights.data.vertices), bool)); cut(st, STOCK_TOP, False); cut(st, ANKLE - .04); put(st, coords(st) + normals(st) * .003)
    tp = part(tights, 'Turnover', np.ones(len(tights.data.vertices), bool)); cut(tp, STOCK_TOP + .004, False); cut(tp, STOCK_TOP - .05); smooth(tp, 2)
    a = coords(tp); u = (a[:, 2] - (STOCK_TOP - .05)) / .054; put(tp, a + normals(tp) * (.004 + .006 * np.sin(np.clip(u, 0, 1) * math.pi))[:, None])
    # Shoes: canvas uppers on rubber soles.
    sho = part(tights, 'Shoes', np.ones(len(tights.data.vertices), bool)); cut(sho, ANKLE, False); smooth(sho, 1); a = coords(sho); n = normals(sho)
    k = np.clip((ANKLE - a[:, 2]) / .05, 0, 1); a = a + n * (.004 + .005 * k)[:, None]; a[:, 2] = np.maximum(a[:, 2], 0); put(sho, a)
    soles = []
    for s in (-1, 1):
        p = a[(a[:, 0] * s > 0) & (a[:, 2] < .04)][:, :2]; m = p.mean(0); ang = np.arctan2(p[:, 0] - m[0], p[:, 1] - m[1]); R = np.linalg.norm(p - m, axis=1); seg = 40; th = np.linspace(-math.pi, math.pi, seg, False)
        r = np.array([max([(m2 * math.cos(q - t_)) for q, m2 in zip(ang, R)]) for t_ in th])                 # support function of the outline
        dr = (np.roll(r, -1) - np.roll(r, 1)) / (2 * 2 * math.pi / seg); ox, oy = r * np.sin(th) + dr * np.cos(th), r * np.cos(th) - dr * np.sin(th)
        V = []; F = []
        for z, e in ((-SOLE, -.002), (-SOLE + .003, .003), (.006, .003), (.010, -.001)): V += [(m[0] + x * (1 + e / .06), m[1] + y * (1 + e / .11), z) for x, y in zip(ox, oy)]
        for q in range(3):
            for i in range(seg): j = (i + 1) % seg; F.append((q * seg + i, q * seg + j, (q + 1) * seg + j, (q + 1) * seg + i))
        F.append(tuple(range(seg))[::-1]); so = mesh('Sole' + 'RL'[s > 0], V, F); copy_weights(so, sho, ['foot_' + 'rl'[s > 0], 'ball_' + 'rl'[s > 0]]); soles.append(so)
    # Laces.
    ft = bvh(sho); laces = []
    for s in (-1, 1):
        q = coords(sho); q = q[(q[:, 0] * s > 0)]; mx = np.median(q[:, 0]); y0, y1 = q[:, 1].min() + .115, q[:, 1].min() + .185
        for k in range(5):
            y = y0 + (y1 - y0) * k / 4; pts = [ft.ray_cast(Vector((mx + x, y + (abs(x) * .25), .3)), Vector((0, 0, -1)))[0] for x in np.linspace(-.021, .021, 7)]; pts = [p for p in pts if p]; V = []; F = []
            for p in pts: V += [p + Vector((0, -.003, .0005)), p + Vector((0, 0, .0042)), p + Vector((0, .003, .0005))]
            for i in range(len(pts) - 1): F += [(3 * i, 3 * i + 1, 3 * i + 4, 3 * i + 3), (3 * i + 1, 3 * i + 2, 3 * i + 5, 3 * i + 4)]
            la = mesh('Lace', V, F); copy_weights(la, sho); laces.append(la)
    # Things on the coat.
    hc = high[0]; tor = weights(hc, 'arm_', 'hand_') < .35; tree = bvh(hc, tor); shoulder = bvh(hc, weights(hc, 'lowerarm', 'hand_') < .2); extras = []
    ctr = coords(coat); wz = 1.03; mid = ctr[(np.abs(ctr[:, 2] - wz) < .03) & (weights(coat, 'arm_', 'hand_') < .1)].mean(0)
    seg = 44; rays = []
    for i in range(seg):
        q = 2 * math.pi * i / seg; d = Vector((-math.sin(q), math.cos(q), 0)); rays.append((Vector((0, mid[1], wz)) - d * .5, d, Vector((0, 0, 1))))
    extras.append(('Belt', band('Belt', rays, .038, tree, .0005, .002), None))
    # Strap from the right shoulder to the left hip.
    A, B = Vector((-.105, mid[1] + .015, 1.455)), Vector((.17, mid[1] + .01, .93)); ax = (B - A).normalized(); nx = Vector((0, 1, 0)); L = (B - A).length; C = (A + B) / 2; rays = []; seg = 52
    for i in range(seg):
        q = 2 * math.pi * i / seg; p = C + ax * math.cos(q) * L * .62 + nx * math.sin(q) * .5; aim = C + ax * max(-L * .42, min(L * .42, math.cos(q) * L * .62)); d = (aim - p).normalized(); rays.append((p, d, ax.cross(nx).normalized()))
    extras.append(('Strap', band('Strap', rays, .036, shoulder, .002, .002), None))
    for sx in (-1, 1):
        for nm, x0, x1, z0, z1 in (('Breast', .055, .155, 1.165, 1.285), ('Hip', .05, .150, .825, .965)):
            q = sorted((sx * x0, sx * x1)); extras.append((nm, patch(nm, tree, *q, z0, z1, .006), None)); extras.append((nm + 'Flap', patch(nm + 'Flap', tree, q[0] - .003, q[1] + .003, z1 - .035, z1 + .008, .012, 6, 3, point=.012, rim=.009), None))
    extras += [('Placket', patch('Placket', tree, -.020, .020, z0, z1, .005, 4, k), None) for z0, z1, k in ((.795, 1.008, 12), (1.052, 1.45, 20))]
    h = tree.ray_cast(Vector((0, -.6, wz)), Vector((0, 1, 0)))[0]; bpy.ops.mesh.primitive_cube_add(size=1, location=h + Vector((0, -.005, 0))); b = bpy.context.object; b.name = 'Buckle'; b.scale = (.034, .005, .044); bpy.ops.object.transform_apply(); extras.append(('Buckle', b, None))
    for z in (1.385, 1.30, 1.21, 1.12, .955, .87):
        h = tree.ray_cast(Vector((0, -.6, z)), Vector((0, 1, 0))); bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=.0085, depth=.006, location=h[0] + Vector((0, -.008, 0)), rotation=(math.pi / 2, 0, 0)); b = bpy.context.object; b.name = 'Button'
        bpy.ops.object.transform_apply(); extras.append(('Button', b, None))
    # Collar from the upper edge of the coat.
    bm = bmesh.new(); bm.from_mesh(coat.data); ring = np.array([v.co[:] for v in bm.verts if v.is_boundary and v.co.z > 1.3 and abs(v.co.x) < .12]); bm.free(); m = ring.mean(0); an = np.arctan2(ring[:, 0], -(ring[:, 1] - m[1])); od = np.argsort(an); seg = 40
    th = np.linspace(.025, 2 * math.pi - .025, seg + 1); th_ = (th + math.pi) % (2 * math.pi) - math.pi; rr = np.interp(th_, an[od], np.hypot(ring[od, 0], ring[od, 1] - m[1]), period=2 * math.pi); zz = np.interp(th_, an[od], ring[od, 2], period=2 * math.pi); V, F = [], []
    print('collar ring', len(ring), m.round(3), 'r', rr.min().round(3), rr.max().round(3))
    rows = ((.006, -.030), (.000, .008), (-.002, .022), (.004, .027), (.012, .021), (.024, .004), (.044, -.030))
    for dr, dz in rows:
        for q, r, z in zip(th, rr, zz):
            tip = max(0, 1 - min(q, 2 * math.pi - q) / .5) * (dz < .02 and dr > .01); V.append((math.sin(q) * (r + dr + .012 * tip), m[1] - math.cos(q) * (r + dr + .012 * tip), z + dz - .028 * tip * (dr / .03)))
    for i in range(5 * (seg + 1), 7 * (seg + 1)):
        x, y, z = V[i]; h = shoulder.ray_cast(Vector((x, y, z + .06)), Vector((0, 0, -1)))[0]
        if h: V[i] = (x, y, h.z + .004 if i >= 6 * (seg + 1) and h.z > z - .05 else max(z, h.z + .005))
    for r in (5, 6):                                                    # an even edge
        z = np.array([V[r * (seg + 1) + i][2] for i in range(seg + 1)])
        for _ in range(12): z[1:-1] = (z[:-2] + 2 * z[1:-1] + z[2:]) / 4
        for i in range(seg + 1): V[r * (seg + 1) + i] = (*V[r * (seg + 1) + i][:2], float(z[i]) + .003)
    for r in range(len(rows) - 1):
        for i in range(seg): a_ = r * (seg + 1) + i; F.append((a_, a_ + 1, a_ + seg + 2, a_ + seg + 1))
    extras.append(('Collar', mesh('Collar', V, F), None))
    # Cartridge bag on the left hip.
    h = tree.ray_cast(Vector((.6, mid[1], .93)), Vector((-1, 0, 0)))[0]; bpy.ops.mesh.primitive_cube_add(size=1, location=(h.x + .024, mid[1] + .01, .90)); b = bpy.context.object; b.scale = (.05, .17, .13); bpy.ops.object.transform_apply(); b.name = 'Bag'
    bv = b.modifiers.new('b', 'BEVEL'); bv.width = .014; bv.segments = 2; bpy.ops.object.modifier_apply(modifier='b'); extras.append(('Bag', b, 'pelvis'))
    bpy.ops.mesh.primitive_cube_add(size=1, location=(h.x + .028, mid[1] + .01, .932)); f = bpy.context.object; f.scale = (.056, .176, .075); bpy.ops.object.transform_apply(); f.name = 'BagFlap'
    bv = f.modifiers.new('b', 'BEVEL'); bv.width = .012; bv.segments = 2; bpy.ops.object.modifier_apply(modifier='b'); extras.append(('BagFlap', f, 'pelvis'))
    # Hat: soft felt, wide brim.
    hd = c[body & (weights(o, 'head') > .8)]; ztop = hd[:, 2].max(); zb = ztop - .088; at = hd[np.abs(hd[:, 2] - zb) < .012]; at = at[np.abs(at[:, 0]) < .09]; cy = (at[:, 1].min() + at[:, 1].max()) / 2; rx, ry = np.abs(at[:, 0]).max() + .006, (at[:, 1].max() - at[:, 1].min()) / 2 + .007
    print('head', ztop.round(3), 'hat', rx.round(3), ry.round(3)); tilt = lambda q: .012 * math.cos(q); C = (0, cy, zb)
    dip = lambda k: (lambda q: tilt(q) * (1 + k) - .014 * k * (math.cos(q) ** 2) + .010 * k * math.sin(q) ** 2)
    dent = lambda s: (lambda q: tilt(q) - s * (math.cos(q) > -.2) * .5 * (1 + math.cos(2 * q)))
    rings = [((0, cy, zb - .001), rx + .004, ry + .004, tilt), ((0, cy, zb - .004), rx + .030, ry + .030, dip(.4)), ((0, cy, zb - .010), rx + .072, ry + .066, dip(1)), ((0, cy, zb - .007), rx + .074, ry + .068, dip(1)), ((0, cy, zb - .001), rx + .032, ry + .032, dip(.4)),
             ((0, cy, zb + .004), rx + .006, ry + .006, tilt), ((0, cy, zb + .040), rx + .002, ry + .003, tilt), ((0, cy, zb + .074), rx - .006, ry - .004, tilt), ((0, cy, zb + .097), rx - .018, ry - .016, tilt), ((0, cy, zb + .106), rx - .034, ry - .032, tilt),
             ((0, cy, zb + .100), rx - .050, ry - .048, tilt), ((0, cy, zb + .092), .012, .020, tilt)]
    V, F = lathe(rings); F.append(tuple(range(len(V) - 36, len(V)))); hat = mesh('Hat', V, F); extras.append(('Hat', hat, 'head'))
    V, F = lathe([(C, rx + .0085, ry + .0085, lambda q: tilt(q) + .003), (C, rx + .0065, ry + .0075, lambda q: tilt(q) + .030)]); extras.append(('HatBand', mesh('HatBand', V, F), 'head'))
    # Straps, belt and collar must face outwards.
    for nm, ob, _ in extras:
        if nm not in ('Belt', 'Strap', 'Collar'): continue
        ps = ob.data.polygons if nm != 'Collar' else ob.data.polygons[-3 * 40:]
        if sum(p.normal.dot(Vector((p.center.x, p.center.y - mid[1], 0))) for p in ps) < 0: ob.data.flip_normals()
    for nm, ob, bone in extras: rigid(ob, bone) if bone else copy_weights(ob, coat, ['spine_01', 'spine_02', 'spine_03', 'pelvis', 'thigh', 'clavicle', 'neck'])
    # Skin that can be seen: head and neck, hands, knees.
    w = weights(o, 'head', 'neck'); hand = weights(o, 'hand_', 'index', 'middle', 'ring', 'pinky', 'thumb'); el, wr = bones['lowerarm_l'][0], bones['hand_l'][0]; mir = c * [1, 1, 1]; mir[:, 0] = np.abs(mir[:, 0]); al = ((mir - el) @ (wr - el)) / ((wr - el) @ (wr - el))
    leg = (np.abs(c[:, 0]) < .3) & (c[:, 2] > STOCK_TOP - .03) & (c[:, 2] < HEM_SHORTS + .07); keep = body & ((w > .25) | (hand > .5) | ((al > .84) & (weights(o, 'lowerarm') > .2)) | leg); skin = part(o, 'Skin', keep)
    # Head: hair only below the hat; a small moustache on the upper lip (usual for the time, not documented for 1907).
    clear(ASSET['Hair'], lambda v: v.z > zb + .012 + .02 * max(0, -(v.y - cy) / ry)); face = bvh(o, body & (weights(o, 'head') > .5)); lips = c[weights(o, 'lips') > .5]; lz, ly = lips[:, 2].max(), lips[:, 1].min(); nx, nz = 12, 4; V, F, U = [], [], []
    for j in range(nz + 1):
        for i in range(nx + 1):
            u, v = 2 * i / nx - 1, j / nz; x = u * .035; droop = .011 * abs(u) ** 2; z = lz + .0145 - .0035 * abs(u) - droop - v * (.0145 - .004 * abs(u)); h = face.ray_cast(Vector((x, -.6, z)), Vector((0, 1, 0)))[0]; puff = (.0008 + .0062 * math.sin(math.pi * (.15 + .75 * v)) * (1 - abs(u) ** 3)); V.append((x, h.y - puff, z)); U.append(((u + 1) / 2, 1 - v))
    for j in range(nz):
        for i in range(nx): a_ = j * (nx + 1) + i; F.append((a_, a_ + nx + 1, a_ + nx + 2, a_ + 1))
    mo = mesh('Moustache', V, F); uv = mo.data.uv_layers.new(name='UVMap'); [setattr(uv.data[l.index], 'uv', U[l.vertex_index]) for l in mo.data.loops]; rigid(mo, 'head'); ASSET['Moustache'] = mo; eyes = list(ASSET.values())
    clear(ASSET['Hair'], lambda v: v.z < zb - .118)
    # Nobody sees the inside of the mouth or the head under the hat.
    bm = bmesh.new(); bm.from_mesh(skin.data); t = BVHTree.FromBMesh(bm); rng = np.random.default_rng(1); dirs = rng.normal(size=(48, 3)); dirs = [Vector(q / np.linalg.norm(q)) for q in dirs]
    gone = [f for f in bm.faces if f.calc_center_median().z > zb + .03 or f.calc_center_median().z > 1.4 and not any(q.dot(f.normal) > .05 and t.ray_cast(f.calc_center_median() + f.normal * .0008, q, .4)[0] is None for q in dirs)]
    print('hidden skin faces', len(gone), 'of', len(bm.faces)); bmesh.ops.delete(bm, geom=gone, context='FACES'); bm.to_mesh(skin.data); bm.free()
    tights.hide_render = collider.hide_render = True
    garments = [coat, sh, st, tp, sho] + soles + laces + [e[1] for e in extras]; bpy.data.objects.remove(o); bpy.data.objects.remove(collider); bpy.data.objects.remove(tights)
    for ob in [skin] + eyes + garments + high:
        a = coords(ob); a[:, 2] += SOLE; put(ob, a)
        for p in ob.data.polygons: p.use_smooth = True
        ob.parent = rig; ob.modifiers.new('rig', 'ARMATURE').object = rig
        for g in list(ob.vertex_groups):
            if g.name not in rig.data.bones: ob.vertex_groups.remove(g)
    bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
    for b in rig.data.edit_bones:
        if b.name != 'Root': b.use_connect = False
    for b in rig.data.edit_bones:
        if b.name != 'Root': b.head.z += SOLE; b.tail.z += SOLE
    bpy.ops.object.mode_set(mode='OBJECT')
    for ob in [skin] + eyes + garments: print('%-11s %6d triangles' % (ob.name, sum(len(p.vertices) - 2 for p in ob.data.polygons)))
    coat.hide_render = sh.hide_render = True
    return rig, skin, garments, high

COL = dict(Coat=(.30, .25, .155), Shorts=(.33, .28, .185), Stockings=(.17, .165, .12), Turnover=(.17, .165, .12), Shoes=(.24, .19, .13), Sole=(.05, .045, .04), Belt=(.10, .05, .025), Strap=(.12, .062, .03), Bag=(.13, .07, .035), Hat=(.17, .135, .085), HatBand=(.07, .05, .035), Button=(.09, .06, .035), Buckle=(.42, .33, .17), Lace=(.10, .08, .055), Skin=(.50, .30, .20), Eyes=(.6, .6, .58))

TEX = dict(Skin='skins/middleage_caucasian_male/middleage_lightskinned_male_diffuse.png', Eyes='eyes/materials/blue_eye.png', Brows='eyebrows/eyebrow012/eyebrow012.png', Lashes='eyelashes/eyelashes01/eyelashes01.png', Hair='hair/short04/short04_diffuse.png', Moustache=None)
TINT = dict(Skin=(.84, .69, .60), Eyes=(.62, .58, .56), Brows=(.60, .45, .33), Lashes=(.2, .15, .1), Hair=(2.5, 1.5, .85), Moustache=(1, 1, 1))

def moustache_picture():
    rng = np.random.default_rng(4); W, H = 512, 160; img = np.zeros((H, W, 4), np.float32); img[..., :3] = (.17, .105, .060)
    for _ in range(1500):
        u = rng.uniform(-.97, .97); v0 = rng.uniform(-.05, .5); ln = rng.uniform(.35, .7); lean = u * rng.uniform(.16, .40) + rng.normal(0, .02); c = np.array((.21, .130, .075)) * rng.uniform(.5, 1.5)
        for t in np.linspace(0, 1, 90):
            x = int((u + lean * t + 1) / 2 * W); y = int((1 - v0 - ln * t) * H)
            if 0 <= x < W - 1 and 0 <= y < H: img[y, x:x + 2, :3] = c; img[y, x:x + 2, 3] = np.maximum(img[y, x:x + 2, 3], 1 - .6 * t ** 3)
    im = bpy.data.images.new('moustache', W, H, alpha=True); im.pixels.foreach_set(img.ravel()); im.filepath_raw = os.path.join(OUT, 'moustache.png'); im.file_format = 'PNG'; im.save(); return im.filepath_raw

def pictures():
    for k, f in TEX.items():
        ob = bpy.data.objects[k]; m = bpy.data.materials.new(k); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; b = n['Principled BSDF']; b.inputs['Roughness'].default_value = .25 if k == 'Eyes' else .6; b.inputs['Specular IOR Level'].default_value = .5 if k == 'Eyes' else .3
        t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(SYS, f) if f else moustache_picture()); t.name = 'picture'; x = n.new('ShaderNodeVectorMath'); x.operation = 'MULTIPLY'; x.inputs[1].default_value = TINT[k]; l.new(t.outputs[0], x.inputs[0]); l.new(x.outputs[0], b.inputs['Base Color'])
        if k not in ('Skin', 'Eyes'): l.new(t.outputs[1], b.inputs['Alpha']); m.surface_render_method = 'DITHERED'
        ob.data.materials.clear(); ob.data.materials.append(m)

def look():
    sc = bpy.context.scene
    for o in sc.objects:
        if o.type != 'MESH' or o.data.materials and o.data.materials[0]: continue
        base = max((k for k in COL if o.name.startswith(k)), key=len, default='Coat'); m = bpy.data.materials.new(base); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*COL[base], 1); b.inputs['Roughness'].default_value = .8; b.inputs['Specular IOR Level'].default_value = .25
        o.data.materials.clear(); o.data.materials.append(m)
    w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.42, .50, .56, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
    g = mesh('Floor', [(-9, -9, 0), (9, -9, 0), (9, 9, 0), (-9, 9, 0)], [(0, 1, 2, 3)]); m = bpy.data.materials.new('Floor'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.12, .11, .07, 1); g.data.materials.append(m)
    sun = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN')); sun.data.energy = 3.4; sun.data.angle = .03; sun.data.color = (1, .91, .77); sun.rotation_euler = (-Vector((.6, -.6, .75))).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(sun)
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam
    sc.render.engine = 'BLENDER_EEVEE_NEXT'; sc.eevee.taa_render_samples = 16; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = .4
    return cam

VIEWS = dict(front=((1.0, -4.2, 1.2), (0, 0, .90), 72, 540, 960), back=((-1.9, 3.8, 1.35), (0, 0, .90), 72, 540, 960), side=((4.3, -.3, 1.1), (0, 0, .90), 72, 540, 960), face=((.32, -1.25, 1.66), (0, -.05, 1.62), 85, 720, 720), chest=((-.5, -1.9, 1.35), (0, 0, 1.17), 70, 720, 720))
def stills(cam, names, tag=''):
    sc = bpy.context.scene
    for n, (f, t, lens, w, h) in VIEWS.items():
        if names and n not in names: continue
        f, t = Vector(f), Vector(t); cam.location = f; cam.rotation_euler = (t - f).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens; sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.filepath = os.path.join(OUT, f'c_{tag}{n}.png'); bpy.ops.render.render(write_still=True)

if __name__ == '__main__':
    build(); pictures(); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'corbett_high.blend'))
    if 'stills' in ARGS: stills(look(), ARGS[ARGS.index('stills') + 1:])
