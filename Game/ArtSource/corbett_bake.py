"""Turns the detailed Corbett into one light mesh with one picture atlas.

Run:  blender -b <output folder>/corbett_high.blend -P corbett_bake.py -- <output folder> [size]
The same for the people of people.py: their names, colours and height come with the file.
Writes corbett.blend, corbett_albedo.png (alpha: shine, or cut-out for hair) and corbett_normal.png.
"""
import bpy, bmesh, math, os, sys
import numpy as np
A = sys.argv[sys.argv.index('--') + 1:]; OUT = os.path.abspath(A[0]); SIZE = int(A[1]) if len(A) > 1 else 2048
sc = bpy.context.scene; D = bpy.data.objects; HAIR = ('Hair', 'Brows', 'Lashes', 'Moustache'); bpy.ops.preferences.addon_disable(module='bl_ext.user_default.mpfb') if 'bl_ext.user_default.mpfb' in bpy.context.preferences.addons else None

COL = dict(Coat=(.215, .165, .088), Shorts=(.235, .185, .108), Stockings=(.115, .108, .070), Turnover=(.115, .108, .070), Shoes=(.150, .105, .062), Sole=(.030, .026, .022), Belt=(.085, .038, .017), Strap=(.090, .042, .020), Bag=(.100, .047, .022), Hat=(.125, .092, .052), HatBand=(.045, .030, .020), Button=(.075, .045, .025), Buckle=(.34, .25, .11), Lace=(.09, .07, .045))
SAME = dict(Breast='Coat', Hip='Coat', Placket='Coat', Collar='Coat')
SHINE = dict(Belt=.45, Strap=.40, Bag=.38, Button=.5, Buckle=.65, Sole=.2, Skin=.34, Eyes=.85)
NAME, SHARE = sc.get('person', 'Corbett'), sc.get('share', 1.); low_ = NAME.lower(); OTHER = NAME != 'Corbett'
if OTHER:
    COL = {n: tuple(v) for n, v in sc['colours'].items()}; SAME = {}; SHINE.update(Shoes=.72, Strands=.5)
def kind(n):
    n = n.split('.')[0].replace('_high', ''); k = max((k for k in [*COL, *SAME, 'Skin', 'Eyes', *HAIR] if n.startswith(k)), key=len); return SAME.get(k, k)

