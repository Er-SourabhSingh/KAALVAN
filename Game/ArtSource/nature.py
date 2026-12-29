"""Plants and rocks for the gorge (SPEC-20, R-20.03).

Run:  blender -b --factory-startup -P nature.py -- <Poly Haven download folder> <work folder> cards|oak|pine|grass|rocks
cards: leaf, needle and grass pictures, painted by us. Run this first.
oak, pine: trees made by us, with far-away picture cards.
grass: made by us. rocks: fern, rocks and branches from Poly Haven (CC0), reduced for phones.
"""
import bpy, bmesh, math, os, random, shutil, sys
import numpy as np
from mathutils import Vector, Matrix, Quaternion

SRC, WORK, WHAT = [os.path.abspath(a) if i < 2 else a for i, a in enumerate(sys.argv[sys.argv.index('--') + 1:][:3])]
ASSETS = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets'))
OURS, THEIRS = os.path.join(ASSETS, '_Project', 'Art', 'Nature'), os.path.join(ASSETS, 'ThirdParty', 'PolyHaven')
for d in (OURS, THEIRS, WORK): os.makedirs(d, exist_ok=True)
Z = Vector((0, 0, 1))

def clear(): bpy.ops.wm.read_factory_settings(use_empty=True)

def save_png(name, rgba, folder=OURS):
    h, w = rgba.shape[:2]; im = bpy.data.images.new(name, w, h, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'
    im.pixels.foreach_set(np.clip(rgba, 0, 1).astype(np.float32).ravel()); im.filepath_raw = os.path.join(folder, name + '.png'); im.file_format = 'PNG'; im.save(); return im

# ------------------------------------------------------------------ leaf pictures
class Card:
    """A small painter: draws tapered leaves and stems, back to front."""
    def __init__(s, w, h, base):
        s.n, s.h = w, h; s.px = np.zeros((h, w, 4), np.float32); s.px[..., :3] = base; y, x = np.mgrid[0:h, 0:w]; s.x, s.y = (x + .5) / h, (y + .5) / h
    def leaf(s, a, b, width, colour, rib=.8, teeth=0., bend=0.):
        a, b = np.array(a), np.array(b); d = b - a; L = np.hypot(*d); d = d / L
        u = ((s.x - a[0]) * d[0] + (s.y - a[1]) * d[1]) / L; v = (-(s.x - a[0]) * d[1] + (s.y - a[1]) * d[0]) - bend * L * np.sin(np.pi * np.clip(u, 0, 1))
        w = width * np.sin(np.pi * np.clip(u, 0, 1) ** .8) ** .8 * (1 + teeth * np.sign(np.sin(u * 70)) * .5); m = (u > 0) & (u < 1) & (np.abs(v) < w)
        k = np.abs(v) / np.maximum(w, 1e-6); shade = (rib + (1 - rib) * np.clip(k * 6, 0, 1)) * (1 - .14 * (v > 0)) * (.9 + .1 * np.cos(k * 3 + u * 40))
        s.px[m, :3] = (np.array(colour)[None] * shade[m][:, None]); s.px[m, 3] = 1
    def stem(s, a, b, w0, w1, colour):
        a, b = np.array(a), np.array(b); d = b - a; L = np.hypot(*d); d = d / L; u = ((s.x - a[0]) * d[0] + (s.y - a[1]) * d[1]) / L; v = np.abs(-(s.x - a[0]) * d[1] + (s.y - a[1]) * d[0])
        m = (u > 0) & (u < 1) & (v < w0 + (w1 - w0) * u); s.px[m, :3] = np.array(colour) * (.8 + .4 * u[m])[:, None]; s.px[m, 3] = 1

def oak_card():
    r = random.Random(3); c = Card(512, 512, (.16, .20, .10)); twigs = [((.5, .0), (.5, .86)), ((.5, .18), (.16, .55)), ((.5, .25), (.84, .62)), ((.5, .45), (.25, .86)), ((.5, .5), (.78, .92))]
    for a, b in twigs: c.stem(a, b, .008, .003, (.20, .15, .11))
    for a, b in twigs:
        a, b = np.array(a), np.array(b); d = (b - a) / np.hypot(*(b - a)); n = np.array([-d[1], d[0]])
        for i in range(9):
            t = .2 + .8 * i / 8; p = a + (b - a) * t; s = -1 if i % 2 else 1; q = d * r.uniform(.4, .9) + n * s * r.uniform(.6, 1.) * (1 if i < 8 else .1); q /= np.hypot(*q)
            g = r.random(); col = np.array((.135, .195, .085)) * (1 - g) + np.array((.23, .28, .125)) * g
            if r.random() < .16: col = np.array((.40, .43, .34))                      # the pale underside of banj leaves
            if r.random() < .05: col = np.array((.34, .23, .11))
            c.leaf(p, p + q * r.uniform(.15, .20), r.uniform(.026, .034), col, teeth=.16, bend=r.uniform(-.08, .08))
    return save_png('oak_leaves', c.px)

def pine_card():
    r = random.Random(5); c = Card(512, 512, (.17, .23, .10)); c.stem((.5, .0), (.5, .5), .013, .010, (.25, .16, .10))
    for i in range(230):
        t = r.uniform(.12, .5); an = r.gauss(0, 1.0); L = r.uniform(.34, .48); p = np.array((.5, t)); q = p + np.array((math.sin(an), math.cos(an) * .85 - .12)) * L; g = r.random()
        c.leaf(p, q, .0042, np.array((.15, .22, .085)) * (1 - g) + np.array((.33, .40, .17)) * g, rib=1, bend=r.uniform(-.1, .1))
    return save_png('pine_needles', c.px)

def grass_card():
    r = random.Random(9); c = Card(1024, 512, (.42, .37, .20))
    for i in range(150):
        x = r.uniform(.1, 1.9); L = r.uniform(.45, .97); lean = r.gauss(0, .16); g = r.random(); col = np.array((.36, .33, .15)) * (1 - g) + np.array((.60, .53, .32)) * g
        if r.random() < .3: col = np.array((.27, .32, .13))
        c.leaf((x, -.03), (x + lean, L), r.uniform(.006, .011), col, rib=.85, bend=lean * .5)
        if r.random() < .22: c.leaf((x + lean * .9, L * .84), (x + lean * 1.08, min(.995, L * 1.05)), .013, np.array((.50, .40, .24)), rib=.9, teeth=.4)
    return save_png('grass_blades', c.px)

# ------------------------------------------------------------------ meshes
class Plant:
    """Collects bark tubes (material 0) and leaf cards (material 1), with wind strength in the vertex colour."""
    def __init__(s): s.v, s.f, s.uv, s.mat, s.nor, s.sway = [], [], [], [], [], []
    def tube(s, pts, radii, sides, vscale=.5):
        base = len(s.v); run = 0; side = Vector((1, 0, 0))
        for i, (p, r) in enumerate(zip(pts, radii)):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); side = (side - d * side.dot(d)); side = side.normalized() if side.length > 1e-3 else d.orthogonal().normalized(); up = d.cross(side); run += (p - pts[i - 1]).length if i else 0
            for k in range(sides + 1):
                a = 2 * math.pi * k / sides; n = side * math.cos(a) + up * math.sin(a); s.v.append(p + n * r); s.nor.append(n); s.uv.append((k / sides * max(1, round(radii[0] * 5)), run * vscale)); s.sway.append(min(1, max(0, (p.z - 2) / 14)) * .35)
        for i in range(len(pts) - 1):
            for k in range(sides): a = base + i * (sides + 1) + k; s.f.append((a, a + 1, a + sides + 2, a + sides + 1)); s.mat.append(0)
    def card(s, p, up, face, w, h, centre, u0=0, u1=1, sway=1., keep=.35):
        side = up.cross(face).normalized(); b = len(s.v)
        for x, y in ((-.5, 0), (.5, 0), (.5, 1), (-.5, 1)):
            q = p + side * x * w + up * y * h; s.v.append(q); s.nor.append(((q - centre).normalized() * (1 - keep) + face * keep).normalized() if centre is not None else Z); s.uv.append((u0 + (x + .5) * (u1 - u0), y)); s.sway.append(sway * (.5 + .5 * y))
        s.f.append((b, b + 1, b + 2, b + 3)); s.mat.append(1)
    def build(s, name, mats):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); me.uv_layers.new(name='UV'); li = [i for f in s.f for i in f]; me.uv_layers[0].data.foreach_set('uv', [c for i in li for c in s.uv[i]])
        for m in mats: me.materials.append(m)
        me.polygons.foreach_set('material_index', s.mat if len(mats) > 1 else [0] * len(s.f)); me.polygons.foreach_set('use_smooth', [True] * len(s.f)); col = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); col.data.foreach_set('color', [c for i in li for c in (s.sway[i], 1, 1, 1)])
        me.normals_split_custom_set([s.nor[i] for i in li]); ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob); return ob

