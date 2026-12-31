"""The village (SPEC-23): houses, doors, spring house, straw, sheaf, pots, hearth, sickle and wheat, all made by rules.

Run:  blender -b --factory-startup -P village.py -- [preview folder]
Units are metres. A house looks along -Y and stands with the middle of its front at the origin.
Form after G1911 (stone, slate, two storeys, cattle below); sizes and carving are reconstructed (label R).
Materials, always in this order: Stone, Slate, Wood, Clay, Dark.
"""
import bpy, math, os, random, sys
import numpy as np
from mathutils import Vector, Matrix
HERE = os.path.dirname(os.path.abspath(__file__)); ASSETS = os.path.abspath(os.path.join(HERE, '..', 'Assets')); OUT = os.path.join(ASSETS, '_Project', 'Art', 'Village'); os.makedirs(OUT, exist_ok=True)
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
STONE, SLATE, WOOD, CLAY, DARK = range(5)
TILE = {STONE: 2.2, SLATE: 1.6, WOOD: 1.3, CLAY: 2.0, DARK: 1.0}   # metres that one picture covers
bpy.ops.wm.read_factory_settings(use_empty=True)
MATS = [bpy.data.materials.new(n) for n in ('Stone', 'Slate', 'Wood', 'Clay', 'Dark')]


class Shape:
    def __init__(s): s.v, s.f, s.m, s.uv, s.ao = [], [], [], [], []
    def face(s, pts, mat, ao=1., turn=False, shift=(0, 0)):
        """The picture lies flat on the face: u is level, v goes up."""
        turn = turn != (mat == WOOD)                                       # the boards of the picture stand upright
        p = [Vector(q) for q in pts]; n = (p[1] - p[0]).cross(p[2] - p[0]).normalized()
        side = Vector((0, 0, 1)).cross(n); side = side.normalized() if side.length > .02 else Vector((1, 0, 0)); up = n.cross(side); t = TILE[mat]; b = len(s.v)
        s.v += p; s.f.append(list(range(b, b + len(p)))); s.m.append(mat); aos = ao if isinstance(ao, (list, tuple)) else [ao] * len(p)
        for q, a in zip(p, aos):
            uv = (q.dot(side) / t + shift[0], q.dot(up) / t + shift[1]); s.uv.append((uv[1], uv[0]) if turn else uv); s.ao.append(a)
    def box(s, lo, hi, mat, ao=1., M=None, turn=False, skip='', shift=(0, 0)):
        x0, y0, z0 = lo; x1, y1, z1 = hi; c = lambda x, y, z: (M @ Vector((x, y, z))) if M else Vector((x, y, z))
        sides = {'-y': [(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)], '+y': [(x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1)], '-x': [(x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1)], '+x': [(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], '+z': [(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], '-z': [(x0, y1, z0), (x1, y1, z0), (x1, y0, z0), (x0, y0, z0)]}
        for k, q in sides.items():
            if k not in skip.split(): s.face([c(*p) for p in q], mat, ao, turn, shift)
    def tube(s, rows, seg, mat, at=(0, 0, 0), ao=1., close=True):
        rings = [[Vector((at[0] + r * math.cos(2 * math.pi * i / seg), at[1] + r * math.sin(2 * math.pi * i / seg), at[2] + z)) for i in range(seg)] for z, r in rows]
        for a, b in zip(rings, rings[1:]):
            for i in range(seg): k = (i + 1) % seg; s.face([a[i], a[k], b[k], b[i]], mat, ao)
        if close: s.face(rings[-1], mat, ao)
    def build(s, name, smooth=False):
        order = sorted(range(len(s.f)), key=lambda i: s.m[i]); at = np.cumsum([0] + [len(q) for q in s.f]).tolist()   # Unity numbers the parts in the order in which they appear
        s.uv = [s.uv[k] for i in order for k in range(at[i], at[i + 1])]; s.ao = [s.ao[k] for i in order for k in range(at[i], at[i + 1])]; s.f = [s.f[i] for i in order]; s.m = [s.m[i] for i in order]
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); [me.materials.append(m) for m in MATS]; me.polygons.foreach_set('material_index', s.m)
        me.uv_layers.new(name='UV').data.foreach_set('uv', [k for u in s.uv for k in u]); me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color', [k for a in s.ao for k in (0, a, 1, 1)])
        o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
        used = sorted(set(s.m)); keep = {m: i for i, m in enumerate(used)}                   # only the materials that are used
        me.materials.clear(); [me.materials.append(MATS[m]) for m in used]; me.polygons.foreach_set('material_index', [keep[m] for m in s.m]); me.update()
        if smooth: me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); w = o.modifiers.new('w', 'WELD'); w.merge_threshold = .001
        o['slots'] = ' '.join(MATS[m].name for m in used); return o


def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)

def export(objs, name):
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'), use_selection=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y', use_mesh_modifiers=True, colors_type='LINEAR', bake_space_transform=True)
    for o in objs: print('REPORT', name, o.name, tris(o), 'triangles', o['slots'])