def cloth(name):
    c = COL[name]; m = bpy.data.materials.new('B' + name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; b = n['Principled BSDF']; b.inputs['Roughness'].default_value = 1
    co = n.new('ShaderNodeTexCoord').outputs['Object']
    def noise(scale, detail=4, stretch=(1, 1, 1), rough=.55, dist=0):
        mp = n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = stretch; l.new(co, mp.inputs[0]); t = n.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value = scale; t.inputs['Detail'].default_value = detail; t.inputs['Roughness'].default_value = rough; t.inputs['Distortion'].default_value = dist; l.new(mp.outputs[0], t.inputs[0]); return t.outputs[0]
    def math_(op, a, v, w=None):
        x = n.new('ShaderNodeMath'); x.operation = op; l.new(a, x.inputs[0])
        for i, q in ((1, v), (2, w)):
            if q is None: continue
            if isinstance(q, (int, float)): x.inputs[i].default_value = q
            else: l.new(q, x.inputs[i])
        return x.outputs[0]
    leather, fabric = name in ('Belt', 'Strap', 'Bag') or OTHER and name == 'Shoes', name in ('Shirt', 'LongCoat', 'Trousers', 'Loincloth', 'Skirt', 'Bodice', 'Veil', 'Vest', 'Cap', 'Turban', 'Collar', 'Coat', 'Shorts', 'Hat', 'Stockings', 'Turnover', 'Shoes')
    big, small = noise(7, 5), noise(420 if fabric else 160, 2); v = math_('MULTIPLY_ADD', big, .55, .72); v = math_('ADD', v, math_('MULTIPLY_ADD', small, .5, -.25))
    rgb = n.new('ShaderNodeVectorMath'); rgb.operation = 'SCALE'; rgb.inputs[0].default_value = c; l.new(v, rgb.inputs['Scale']); out = rgb.outputs[0]
    # Dust and mud: strongest at the feet, some at the hems.
    sep = n.new('ShaderNodeSeparateXYZ'); l.new(co, sep.inputs[0]); hi = n.new('ShaderNodeMapRange'); l.new(sep.outputs[2], hi.inputs['Value']); hi.inputs['From Min'].default_value, hi.inputs['From Max'].default_value = .0, .55; hi.inputs['To Min'].default_value, hi.inputs['To Max'].default_value = .95, .06
    d = math_('MULTIPLY', hi.outputs[0], math_('MULTIPLY_ADD', noise(16, 6), 2.2, -.55)); x = n.new('ShaderNodeClamp'); l.new(d, x.inputs[0]); mix = n.new('ShaderNodeMix'); mix.data_type = 'RGBA'; l.new(x.outputs[0], mix.inputs[0]); l.new(out, mix.inputs[6]); mix.inputs[7].default_value = (.20, .150, .088, 1); l.new(mix.outputs[2], b.inputs['Base Color'])
    h = math_('MULTIPLY', small, .00045 if fabric else .0003)
    if name == 'Strands': h = math_('ADD', h, math_('MULTIPLY', noise(150, 3, (1, .12, .12)), .003))
    if name in ('Coat', 'Shorts', 'Shirt', 'LongCoat', 'Trousers', 'Loincloth', 'Bodice', 'Vest'):                                      # creases: soft long folds and small crumples
        h = math_('ADD', h, math_('MULTIPLY', noise(6.5, 2, (1, 1, 1.7), .45, .7), .017)); h = math_('ADD', h, math_('MULTIPLY', noise(24, 2, (1, 1, 1.4), .45, .5), .0016))
    if name in ('Stockings', 'Turnover'):
        w = n.new('ShaderNodeTexWave'); w.inputs['Scale'].default_value = 32; w.inputs['Distortion'].default_value = 1; l.new(co, w.inputs[0]); h = math_('ADD', h, math_('MULTIPLY', w.outputs[1], .0011))
    if leather: h = math_('ADD', h, math_('MULTIPLY', noise(60, 6), .0012))
    if name in ('Hat', 'Shoes'): h = math_('ADD', h, math_('MULTIPLY', noise(14, 4), .006))
    bu = n.new('ShaderNodeBump'); bu.inputs['Strength'].default_value = 1; bu.inputs['Distance'].default_value = 1; l.new(h, bu.inputs['Height']); l.new(bu.outputs[0], b.inputs['Normal']); return m

mats = {k: cloth(k) for k in COL}; rig = D[NAME]; lows = [o for o in D if o.type == 'MESH' and not o.name.endswith('_high')]; highs = {o.name[:-5]: o for o in D if o.name.endswith('_high')}
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
for o in list(lows) + list(highs.values()):
    o.hide_render = False; k = kind(o.name)
    for m in list(o.modifiers): o.modifiers.remove(m)
    if k in COL: o.data.materials.clear(); o.data.materials.append(mats[k])
    if k == 'Skin':
        l = o.data.materials[0].node_tree; b = l.nodes['Principled BSDF']; t = l.nodes['picture']; bw = l.nodes.new('ShaderNodeRGBToBW'); l.links.new(t.outputs[0], bw.inputs[0]); bu = l.nodes.new('ShaderNodeBump'); bu.inputs['Distance'].default_value = .0012; bu.inputs['Strength'].default_value = .8; l.links.new(bw.outputs[0], bu.inputs['Height']); l.links.new(bu.outputs[0], b.inputs['Normal'])
        bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = o; o.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT')
        for p in o.data.polygons: p.select = p.center.z < 1.35 * SHARE
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.separate(type='SELECTED'); bpy.ops.object.mode_set(mode='OBJECT'); limbs = next(q for q in bpy.context.selected_objects if q != o); limbs.name = 'SkinLimbs'; lows.append(limbs)
        for q, r in ((o, .62), (limbs, .42)) if not OTHER else ((o, min(1, 3000 / tris(o))), (limbs, min(1, 2200 / tris(limbs)))): bpy.context.view_layer.objects.active = q; d = q.modifiers.new('d', 'DECIMATE'); d.ratio = r; bpy.ops.object.modifier_apply(modifier='d')
# Atlas: skin and hair keep their own cut, everything else is unwrapped here.
bpy.ops.object.select_all(action='DESELECT')
for o in lows:
    u = o.data.uv_layers; k = kind(o.name)
    if k in COL:
        while len(u): u.remove(u[0])
        u.new(name='UVMap'); u.new(name='Atlas')
    else:
        while len(u) > 1: u.remove(u[-1])
        u[0].name = 'UVMap'; u.new(name='Atlas', do_init=True)
    u['Atlas'].active = True; o.select_set(True)
new = [o for o in lows if kind(o.name) in COL]; bpy.context.view_layer.objects.active = new[0]
for o in lows: o.select_set(o in new)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=.002); bpy.ops.object.mode_set(mode='OBJECT')
for o in lows: o.select_set(True)
bpy.context.view_layer.objects.active = lows[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
SCALE = dict(Skin=1.0, Eyes=2.2, Brows=1.8, Lashes=1.2, Moustache=2.2, Hair=.9, Hat=.9, Sole=.45, Shoes=.9, Stockings=.7, Shorts=.8)
for o in lows:
    s = SCALE.get(kind(o.name), 1); uv = o.data.uv_layers['Atlas'].data; a = np.empty(len(uv) * 2, np.float32); uv.foreach_get('uv', a); a = a.reshape(-1, 2)
    if kind(o.name) == 'Skin':
        z = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', z); z = z.reshape(-1, 3); li = np.empty(len(uv), np.int32); o.data.loops.foreach_get('vertex_index', li); a[z[li, 2] > 1.42 * SHARE] *= 2.0
    else: a *= s
    uv.foreach_set('uv', a.ravel())
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, margin=.003, shape_method='AABB'); bpy.ops.object.mode_set(mode='OBJECT')
print('LOW', sum(map(tris, lows)), {o.name: tris(o) for o in lows if tris(o) > 300}, flush=True)

sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 1; sc.cycles.use_denoising = False; sc.render.threads_mode = 'FIXED'; sc.render.threads = 6
def image(n, col, colour=False):
    im = bpy.data.images.new(n, SIZE, SIZE, alpha=False, float_buffer=not colour); im.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; im.generated_color = (*col, 1); return im
im = dict(al=image('al', (.2, .16, .1), True), nm=image('nm', (.5, .5, 1)), ao=image('ao', (1, 1, 1)), hair=image('hair', (0, 0, 0)))
def target(o, img):
    for s in o.material_slots:
        n = s.material.node_tree.nodes; t = n.get('bake') or n.new('ShaderNodeTexImage'); t.name = 'bake'; t.image = img; [setattr(q, 'select', False) for q in n]; t.select = True; n.active = t
def bake(o, kind_, img, **k):
    target(o, im[img]); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; o.data.uv_layers['Atlas'].active = True; hi = highs.get(o.name) if kind_ != 'AO' else None
    o.data.uv_layers['UVMap'].active_render = True
    if hi: hi.hide_render = False; hi.select_set(True); k.update(use_selected_to_active=True, cage_extrusion=.012, max_ray_distance=.03)
    bpy.ops.object.bake(type=kind_, margin=5, use_clear=False, uv_layer='Atlas', **k)
for h in highs.values(): h.hide_render = True
import time; t0 = time.time()
for o in lows: bake(o, 'DIFFUSE', 'al', pass_filter={'COLOR'})
for o in lows:
    if kind(o.name) not in HAIR + ('Eyes',): bake(o, 'NORMAL', 'nm', normal_space='TANGENT')