def grow_oak(seed, level):
    """Banj oak: short leaning trunk, wide uneven crown. level 0 = near, 1 = middle."""
    r = random.Random(seed); P = Plant(); tips = []; sides = [(9, 6, 4), (6, 4, 0)][level]; H = r.uniform(8.5, 11)
    def limb(p, d, L, rad, depth):
        n = 5 if depth < 2 else 3; pts, rs = [p.copy()], [rad]; q = p.copy(); e = d.copy()
        for i in range(n):
            e = (e + Vector((r.gauss(0, .17), r.gauss(0, .17), r.gauss(.05, .09)))).normalized(); q = q + e * (L / n); pts.append(q.copy()); rs.append(rad * (1 - .68 * (i + 1) / n) if depth else rad * (1 - .45 * (i + 1) / n))
        if sides[min(depth, 2)]: P.tube(pts, rs, sides[min(depth, 2)])
        if depth == 2: tips.extend((pts[i], (pts[i] - pts[i - 1]).normalized()) for i in range(1, n + 1)); return
        kids = 7 if depth == 0 else 5
        for k in range(kids):
            t = (.42 + .58 * k / (kids - 1)) if depth == 0 else (.3 + .7 * k / (kids - 1)); j = min(n - 1, int(t * n)); base = pts[j].lerp(pts[j + 1], t * n - j); az = k * 2.4 + r.uniform(-.4, .4); out = (e.orthogonal().normalized()); out.rotate(Quaternion(e, az))
            nd = (out * r.uniform(.8, 1.1) + e * (.45 if depth == 0 else .6) + Z * .22).normalized(); limb(base, nd, L * r.uniform(.42, .60) * (1.15 - .35 * t if depth == 0 else 1), rs[j] * .55, depth + 1)
    flare = [Vector((0, 0, -.5)), Vector((0, 0, .0)), Vector((0, 0, .35))]; P.tube(flare, [.52, .42, .31], sides[0]); limb(Vector((0, 0, .3)), Vector((r.uniform(-.2, .2), r.uniform(-.2, .2), 1)).normalized(), H * .72, .31, 0)
    c = sum((t[0] for t in tips), Vector()) / len(tips) - Z * 1.0; per, size = (7, .82) if level == 0 else (2, 1.45)
    for p, d in tips:
        for k in range(per):
            v = Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(.25, .7))).normalized(); up = (v + d * .5).normalized(); f = Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(.6, .6))); f = (f - up * f.dot(up)).normalized(); s = size * r.uniform(.8, 1.2); P.card(p + v * .22 - up * .15, up, f, s, s, c)
    return P