# ------------------------------------------------------------------ house
W, D, FLOOR, EAVE, RIDGE, T = 7.5, 6.0, 2.35, 4.75, 6.75, .48
DOOR = (0., 1.12, .12, 2.02)                                              # middle, width, sill, top
GOTH = [(-2.45, .98, .06, 1.52), (2.45, .98, .06, 1.52)]
WINDOWS = {'A': [(-2.35, 1.5, 3.0, 4.15), (0., 1.35, 2.62, 4.22), (2.35, 1.5, 3.0, 4.15)], 'B': [(-2.45, .85, 3.05, 4.0), (0., 1.9, 2.75, 4.2), (2.45, .85, 3.05, 4.0)]}

def holed(S, holes, y, x0, x1, z0, z1):
    """A front wall with holes, and the thick sides of each hole."""
    xs = sorted({x0, x1, *[h[0] - h[1] / 2 for h in holes], *[h[0] + h[1] / 2 for h in holes]}); zs = sorted({z0, z1, .5, *[h[2] for h in holes], *[h[3] for h in holes]}); shade = lambda z: .35 + .65 * min(1, max(0, z / .7)) if z < .7 else (1. if z < EAVE - .6 else .55)
    for a, b in zip(xs, xs[1:]):
        for c, d in zip(zs, zs[1:]):
            if any(h[0] - h[1] / 2 - 1e-4 <= a and b <= h[0] + h[1] / 2 + 1e-4 and h[2] - 1e-4 <= c and d <= h[3] + 1e-4 for h in holes): continue
            S.face([(a, y, c), (b, y, c), (b, y, d), (a, y, d)], STONE, [shade(c), shade(c), shade(d), shade(d)])
    for x, w, c, d in holes:
        a, b, k = x - w / 2, x + w / 2, y + T
        S.face([(a, y, c), (a, k, c), (a, k, d), (a, y, d)][::-1], STONE, .6); S.face([(b, y, c), (b, k, c), (b, k, d), (b, y, d)], STONE, .6); S.face([(a, y, c), (b, y, c), (b, k, c), (a, k, c)], STONE, .7); S.face([(a, y, d), (b, y, d), (b, k, d), (a, k, d)][::-1], WOOD, .4)

def room(S, x, w, c, d, deep):
    """What is seen through an open door: a dark room with clay walls."""
    a, b, y, k = x - w / 2 - .5, x + w / 2 + .5, T, T + deep; top = min(d + .15, FLOOR - .05) if c < 2 else d + .15
    for q, m in (([(a, y, c), (b, y, c), (b, k, c), (a, k, c)], CLAY), ([(a, k, c), (b, k, c), (b, k, top), (a, k, top)], DARK), ([(a, y, c), (a, k, c), (a, k, top), (a, y, top)][::1], DARK), ([(b, k, c), (b, y, c), (b, y, top), (b, k, top)], DARK), ([(a, k, top), (b, k, top), (b, y, top), (a, y, top)], DARK)): S.face(q, m, .25)
    for p, q in ((a, x - w / 2), (x + w / 2, b)): S.face([(q, y + .001, c), (p, y + .001, c), (p, y + .001, top), (q, y + .001, top)], DARK, .2)

HALL, BACK, CEIL = 1.3, 2.6, 2.27                                        # half width of the passage, where the wide room begins, ceiling