for h in highs.values(): h.hide_render = True
print('colour and normals', round(time.time() - t0), 's', flush=True); sc.cycles.samples = 8; w = bpy.data.worlds.new('AO'); sc.world = w; w.light_settings.distance = .12
for o in lows:
    if kind(o.name) not in HAIR + ('Eyes',): bake(o, 'AO', 'ao')
print('shade', round(time.time() - t0), 's', flush=True)
def px(i): a = np.empty(SIZE * SIZE * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(SIZE, SIZE, 4)
# Alpha: rasterise which island each pixel belongs to, by baking a flat emission.
for o in lows:
    k = kind(o.name); target(o, im['hair'])
    for s in o.material_slots:
        t = s.material.node_tree; e = t.nodes.new('ShaderNodeEmission'); outn = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL')
        if k in HAIR: t.links.new(t.nodes['picture'].outputs[1], e.inputs[0]); b = t.nodes['Principled BSDF']; [t.links.remove(q) for q in list(b.inputs['Alpha'].links)]
        else: e.inputs[0].default_value = (*([SHINE.get(k, .12)] * 3), 1)
        t.links.new(e.outputs[0], outn.inputs[0])
sc.cycles.samples = 1
for o in lows:
    target(o, im['hair']); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type='EMIT', margin=5, use_clear=False, uv_layer='Atlas')
al, ao, sh = px(im['al']), px(im['ao'])[..., :1], px(im['hair'])[..., :1]; rgb = al[..., :3] * (.30 + .70 * np.clip(ao, 0, 1) ** 1.1)
def save(n, a):
    i = bpy.data.images.new('out_' + n, SIZE, SIZE, alpha=True); i.alpha_mode = 'CHANNEL_PACKED'; i.colorspace_settings.name = 'Non-Color'; i.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); i.filepath_raw = os.path.join(OUT, n + '.png'); i.file_format = 'PNG'; i.save()
save(low_ + '_albedo', np.concatenate([rgb, sh], -1)); n = px(im['nm']); n[..., 3] = 1; save(low_ + '_normal', n)
# One mesh, two materials.
for h in highs.values(): D.remove(h)
mo, mh = bpy.data.materials.new(NAME), bpy.data.materials.new(NAME + 'Hair')
for o in lows: k = kind(o.name); o.data.materials.clear(); o.data.materials.append(mh if k in HAIR else mo); o.data.uv_layers.remove(o.data.uv_layers['UVMap'])
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in lows]; body = D['Skin']; bpy.context.view_layer.objects.active = body; bpy.ops.object.join(); body.name = NAME + 'Body'; body.parent = rig; body.modifiers.new('rig', 'ARMATURE').object = rig
bpy.context.view_layer.objects.active = body; bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False); print('FINAL', tris(body), 'triangles', len(body.data.materials), 'materials', round(time.time() - t0), 's')
if OTHER: d = body.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, 9000 / tris(body)); bpy.ops.object.modifier_move_to_index(modifier='d', index=0); bpy.ops.object.modifier_apply(modifier='d'); bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False); print('FINAL', tris(body), 'after thinning')
few = body.copy(); few.data = body.data.copy(); few.name = NAME + 'Low'; sc.collection.objects.link(few); few.modifiers.clear(); bpy.ops.object.select_all(action='DESELECT'); few.select_set(True); bpy.context.view_layer.objects.active = few
d = few.modifiers.new('d', 'DECIMATE'); d.ratio = .40 if not OTHER else 2600 / tris(few); bpy.ops.object.modifier_apply(modifier='d'); bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False); few.modifiers.new('rig', 'ARMATURE').object = rig; print('LOW LEVEL', tris(few), 'triangles')
for o in list(D):
    if o.name not in (NAME + 'Body', NAME, NAME + 'Low'): D.remove(o)
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, low_ + '.blend'))