def grow_pine(seed, level):
    """Chir pine: tall bare trunk, branches turned up at the ends, tufts of long needles."""
    r = random.Random(seed); P = Plant(); H = r.uniform(17, 21); bend = Vector((r.uniform(-.5, .5), r.uniform(-.5, .5), 0)); at = lambda t: Vector((0, 0, H * t)) + bend * t * t; sides = 9 if level == 0 else 6
    P.tube([Vector((0, 0, -.5))] + [at(t) for t in (0, .03, .25, .5, .75, .9, 1)], [.44, .36, .30, .25, .19, .11, .06, .02], sides, .35); tips = []
    for k in range(26):
        t = .42 + .56 * (k / 25) ** .85 + r.uniform(-.02, .02); az = k * 2.4 + r.uniform(-.7, .7); L = (4.0 * (1 - t) ** .6 + .6) * r.uniform(.55, 1.2); out = Vector((math.cos(az), math.sin(az), 0)); side = out.cross(Z); b = at(min(t, .99)); droop = r.uniform(-.12, .10)
        if r.random() < .12 and t < .6: L *= .35                       # broken and dead branches low on the trunk
        pts = [b, b + out * L * .45 + Z * L * droop, b + out * L * .8 + side * L * r.uniform(-.1, .1) + Z * L * (droop + .12), b + out * L + Z * L * (droop + .34)]
        if level == 0 or k % 2 == 0: P.tube(pts, [.07 * (1.3 - t), .05 * (1.3 - t), .03, .015], 4 if level == 0 else 3)
        for q in range(4 if level == 0 else 2):
            u = r.uniform(.45, .9); i = min(2, int(u * 3)); p = pts[i].lerp(pts[i + 1], u * 3 - i); w = side * (1 if q % 2 else -1); e = p + (w * r.uniform(.6, 1.1) + out * .5 + Z * r.uniform(.15, .55)) * L * .36 * (1.25 - u * .5)
            if level == 0: P.tube([p, p.lerp(e, .5) - Z * .04, e], [.028, .02, .012], 3)
            tips.append((e, (w * .5 + out * .5 + Z * .8).normalized()))
        tips.append((pts[3], (out * .7 + Z * .9).normalized())); tips.append((pts[2] + Z * .15, (out * .3 + Z).normalized()))
    tips.append((at(1), Z)); tips.append((at(.97), Z)); c = at(.66)
    for p, d in tips:
        big = r.uniform(.75, 1.25)
        for k in range(4 if level == 0 else 2):
            up = (d + Vector((r.gauss(0, .6), r.gauss(0, .6), r.gauss(0, .4)))).normalized(); f = Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, .5))); f = (f - up * f.dot(up)).normalized(); s = (1.15 if level == 0 else 1.75) * big * r.uniform(.8, 1.15); P.card(p - up * s * .22, up, f, s, s, c)
    return P