def dwelling(S):
    """The room of the family: a passage between the two byres, then a wide room with hearth, jars, chest and bedding."""
    c, x1, y1 = DOOR[2], W / 2 - .45, D - .45; wall = lambda p, q, ao=.5: S.face([(*p, c), (*q, c), (*q, CEIL), (*p, CEIL)], CLAY, [ao * .7, ao * .7, ao, ao])
    wall((-HALL, T), (-HALL, BACK)); wall((-HALL, BACK), (-x1, BACK), .4); wall((-x1, BACK), (-x1, y1)); wall((-x1, y1), (x1, y1), .62); wall((x1, y1), (x1, BACK)); wall((x1, BACK), (HALL, BACK), .4); wall((HALL, BACK), (HALL, T))
    wall((-DOOR[1] / 2, T + .001), (-HALL, T + .001), .4); wall((HALL, T + .001), (DOOR[1] / 2, T + .001), .4); S.face([(-DOOR[1] / 2, T, DOOR[3]), (-DOOR[1] / 2, T, CEIL), (DOOR[1] / 2, T, CEIL), (DOOR[1] / 2, T, DOOR[3])], CLAY, .4)
    for a, b, y0, y2 in ((-HALL, HALL, T, BACK), (-x1, x1, BACK, y1)): S.face([(a, y0, c), (b, y0, c), (b, y2, c), (a, y2, c)], CLAY, .55); S.face([(a, y0, CEIL), (a, y2, CEIL), (b, y2, CEIL), (b, y0, CEIL)], WOOD, .3)
    for i in range(9): x = -x1 + .3 + i * (2 * x1 - .6) / 8; S.box((x - .06, BACK, CEIL - .13), (x + .06, y1, CEIL), WOOD, .4, skip='+z')
    r = random.Random(6)                                                  # hearth with a pot, on the right
    S.box((2.05, 4.55, c), (2.95, 5.35, c + .16), CLAY, .6); S.box((2.1, 5.05, c + .16), (2.3, 5.3, c + .42), CLAY, .6); S.box((2.7, 5.05, c + .16), (2.9, 5.3, c + .42), CLAY, .6); S.tube([(0, .1), (.05, .19), (.16, .2), (.22, .12), (.25, .14)], 10, DARK, (2.5, 5.15, c + .36), 1., True)
    for x, y, q in ((-2.75, 5.05, 1.), (-2.15, 5.12, .8), (-2.85, 4.4, .7)): S.tube([(0, .20 * q), (.12 * q, .30 * q), (.5 * q, .33 * q), (.8 * q, .22 * q), (.84 * q, .16 * q), (.9 * q, .18 * q)], 12, CLAY, (x, y, c), .8, True)  # grain jars
    S.box((-.9, 4.95, c), (.35, 5.45, c + .5), WOOD, .6, turn=True); S.box((-.95, 4.9, c + .5), (.4, 5.5, c + .56), WOOD, .75)                                    # chest
    for i in range(3): S.box((-3.0 + i * .06, 2.85 + i * .05, c + i * .05), (-1.7 - i * .05, 3.95 - i * .06, c + .05 + i * .05), CLAY, .85 - .15 * i, shift=(r.random(), r.random()))   # bedding on the floor
    S.box((1.0, 5.36, 1.45), (3.1, 5.55, 1.5), WOOD, .7); [S.tube([(0, .05), (.05, .1), (.13, .1), (.17, .05), (.19, .07)], 8, DARK, (1.3 + i * .42, 5.45, 1.5), 1., True) for i in range(4)]
    for s in (-1, 1): S.box((HALL + .9 + s * .24, 2.66, c), (HALL + .96 + s * .24, 2.76, CEIL), WOOD, .6, turn=True)                                            # ladder to the upper floor
    for i in range(6): S.box((HALL + .66, 2.68, c + .3 + i * .32), (HALL + 1.2, 2.74, c + .35 + i * .32), WOOD, .65)

def solid(kind):
    """What stops a walker. The way through the door is open; the door itself is another part."""
    S = Shape(); w, c = W / 2, DOOR[2]; h = DOOR[1] / 2; b = lambda lo, hi: S.box(lo, hi, STONE)
    b((-w, 0, -1.2), (-h, T, EAVE)); b((h, 0, -1.2), (w, T, EAVE)); b((-h, 0, DOOR[3]), (h, T, EAVE)); b((-w, 0, -1.2), (w, D, c)); b((-w, T, c), (-HALL, BACK, 2.3)); b((HALL, T, c), (w, BACK, 2.3))
    b((-w, T, c), (-w + .45, D, EAVE)); b((w - .45, T, c), (w, D, EAVE)); b((-w, D - .45, c), (w, D, EAVE)); b((-w, T, CEIL), (w, D, 2.6)); b((-1, -.62, -.4), (1, 0, c)); b((-1.3, -.98, -.4), (1.3, -.62, -.03))
    b((2.05, 4.55, c), (2.95, 5.35, c + .5)); b((-3.2, 4.1, c), (-1.85, 5.5, c + .8)); b((-.95, 4.9, c), (.4, 5.5, c + .56)); b((HALL + .6, 2.6, c), (HALL + 1.26, 2.8, CEIL))
    rise = RIDGE - EAVE + .28; e = RIDGE - rise
    for q in ([(-w, -.55, e), (w, -.55, e), (w, D / 2, RIDGE + .09), (-w, D / 2, RIDGE + .09)], [(w, D + .4, e), (-w, D + .4, e), (-w, D / 2, RIDGE + .09), (w, D / 2, RIDGE + .09)]): S.face(q, STONE)
    return S.build(f'House{kind}_SOLID')

def frame(S, x, w, c, d, carved):
    t = .11 if not carved else .15; y0, y1 = -.05 if carved else .06, .2
    for a, b in ((x - w / 2 - .02, x - w / 2 + t), (x + w / 2 - t, x + w / 2 + .02)): S.box((a, y0, c), (b, y1, d), WOOD, .8, turn=True)
    S.box((x - w / 2 - .06, y0 - .02, d - t), (x + w / 2 + .06, y1, d + .05), WOOD, .8); S.box((x - w / 2 - .1, y0 - .06, c - .07), (x + w / 2 + .1, y1, c + .03), WOOD, .9)
    if carved:                                                            # steps of moulding over the door, as on Kumaon house fronts
        for i in range(3): e = .10 + i * .07; S.box((x - w / 2 - e, y0 - .02 - i * .03, d + .05 + i * .085), (x + w / 2 + e, .05, d + .05 + (i + 1) * .085), WOOD, .9 - i * .08)