def materials(leaf, bark):
    out = []
    for n, path in (('Bark', bark), ('Leaves', leaf)):
        m = bpy.data.materials.new(n); m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(path, check_existing=True); b = m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .9; b.inputs['Specular IOR Level'].default_value = .1; m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
        if n == 'Leaves':
            g = m.node_tree.nodes.new('ShaderNodeMath'); g.operation = 'GREATER_THAN'; g.inputs[1].default_value = .4; m.node_tree.links.new(t.outputs[1], g.inputs[0]); m.node_tree.links.new(g.outputs[0], b.inputs['Alpha'])
        out.append(m)
    return out

def stage(res, height, width):
    sc = bpy.context.scene; sc.render.engine = 'BLENDER_EEVEE_NEXT'; sc.eevee.taa_render_samples = 24; sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .85
    s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.data.energy = .9; s.rotation_euler = (.5, .2, 0); sc.collection.objects.link(s); c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; c.data.type = 'ORTHO'; c.data.ortho_scale = max(height, width); sc.render.resolution_x, sc.render.resolution_y = res; return sc, c

def impostor(objs, kind):
    """Photographs each tree from two sides for the far-away cards. One atlas: a column per view."""
    tall = max(max(v.co.z for v in o.data.vertices) for o in objs) + .3; wide = tall / 2 if kind == 'pine' else tall; views = []
    for o in bpy.context.scene.objects: o.hide_render = True
    full_w = int(512 * wide / tall); col_w = min(full_w, 2048 // (2 * len(objs))); sc, cam = stage((col_w, 512), tall, wide); sc.render.pixel_aspect_x = full_w / col_w      # narrow columns keep the atlas small
    for o in objs:
        o.hide_render = False
        for a in (0, math.pi / 2):
            cam.location = Vector((math.sin(a) * 60, -math.cos(a) * 60, tall / 2 - .0)); cam.rotation_euler = (math.pi / 2, 0, a); f = os.path.join(WORK, f'imp_{o.name}_{a:.0f}.png'); sc.render.filepath = f; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(f); px = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(px); views.append(px.reshape(im.size[1], im.size[0], 4))
        o.hide_render = True
    A = np.concatenate(views, 1); m = A[..., 3] > .4; A[..., 3] = m; col = A[..., :3]; known = m.copy()
    for _ in range(12):
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)):
            q = np.roll(known, d, ax) & ~known; col[q] = np.roll(col, d, ax)[q]; known |= q
    col[~known] = col[m].mean(0); full = np.zeros((512, 1024 if A.shape[1] <= 1024 else 2048, 4), np.float32); full[..., :3] = col[m].mean(0); full[:, :A.shape[1]] = A; save_png(kind + '_far', full); return tall, wide, col_w / full.shape[1]

def far_cards(name, i, tall, wide, atlas, mat):
    P = Plant(); step = atlas
    for k in range(2):
        f = Vector((0, -1, 0)) if k == 0 else Vector((1, 0, 0)); P.card(Vector((0, 0, 0)), Z, f * 1.0, wide, tall, Vector((0, 0, tall * .3)), (i * 2 + k) * step, (i * 2 + k + 1) * step, .25, .5)
    return P.build(name, [mat])

def export(objs, path):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.hide_render = False; o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='OFF', colors_type='LINEAR', bake_anim=False)

tris = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons)

def cards(): clear(); oak_card(); pine_card(); grass_card()

def trees(only):
    for kind, fn, bark, leaf, seeds in (('oak', grow_oak, 'jolcham_oak_bark_01', 'oak_leaves', (2, 5, 11)), ('pine', grow_pine, 'pine_bark', 'pine_needles', (3, 8))):
        if kind != only: continue
        clear(); mats = materials(os.path.join(OURS, leaf + '.png'), os.path.join(SRC, bark, bark + '_Diffuse.jpg')); near = [fn(s, 0).build(f'{kind}{i}_LOD0', mats) for i, s in enumerate(seeds)]; mid = [fn(s, 1).build(f'{kind}{i}_LOD1', mats) for i, s in enumerate(seeds)]
        tall, wide, atlas = impostor(near, kind); fm = bpy.data.materials.new('Far'); far = [far_cards(f'{kind}{i}_LOD2', i, tall, wide, atlas, fm) for i in range(len(seeds))]
        for i in range(len(seeds)): export([near[i], mid[i], far[i]], os.path.join(OURS, f'{kind}{i}.fbx')); print('TREE', kind, i, 'tris', tris(near[i]), tris(mid[i]), tris(far[i]), 'height', round(tall, 1))

def grass():
    clear(); m = bpy.data.materials.new('Grass'); r = random.Random(1)
    for n, cards, h in (('grass_tall', 5, .62), ('grass_short', 4, .30)):
        P = Plant()
        for k in range(cards):
            a = math.pi * k / cards + r.uniform(-.2, .2); f = Vector((math.cos(a), math.sin(a), 0)); P.card(Vector((r.uniform(-.2, .2), r.uniform(-.2, .2), -.03)), (Z + f * r.uniform(-.2, .2)).normalized(), f, h * 1.7, h * r.uniform(.85, 1.15), None, .5 * (k % 2), .5 + .5 * (k % 2))
        for i in range(0, len(P.v), 4): P.sway[i] = P.sway[i + 1] = 0; P.sway[i + 2] = P.sway[i + 3] = 1
        o = P.build(n, [m]); export([o], os.path.join(OURS, n + '.fbx')); print('GRASS', n, tris(o))

def weld(me):
    """glTF cuts the mesh at every texture seam; joined again, it can be reduced without holes."""
    if me.has_custom_normals: me.attributes.remove(me.attributes['custom_normal'])
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(me); bm.free(); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))

def rocks():
    for a, ratio, split in (('fern_02', (.55, .16), True), ('boulder_01', (.022, .005), False), ('rock_07', (.055, .012), False), ('rock_moss_set_01', (.05, .012), True), ('dry_branches_medium_01', (.10, .03), True)):
        clear(); bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, a, a + '.gltf')); src = [o for o in bpy.context.scene.objects if o.type == 'MESH']; dst = os.path.join(THEIRS, a); os.makedirs(dst, exist_ok=True); names = []
        for i, o in enumerate(sorted(src, key=lambda q: q.name)):
            o.data.transform(o.matrix_world); o.parent = None; o.matrix_world = Matrix(); xs = [v.co for v in o.data.vertices]; lo = [min(c[k] for c in xs) for k in range(3)]; hi = [max(c[k] for c in xs) for k in range(3)]; o.data.transform(Matrix.Translation((-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2])))
            pair = []
            for L, q in enumerate(ratio):
                c = o.copy(); c.data = o.data.copy(); weld(c.data); c.name = f'{a}_{i}_LOD{L}'; bpy.context.collection.objects.link(c); bpy.context.view_layer.objects.active = c; md = c.modifiers.new('d', 'DECIMATE'); md.ratio = q; bpy.ops.object.modifier_apply(modifier='d')
                ca = c.data.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER') if not c.data.color_attributes else c.data.color_attributes[0]; top = max(.01, hi[2] - lo[2]); ca.data.foreach_set('color', [k for l in c.data.loops for k in (c.data.vertices[l.vertex_index].co.z / top, 1, 1, 1)]); pair.append(c)
            export(pair, os.path.join(dst, f'{a}_{i}.fbx')); names.append([tris(p) for p in pair]); names[-1].append([round(hi[k] - lo[k], 2) for k in range(3)])
        for f in os.listdir(os.path.join(SRC, a, 'textures')): shutil.copy(os.path.join(SRC, a, 'textures', f), dst)
        print('MODEL', a, names, os.listdir(os.path.join(SRC, a, 'textures')))

{'cards': cards, 'oak': lambda: trees('oak'), 'pine': lambda: trees('pine'), 'grass': grass, 'rocks': rocks}[WHAT]()