def slates(S, r, x0, x1, thick=.035):
    """Real slabs, laid from the eave up, each over the one below."""
    for way in (-1, 1):
        y_e, y_r = (-.52, D / 2) if way < 0 else (D + .38, D / 2); run = abs(y_r - y_e); rise = RIDGE - EAVE + .28; L = math.hypot(run, rise); z_e = RIDGE - rise; ang = math.atan2(rise, run)
        base = Matrix.Translation((0, y_e, z_e)) @ (Matrix.Rotation(0, 4, 'X') if way < 0 else Matrix.Rotation(math.pi, 4, 'Z')) @ Matrix.Rotation(ang, 4, 'X')
        a, b = (x0, x1) if way < 0 else (-x1, -x0)
        S.box((a, .06, -.09), (b, L, -.03), WOOD, .35, M=base, skip='+y')
        rows = 8; step = L / rows
        for j in range(rows):
            x = a - r.uniform(0, .1)
            while x < b - .05:
                w = min(r.uniform(.42, .85), b + .06 - x); w = w if b - x - w > .2 else b + r.uniform(.0, .07) - x; e = r.uniform(-.05, .05)
                M = base @ Matrix.Translation((x + w / 2, j * step + e - .03, .012 + r.uniform(0, .012))) @ Matrix.Rotation(r.uniform(-.035, .035), 4, 'Z') @ Matrix.Rotation(-.055, 4, 'X')
                cut = r.uniform(.03, .09); h = step * 1.32; q = [(-w / 2 + .008, cut * r.random(), 0), (0, r.uniform(-.03, .02), 0), (w / 2 - .008, cut * r.random(), 0), (w / 2 - .008, h, 0), (-w / 2 + .008, h, 0)]; top = [M @ Vector((p[0], p[1], thick)) for p in q]; low = [M @ Vector(p) for p in q]; sh = (r.random(), r.random()); tone = r.uniform(.45, 1)
                S.face(top, SLATE, tone, shift=sh)
                for i, k in ((0, 1), (1, 2), (2, 3), (4, 0)): S.face([low[i], low[k], top[k], top[i]], SLATE, tone * .5, shift=sh)
                x += w
    for i in range(int((x1 - x0) / .6) + 1):                              # ridge stones
        x = x0 + i * .6; M = Matrix.Translation((x + .3, D / 2, RIDGE + .03)) @ Matrix.Rotation(r.uniform(-.06, .06), 4, 'Y') @ Matrix.Rotation(r.uniform(-.08, .08), 4, 'Z'); S.box((-.33, -.24, 0), (.33, .24, .06), SLATE, r.uniform(.6, 1), M=M, shift=(r.random(), r.random()))

def house(kind, seed):
    r = random.Random(seed); S = Shape(); w = W / 2; wins = WINDOWS[kind]; holes = [DOOR, *GOTH, *wins]; holed(S, holes, 0, -w, w, -1.2, EAVE)
    for x, turn in ((-w, 1), (w, 0)):                                     # end walls with the gable
        q = [(x, D, -1.2), (x, 0, -1.2), (x, 0, EAVE), (x, D / 2, RIDGE - .06), (x, D, EAVE)]; S.face(q if turn else q[::-1], STONE, [.4, .4, .8, .7, .8] if turn else [.8, .7, .8, .4, .4])
    S.face([(w, D, -1.2), (-w, D, -1.2), (-w, D, EAVE), (w, D, EAVE)], STONE, [.4, .4, .7, .7])
    for x in (-w, w):                                                     # corner stones stand out a little
        z = -.3; i = 0
        while z < EAVE - .3:
            h = r.uniform(.2, .32); a, b = (.62, .34) if i % 2 else (.36, .6); s = 1 if x < 0 else -1; x0, x1 = sorted((x - s * .035, x + s * a)); S.box((x0, -.035, z), (x1, b, z + h - .015), STONE, r.uniform(.65, 1), shift=(r.random(), r.random()), skip='+y' if a > b else ''); z += h; i += 1
    dwelling(S); [room(S, *g, 2.) for g in GOTH]; [room(S, *v, 1.2) for v in wins]
    frame(S, *DOOR, True); [frame(S, *g, False) for g in GOTH]
    S.box((-w, -.16, FLOOR - .02), (w, .02, FLOOR + .15), WOOD, .85)       # the long carved beam between the storeys
    for i in range(15): x = -w + .25 + i * (W - .5) / 14; S.box((x - .06, -.3, FLOOR - .15), (x + .06, 0, FLOOR - .02), WOOD, .6)
    for x, ww, c, d in wins:
        frame(S, x, ww, c, d, True); n = max(2, round(ww / .55))
        for i in range(1, n): cx = x - ww / 2 + ww * i / n; S.tube([(0, .055), (.10, .055), (.14, .035), (d - c - .3, .045), (d - c - .22, .06), (d - c - .12, .04)], 6, WOOD, (cx, .04, c + .02), .85, False)
        S.box((x - ww / 2 + .1, .10, c), (x + ww / 2 - .1, .13, c + (d - c) * .36), WOOD, .75, turn=True)  # low panel
    for i in range(9): x = -w + .3 + i * (W - .6) / 8; S.box((x - .05, -.42, EAVE - .24), (x + .05, .05, EAVE - .13), WOOD, .5)
    S.box((-1.0, -.62, -.4), (1.0, 0, .12), STONE, .8); S.box((-1.3, -.98, -.4), (1.3, -.62, -.03), STONE, .8)  # steps
    slates(S, r, -w - .02, w + .02); full = S.build(f'House{kind}_LOD0')
    L = Shape(); flat = [DOOR, *GOTH, *wins]; holed(L, [], 0, -w, w, -1.2, EAVE)
    for x, ww, c, d in flat: L.face([(x - ww / 2, -.03, c), (x + ww / 2, -.03, c), (x + ww / 2, -.03, d), (x - ww / 2, -.03, d)], WOOD, .3, turn=True)
    L.box((-w, -.16, FLOOR - .02), (w, .02, FLOOR + .15), WOOD, .8)
    for x, turn in ((-w, 1), (w, 0)): q = [(x, D, -1.2), (x, 0, -1.2), (x, 0, EAVE), (x, D / 2, RIDGE), (x, D, EAVE)]; L.face(q if turn else q[::-1], STONE, .7)
    L.face([(w, D, -1.2), (-w, D, -1.2), (-w, D, EAVE), (w, D, EAVE)], STONE, .6)
    rise = RIDGE - EAVE + .28; e = RIDGE - rise
    for q in ([(-w, -.55, e), (w, -.55, e), (w, D / 2, RIDGE + .09), (-w, D / 2, RIDGE + .09)], [(w, D + .4, e), (-w, D + .4, e), (-w, D / 2, RIDGE + .09), (w, D / 2, RIDGE + .09)], [(-w, 0, e + .2), (w, 0, e + .2), (w, -.55, e), (-w, -.55, e)]): L.face(q, SLATE, .8)
    return [full, L.build(f'House{kind}_LOD1'), solid(kind)]

def leaf(name, wide, tall, bars):
    """One door leaf. The hinge is at the origin, the leaf goes to +X, its front looks to -Y."""
    S = Shape(); n = 3
    for i in range(n): a, b = wide * i / n, wide * (i + 1) / n; S.box((a + .003, -.022 - .004 * (i % 2), .03), (b - .003, .022, tall - .02), WOOD, .75 + .12 * (i % 2), turn=True, shift=(.21 * i, .37 * i))
    for z in bars: S.box((.02, -.055, tall * z - .05), (wide - .02, -.02, tall * z + .05), WOOD, .9)
    S.box((wide - .13, -.075, tall * .52), (wide - .09, -.055, tall * .52 + .11), DARK, .9); return S.build(name)

# ------------------------------------------------------------------ other things
def spring():
    """A naula: a small covered stone basin at the spring."""
    r = random.Random(5); S = Shape(); w, d, h = 1.25, 1.9, 1.35
    S.box((-w, 0, -.6), (-w + .4, d, h), STONE, .8); S.box((w - .4, 0, -.6), (w, d, h), STONE, .8); S.box((-w, d - .35, -.6), (w, d, h), STONE, .6)
    S.box((-w - .12, -.12, h), (w + .12, .26, h + .2), STONE, .95, shift=(.3, .1)); S.box((-w + .4, .2, h - .02), (w - .4, d, h + .02), DARK, .3)
    for i in range(4): e = i * .30; S.box((-w - .3 + e, -.35 + e * .5, h + .2 + i * .13), (w + .3 - e, d + .25 - e * .5, h + .33 + i * .13), SLATE, .95 - i * .06, shift=(r.random(), r.random()))
    for i in range(3): S.box((-.86, .1 + i * .28, -.55), (.86, .1 + (i + 1) * .28, .02 - i * .17), STONE, .7 - i * .12)     # steps down to the water
    S.box((-1.9, -1.3, -.4), (1.9, 0, .03), STONE, .9); return S.build('Spring')

def straw():
    """Straw hangs in layers round the fork of a tree, above the reach of cattle. Parts: Dark (the shaded inside), Wheat (the stalks)."""
    r = random.Random(8); v, f, uv, col, mi = [], [], [], [], []
    seg = 12; rows = [(.1, .45), (.9, .85), (1.7, .6), (2.45, .08)]
    for z, q in rows: v += [(q * math.cos(2 * math.pi * i / seg), q * math.sin(2 * math.pi * i / seg), z) for i in range(seg)]
    for j in range(3):
        for i in range(seg): k = (i + 1) % seg; f.append((j * seg + i, j * seg + k, (j + 1) * seg + k, (j + 1) * seg + i)); uv += [(.1 * i, .3 * j)] * 4; col += [(0, .5)] * 4; mi.append(0)
    for z, q, n, tall, out in ((.95, .95, 22, 1.05, .10), (1.35, .98, 22, 1.0, .20), (1.75, .84, 20, 1.0, .30), (2.15, .62, 16, .95, .36), (2.5, .36, 12, .9, .38), (2.75, .12, 8, .8, .34)):
        for i in range(n):
            a = 2 * math.pi * i / n + r.uniform(-.12, .12); d = Vector((math.cos(a), math.sin(a), 0)); s = Vector((-d.y, d.x, 0)) * r.uniform(.22, .3); top = d * (q - out * .5) + Vector((0, 0, z + r.uniform(-.06, .06))); low = d * (q + out * r.uniform(.6, 1.1)) + Vector((0, 0, z - tall * r.uniform(.85, 1.1))); b = len(v)
            v += [low - s, low + s, top + s * .8, top - s * .8]; f.append((b, b + 1, b + 2, b + 3)); u = r.uniform(0, .25); uv += [(u, .66), (u + .25, .66), (u + .25, .02), (u, .02)]; col += [(0, .75), (0, .75), (0, 1), (0, 1)]; mi.append(1)
    me = bpy.data.meshes.new('Straw'); me.from_pydata([tuple(q) for q in v], [], f); me.materials.append(MATS[DARK]); me.materials.append(MATS[CLAY]); me.polygons.foreach_set('material_index', mi)
    me.uv_layers.new(name='UV').data.foreach_set('uv', [k for u in uv for k in u]); me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color', [k for c in col for k in (c[0], c[1], 1, 1)])
    n = []; [n.extend([tuple((Vector((me.polygons[p.index].center.x, me.polygons[p.index].center.y, .5))).normalized())] * 4) for p in me.polygons]; me.normals_split_custom_set(n)
    o = bpy.data.objects.new('Straw', me); bpy.context.scene.collection.objects.link(o); o['slots'] = 'Dark Wheat'; return o

def pot():
    S = Shape(); S.tube([(0, .05), (.02, .10), (.09, .165), (.17, .175), (.24, .13), (.275, .07), (.30, .065), (.33, .095), (.335, .085), (.29, .05)], 14, DARK); return S.build('Pot', True)

def hearth():
    r = random.Random(4); S = Shape()
    for i in range(9): a = 2 * math.pi * i / 9; M = Matrix.Translation((math.cos(a) * .46, math.sin(a) * .46, .06)) @ Matrix.Rotation(a + r.uniform(-.3, .3), 4, 'Z') @ Matrix.Rotation(r.uniform(-.2, .2), 4, 'X'); S.box((-.1, -.15, -.12), (.1, .15, r.uniform(.05, .13)), STONE, r.uniform(.4, .8), M=M, shift=(r.random(), r.random()))
    for i in range(6): a = i * 1.05 + .3; M = Matrix.Rotation(a, 4, 'Z') @ Matrix.Translation((.02, 0, .08)) @ Matrix.Rotation(-.33, 4, 'Y'); S.box((0, -.03, -.03), (.42, .03, .03), WOOD, .35, M=M, turn=True)
    return S.build('Hearth')

def sickle():
    """Held by the grip at the origin, the blade goes to +X and bends back."""
    S = Shape(); S.box((-.07, -.014, -.014), (.06, .014, .014), WOOD, .9); p = [(.06 + .13 * math.sin(a), .13 - .13 * math.cos(a)) for a in np.linspace(0, 3.5, 11)]
    for i in range(10): w = .013 * (1 - i / 12); (a, b), (c, d) = p[i], p[i + 1]; S.box((0, 0, 0), (0, 0, 0), DARK) if False else None; q = [(a, b - w, .003), (c, d - w, .003), (c, d + w, .003), (a, b + w, .003)]; S.face(q, DARK); S.face([(x, y, -.003) for x, y, _ in q][::-1], DARK)
    return S.build('Sickle')

# ------------------------------------------------------------------ wheat
def wheat_card():
    n, h = 1024, 512; px = np.zeros((h, n, 4), np.float32); px[..., :3] = (.50, .40, .20); y, x = np.mgrid[0:h, 0:n]; x = (x + .5) / h; y = (y + .5) / h; r = random.Random(12)
    def line(a, b, w0, w1, col, bend=0.):
        a, b = np.array(a), np.array(b); d = b - a; L = np.hypot(*d); d = d / L; u = ((x - a[0]) * d[0] + (y - a[1]) * d[1]) / L; v = -(x - a[0]) * d[1] + (y - a[1]) * d[0] - bend * L * np.sin(np.pi * np.clip(u, 0, 1)); w = w0 + (w1 - w0) * np.clip(u, 0, 1); m = (u > 0) & (u < 1) & (np.abs(v) < w); px[m, :3] = np.array(col) * (.75 + .3 * np.clip(u[m] + v[m] / np.maximum(w[m], 1e-6) * .3, 0, 1))[:, None]; px[m, 3] = 1
    for i in range(62):                                                   # left half: ripe wheat
        a = r.uniform(.03, .97); lean = r.gauss(0, .05); top = r.uniform(.70, .86); g = r.random(); straw_ = np.array((.60, .47, .22)) * (1 - g) + np.array((.70, .58, .32)) * g; b = np.clip(a + lean, .03, .97); line((a, -.02), (b, top), .0042, .003, straw_)
        if r.random() < .5: z = r.uniform(.2, .5); p = (a + (b - a) * z / top, z); line(p, (p[0] + r.uniform(-.1, .1), z + r.uniform(.05, .2)), .006, .001, straw_ * .8, .15)
        tip = np.array((np.clip(b + lean * .5 + r.gauss(0, .015), .03, .97), top + .11)); ear = np.array((.63, .50, .27)) * r.uniform(.85, 1.1)
        for k in range(7):
            q = np.array((b, top - .01)) + (tip - np.array((b, top - .01))) * k / 7
            for s in (-1, 1): line(q, q + np.array((s * .011, .024)), .0055, .003, ear)
        for k in range(5): line(tip - (0, .03), tip + (r.uniform(-.025, .025), .05), .0012, .0008, ear * 1.1)
    for i in range(120): a = r.uniform(1.03, 1.97); line((a, -.02), (a + r.gauss(0, .02), r.uniform(.10, .19)), .004, .0035, np.array((.62, .50, .27)) * r.uniform(.8, 1.1))   # right half: stubble
    px = px[:, :, :]; im = bpy.data.images.new('wheat', n, h, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(np.clip(px, 0, 1).ravel()); im.filepath_raw = os.path.join(OUT, 'wheat.png'); im.file_format = 'PNG'; im.save()

def patch(name, count, half, tall, wide, seed, stub=False):
    """Crossed cards on one square of 2*half metres. Red is the wind, green the shade at the foot."""
    r = random.Random(seed); v, f, uv, col = [], [], [], []; side = math.ceil(math.sqrt(count))
    for i in range(count):
        cx = (-1 + (2 * (i % side) + 1) / side) * half + r.uniform(-.06, .06); cy = (-1 + (2 * (i // side) + 1) / side) * half + r.uniform(-.06, .06); a = r.uniform(0, math.pi); d = Vector((math.cos(a), math.sin(a), 0)) * wide / 2; h = tall * r.uniform(.9, 1.1); c = Vector((cx, cy, -.03)); lean = Vector((r.uniform(-.05, .05), r.uniform(-.05, .05), h)); b = len(v)
        v += [c - d, c + d, c + d + lean, c - d + lean]; f.append((b, b + 1, b + 2, b + 3)); o, t = (.5, .42) if stub else (0, 1); u0 = r.uniform(0, max(0, .5 - .5 * min(1, wide / tall))); u1 = u0 + .5 * min(1, wide / tall) if not stub else .5; u0 = 0 if stub else u0
        uv += [(o + u0, 0), (o + u1, 0), (o + u1, t), (o + u0, t)]; col += [(0, .25), (0, .25), (1, 1), (1, 1)]
    me = bpy.data.meshes.new(name); me.from_pydata(v, [], f); me.materials.append(MATS[0]); me.uv_layers.new(name='UV').data.foreach_set('uv', [k for u in uv for k in u]); me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color', [k for c in col for k in (c[0], c[1], 1, 1)])
    me.normals_split_custom_set([(0, 0, 1)] * len(me.loops)); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o['slots'] = 'Wheat'; return o

def sheaf():
    """Cut wheat, bound and laid down along X."""
    r = random.Random(3); v, f, uv, col = [], [], [], []
    for i in range(9):
        a = math.pi * i / 9 + r.uniform(-.1, .1); s = Vector((0, math.cos(a), math.sin(a))); b = len(v); lift = Vector((0, 0, .10))
        v += [Vector((-.42, 0, 0)) - s * .17 + lift, Vector((-.42, 0, 0)) + s * .17 + lift, Vector((.48, 0, .02)) + s * .24 + lift, Vector((.48, 0, .02)) - s * .24 + lift]; f.append((b, b + 1, b + 2, b + 3)); uv += [(0, 0), (.42, 0), (.42, 1), (0, 1)]; col += [(0, .6), (0, .6), (0, 1), (0, 1)]
    me = bpy.data.meshes.new('Sheaf'); me.from_pydata(v, [], f); me.materials.append(MATS[0]); me.uv_layers.new(name='UV').data.foreach_set('uv', [k for u in uv for k in u]); me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color', [k for c in col for k in (c[0], c[1], 1, 1)])
    me.normals_split_custom_set([(0, 0, 1)] * len(me.loops)); o = bpy.data.objects.new('Sheaf', me); bpy.context.scene.collection.objects.link(o); o['slots'] = 'Wheat'; return o


A, B = house('A', 1), house('B', 2)
export(A, 'HouseA'); export(B, 'HouseB')
leaves = [leaf('DoorLeaf', DOOR[1] / 2 - .12, DOOR[3] - DOOR[2] - .13, (.16, .5, .86)), leaf('GothLeaf', GOTH[0][1] - .2, GOTH[0][3] - GOTH[0][2] - .1, (.2, .8))]
export([leaves[0]], 'DoorLeaf'); export([leaves[1]], 'GothLeaf')
things = {'Spring': spring(), 'Straw': straw(), 'Pot': pot(), 'Hearth': hearth(), 'Sickle': sickle()}
for n, o in things.items(): export([o], n)
wheat_card(); wheat = [patch('Wheat_LOD0', 12, .5, .92, .62, 1), patch('Wheat_LOD1', 5, .5, .92, .92, 2)]; export(wheat, 'Wheat'); stub = patch('Stubble', 6, .5, .40, .62, 3, True); export([stub], 'Stubble'); sh = sheaf(); export([sh], 'Sheaf')

if ARGS:
    os.makedirs(ARGS[0], exist_ok=True); HAVEN = os.path.join(ASSETS, 'ThirdParty', 'PolyHaven')
    def look(mat, pic, tint=1.):
        mat.use_nodes = True; t = mat.node_tree; bs = t.nodes['Principled BSDF']; bs.inputs['Roughness'].default_value = .9
        if not pic: bs.inputs['Base Color'].default_value = (.03, .025, .02, 1); return
        i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(pic); mx = t.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; mx.inputs[7].default_value = (tint, tint, tint, 1); t.links.new(i.outputs[0], mx.inputs[6]); t.links.new(mx.outputs[2], bs.inputs['Base Color']); return i, bs, t
    look(MATS[0], f'{HAVEN}/castle_wall_slates/castle_wall_slates_diff_1k.jpg'); look(MATS[1], f'{HAVEN}/mossy_rock/mossy_rock_Diffuse.jpg', .8); look(MATS[2], f'{HAVEN}/weathered_planks/weathered_planks_diff_1k.jpg'); look(MATS[3], f'{HAVEN}/clay_plaster/clay_plaster_diff_1k.jpg'); look(MATS[4], None)
    wm = bpy.data.materials.new('W'); i, bs, t = look(wm, os.path.join(OUT, 'wheat.png')); t.links.new(i.outputs[1], bs.inputs['Alpha'])
    for o in (*wheat, stub, sh): o.data.materials[0] = wm; o.location = (3 + 1.1 * (*wheat, stub, sh).index(o), -4.5, 0)
    for o in (*A[1:], *B[1:]): o.location = (0, 40, 0)
    B[0].location = (W, 0, 0)
    for k, s in ((0, 1), (1, -1)):
        o = leaves[0].copy(); o.location = (s * -(DOOR[1] / 2 - .12), .12, DOOR[2]); o.scale = (s, 1, 1); o.rotation_euler = (0, 0, -s * .5); bpy.context.scene.collection.objects.link(o)
    leaves[1].location = (GOTH[0][0] - GOTH[0][1] / 2 + .1, .14, .08); leaves[0].location = (0, 60, 0)
    for n, p in {'Spring': (-6.5, -2, .2), 'Straw': (-6, 5, 1), 'Pot': (1.6, -1.6, 0), 'Hearth': (-1, -3.6, 0), 'Sickle': (.4, -4.6, .3)}.items(): things[n].location = p
    g = bpy.data.meshes.new('g'); g.from_pydata([(-30, -30, -.05), (40, -30, -.05), (40, 30, -.05), (-30, 30, -.05)], [], [(0, 1, 2, 3)]); g.materials.append(MATS[3]); bpy.context.scene.collection.objects.link(bpy.data.objects.new('g', g))
    s = bpy.context.scene; s.render.engine = 'BLENDER_EEVEE_NEXT'; s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; s.world.node_tree.nodes['Background'].inputs[0].default_value = (.55, .65, .8, 1); s.view_settings.view_transform = 'Standard'; s.eevee.taa_render_samples = 16
    sun = bpy.data.lights.new('s', 'SUN'); sun.energy = 3; so = bpy.data.objects.new('s', sun); so.rotation_euler = (.75, .15, .5); s.collection.objects.link(so); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam; s.render.resolution_x, s.render.resolution_y = 1200, 750
    for n, at, to, lens in (('a', (-6, -11, 3.2), (2.6, 0, 2.6), 28), ('b', (1.6, -4.2, 1.6), (0, 0, 1.5), 24), ('c', (4.6, -7.6, 1.5), (4.6, -4.5, .5), 28), ('d', (-6, -7, 2), (-6.4, 0, 1.3), 28), ('e', (.2, .7, 1.75), (.3, 5, 1.0), 16)):
        cam.location = at; cam.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens; s.render.filepath = os.path.join(ARGS[0], f'v_{n}.jpg'); s.render.image_settings.file_format = 'JPEG'; bpy.ops.render.render(write_still=True)
