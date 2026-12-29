"""Paints the tigress: colour, stripes and lying hair, straight into textures (R-20.11).

Every texel knows its place on the body, so stripes follow the spine, legs, tail and face without visible seams.
Output: albedo, normal and fur (R = hair strands, G = hair length) textures plus shell data for close-up fur.
"""
import bpy, os, math, time
import numpy as np
from tigress_face import EYE, line_distance, mouth_distance, mirror

SIZE = 2048
f32 = np.float32
rng = np.random.default_rng(1907)

def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

arch = lambda t: np.maximum(np.sin(np.pi * t), 0)      # rounding must never go below zero

_table = rng.random(1 << 16).astype(f32)
def noise(p, freq):
    """Smooth random values, 0 to 1, for points in space."""
    q = p * freq; i = np.floor(q).astype(np.int32); t = (q - i).astype(f32); t = t * t * (3 - 2 * t); out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                k = ((i[:, 0] + dx) * 73856093 ^ (i[:, 1] + dy) * 19349663 ^ (i[:, 2] + dz) * 83492791) & 0xFFFF
                w = (t[:, 0] if dx else 1 - t[:, 0]) * (t[:, 1] if dy else 1 - t[:, 1]) * (t[:, 2] if dz else 1 - t[:, 2])
                out = out + _table[k] * w
    return out

# ---------------------------------------------------------------- mesh data
def unwrap(body):
    bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); bpy.context.view_layer.objects.active = body
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.reveal(); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.quads_convert_to_tris()
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.002, area_weight=.3)
    bpy.ops.object.mode_set(mode='OBJECT')

def raster(uv, tris):
    """For each texel: which triangle covers it and where inside it (barycentric)."""
    tid = np.full((SIZE, SIZE), -1, np.int32); bc = np.zeros((SIZE, SIZE, 3), f32)
    for t in range(len(tris)):
        a, b, c = uv[t] * SIZE - .5
        x0, y0 = np.floor(np.minimum(np.minimum(a, b), c)).astype(int); x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int)
        x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, SIZE - 1), min(y1, SIZE - 1)
        det = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(det) < 1e-9: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        v = ((X - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (Y - a[1])) / det
        w = ((b[0] - a[0]) * (Y - a[1]) - (X - a[0]) * (b[1] - a[1])) / det
        u = 1 - v - w; m = (u >= -.02) & (v >= -.02) & (w >= -.02)
        tid[Y[m], X[m]] = t; bc[Y[m], X[m]] = np.stack([u[m], v[m], w[m]], -1)
    return tid, bc

def grow(img, mask, n=6):
    """Extends colours past the island edges, so no dark lines appear at a distance."""
    img = img.copy(); mask = mask.copy()
    for _ in range(n):
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)):
            m = np.roll(mask, d, ax) & ~mask; img[m] = np.roll(img, d, ax)[m]; mask |= m
    return img

def save(name, img, out, colour):
    im = bpy.data.images.new(name, SIZE, SIZE, alpha=False); im.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'
    rgba = np.ones((SIZE, SIZE, 4), f32); rgba[..., :3] = np.clip(img, 0, 1)
    im.pixels.foreach_set(rgba.ravel()); im.filepath_raw = os.path.join(out, name + '.png'); im.file_format = 'PNG'; im.save(); return im

# ---------------------------------------------------------------- pattern
def stripes(s, v, side, seed, start, stop, gap, width, reach=(.0, .8), double=.45, tilt=0.):
    """Dark bands across s (along the body). v runs from the back (0) to the belly (1). Each side is different."""
    out = np.zeros_like(s)
    for sd in (0, 1):
        r = np.random.default_rng(seed + sd); m = side == sd; S, V = s[m], v[m]; o = np.zeros_like(S); c = start
        while c < stop:
            w = width * r.uniform(.65, 1.35); v0 = reach[0] + r.uniform(-.12, .10); v1 = reach[1] * r.uniform(.62, 1.12)
            bend, lean, ph = r.uniform(-.018, .018), r.uniform(-.25, .25) * gap + tilt, r.uniform(0, 6)
            mid = c + bend * np.sin(V * 5 + ph) + lean * V
            along = np.clip((V - v0) / (v1 - v0), 0, 1); taper = np.where((V > v0) & (V < v1), np.minimum(1, 4.2 * np.minimum(along + .03, 1 - along)) ** .7, 0)
            if r.random() < double:                      # a long loop: two lines that meet at both ends
                off = w * 1.25 * arch(along) ** .6; half = w * .36 * taper
                d = np.minimum(np.abs(S - mid - off), np.abs(S - mid + off))
            else: half = w * .55 * taper; d = np.abs(S - mid)
            o = np.maximum(o, step(1.15, .72, d / np.maximum(half, 1e-5)) * (half > 5e-4))
            if r.random() < .55:                         # a short extra line below or above
                a0 = r.uniform(.35, .6); a1 = a0 + r.uniform(.15, .3); m2 = c + gap * .5 + lean * V
                h2 = w * .30 * np.where((V > a0) & (V < a1), np.sin(np.pi * np.clip((V - a0) / (a1 - a0), 0, 1)), 0)
                o = np.maximum(o, step(1.15, .72, np.abs(S - m2) / np.maximum(h2, 1e-5)) * (h2 > 5e-4))
            c += gap * r.uniform(.72, 1.28)
        out[m] = o
    return out

def along_chain(p, pts):
    """Distance travelled down a leg or tail at the nearest place on its line."""
    best = np.full(len(p), 9., f32); s = np.zeros(len(p), f32); done = 0.
    for a, b in zip(pts, pts[1:]):
        d = b - a; L = np.linalg.norm(d); t = np.clip(((p - a) @ d) / (L * L), 0, 1); q = np.linalg.norm(p - a - t[:, None] * d, axis=1)
        m = q < best; best[m] = q[m]; s[m] = done + t[m] * L; done += L
    return s

rgb = lambda *c: np.array(c, f32) / 255
ORANGE, DEEP, PALE, WHITE, BLACK = rgb(188, 116, 54), rgb(152, 84, 34), rgb(214, 156, 88), rgb(232, 222, 202), rgb(24, 18, 15)
mix = lambda a, b, t: a + (b - a) * t[:, None]

def paint(body, fine, to_head, FORE, HIND, SPINE, out):
    clock = time.time(); unwrap(body); me = body.data; me.calc_loop_triangles(); nv, nt = len(me.vertices), len(me.loop_triangles)
    get = lambda col, attr, n, k, t: (lambda a: (col.foreach_get(attr, a), a.reshape(-1, k) if k > 1 else a)[1])(np.empty(n * k, t))
    co, no = get(me.vertices, 'co', nv, 3, f32), get(me.vertices, 'normal', nv, 3, f32)
    tri, tl, tp = get(me.loop_triangles, 'vertices', nt, 3, np.int32), get(me.loop_triangles, 'loops', nt, 3, np.int32), get(me.loop_triangles, 'polygon_index', nt, 1, np.int32)
    uv = get(me.uv_layers.active.data, 'uv', len(me.loops), 2, f32)[tl]
    part = get(me.attributes['part'].data, 'value', len(me.polygons), 1, np.int32)[tp]
    ppos = get(me.attributes['partpos'].data, 'vector', nv, 3, f32)
    names = [g.name for g in body.vertex_groups]; W = np.zeros((nv, len(names)), f32)
    for v in me.vertices:
        for g in v.groups: W[v.index, g.group] = g.weight
    pick = lambda *k: W[:, [i for i, n in enumerate(names) if n.split('.')[0].rstrip('123456') in k]].sum(1)
    reg = np.stack([pick('head'), pick('tail'), pick('radius', 'metacarpal', 'forepaw'), pick('humerus', 'scapula'), pick('tibia', 'metatarsal', 'hindpaw'), pick('femur'), pick('neck')], -1)

    # which way the hair lies
    F = np.array([0, -1, 0], f32); D = np.array([0, 0, -1], f32)
    side_out = np.stack([np.sign(co[:, 0]), 0 * co[:, 0], 0 * co[:, 0]], -1)
    flow = -F * 1.0 + D * .35 * (np.abs(no[:, :1])) - F * 0
    legs = np.clip(reg[:, 2:3] + reg[:, 4:5] + .5 * reg[:, 3:4] + .5 * reg[:, 5:6], 0, 1); flow = flow * (1 - legs) + (D - F * .15) * legs
    h = to_head(co).astype(f32); hw = reg[:, :1]
    out_face = -F * .9 + side_out * .5 * step(.05, .20, h[:, :1]) + np.array([0, 0, 1], f32) * .35 * np.sign(h[:, 2:3]) * step(.03, .15, h[:, :1])
    flow = flow * (1 - hw) + out_face * hw
    tw = reg[:, 1:2]; t_dir = np.array([0, .55, -.6], f32); flow = flow * (1 - tw) + t_dir * tw
    flow -= no * (flow * no).sum(1, keepdims=True); flow /= np.linalg.norm(flow, axis=1, keepdims=True) + 1e-6

    # hair length in metres
    hm = mirror(h); near = lambda c, r: np.exp(-(((hm - np.array(c, f32)) / np.array(r, f32)) ** 2).sum(-1))
    belly = step(.2, .9, -no[:, 2])
    length = .010 + .011 * belly + .006 * reg[:, 6] - .006 * np.clip(reg[:, 2] + reg[:, 4], 0, 1)
    face_len = .0045 + .017 * near((.02, .115, -.05), (.05, .06, .07)) + .006 * near((.22, .0, -.10), (.05, .05, .03)) - .003 * step(.18, .27, h[:, 0])
    length = np.where(reg[:, 0] > .5, face_len * step(.5, .9, reg[:, 0]) + length * (1 - step(.5, .9, reg[:, 0])), length)
    length *= 1 - .75 * step(.09, .03, co[:, 2])
    eye_gap = np.linalg.norm(hm - np.array(EYE, f32), axis=1); length *= step(.024, .045, eye_gap)
    length *= step(.002, .010, mouth_distance(hm)) * (1 - near((.305, 0, -.012), (.014, .030, .022)))
    loose = np.zeros(nv, bool); loose[np.unique(tri[part > 0])] = True; length[loose] = 0

    tid, bc = raster(uv, tri); mask = tid >= 0; T, B = tid[mask], bc[mask]; idx = tri[T]
    lerp = lambda a: np.einsum('ij,ij...->i...', B, a[idx]).astype(f32)
    p, n, R, fl, ln, pp, pt = lerp(co), lerp(no), lerp(reg), lerp(flow), lerp(length), lerp(ppos), part[T]
    n /= np.linalg.norm(n, axis=1, keepdims=True); print('texels', len(p), 'at', round(time.time() - clock, 1), 's')

    # lying hair: white noise smeared along the hair direction, in texture space
    Pu, Pv = [], []
    e1, e2 = co[tri[:, 1]] - co[tri[:, 0]], co[tri[:, 2]] - co[tri[:, 0]]; d1, d2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
    det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; det = np.where(np.abs(det) < 1e-12, 1e-12, det)
    Pu = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) / det[:, None]; Pv = (e2 * d1[:, 0:1] - e1 * d2[:, 0:1]) / det[:, None]
    wob = np.stack([noise(p + k, 38) - .5 for k in (0, 7.3, 13.1)], -1); fl = fl + .55 * wob          # tufts do not lie perfectly straight
    gu, gv = Pu[T], Pv[T]; uu, vv, uv_, bu, bv = (gu * gu).sum(1), (gv * gv).sum(1), (gu * gv).sum(1), (gu * fl).sum(1), (gv * fl).sum(1)
    dd = uu * vv - uv_ ** 2 + 1e-12; du, dv = (vv * bu - uv_ * bv) / dd, (uu * bv - uv_ * bu) / dd
    q = np.hypot(du, dv) + 1e-9; Du, Dv = np.zeros((SIZE, SIZE), f32), np.zeros((SIZE, SIZE), f32); Du[mask], Dv[mask] = du / q, dv / q
    white = rng.random((SIZE, SIZE)).astype(f32); ys, xs = np.nonzero(mask); strand = np.zeros(len(xs), f32); tot = 0
    for sgn in (1, -1):
        x, y = xs.astype(f32), ys.astype(f32); live = np.ones(len(x), bool)
        for k in range(9):
            xi, yi = np.clip(np.rint(x), 0, SIZE - 1).astype(int), np.clip(np.rint(y), 0, SIZE - 1).astype(int); live &= mask[yi, xi]
            strand += np.where(live, white[yi, xi], .5) * (1 - k / 10); tot += (1 - k / 10); x += sgn * Du[yi, xi]; y += sgn * Dv[yi, xi]
    strand /= tot; strand = np.clip(.5 + (strand - strand.mean()) / (strand.std() * 4.5), 0, 1)

    # ------------------------------------------------ colour
    warp = np.stack([noise(p + k, 9) - .5 for k in (3.1, 5.7, 9.2)], -1) * .030 + np.stack([noise(p + k, 34) - .5 for k in (1.1, 2.7, 4.2)], -1) * .010
    w = p + warp; f, l, u = -w[:, 1], w[:, 0], w[:, 2]; side = (p[:, 0] > 0).astype(int)
    v = np.arctan2(np.abs(l), u - np.interp(f, [-.75, -.3, .1, .4, .7], [.73, .70, .685, .69, .79])) / np.pi
    big = noise(p, 5) - .5
    col = mix(np.broadcast_to(ORANGE, p.shape), DEEP, np.clip(step(.30, .0, v) * .75 + big * .5, 0, 1)); col = mix(col, PALE, step(.42, .66, v + .15 * big))
    white_ = step(.66, .80, v + .12 * big) * (1 - np.clip(R[:, 2:6].sum(1) * 1.2, 0, 1))
    inner = -np.sign(p[:, 0]) * n[:, 0]; legw = np.clip(R[:, 2:6].sum(1), 0, 1)
    white_ = np.maximum(white_, .72 * legw * step(.15, .85, inner)); white_ = np.maximum(white_, R[:, 1] * step(.0, .8, -n[:, 2]) * .8)
    white_ = np.maximum(white_, .55 * (R[:, 2] + R[:, 4]) * step(.12, .03, p[:, 2]))
    chain = lambda c, s: [np.array([s * a[2], -a[1], a[3]], f32) for a in c]
    lf, lh = np.zeros(len(p), f32), np.zeros(len(p), f32)
    for sd, s in ((1, 1), (0, -1)):
        m = side == sd; lf[m] = along_chain(w[m], chain(FORE, s)); lh[m] = along_chain(w[m], chain(HIND, s))
    tail_pts = [np.array([0, -SPINE['tail1'][0][0], SPINE['tail1'][0][1]], f32)] + [np.array([0, -SPINE[f'tail{i}'][1][0], SPINE[f'tail{i}'][1][1]], f32) for i in range(1, 7)]
    ts = along_chain(w, tail_pts); tail_total = sum(np.linalg.norm(b - a) for a, b in zip(tail_pts, tail_pts[1:]))
    around = np.clip(.5 - .5 * (np.sign(p[:, 0]) * n[:, 0]), 0, 1)                              # 0 outside of the leg, 1 inside
    trunk = stripes(f, v, side, 11, -.72, .14, .066, .030, (-.03, .80), .5, -.035)
    trunk = np.maximum(trunk, stripes(f, v, side, 21, .16, .62, .085, .020, (.02, .55), .25, .02))
    spine_line = step(.020, .010, np.abs(l + .006 * np.sin(f * 40))) * step(.25, .5, noise(p, 14)) * (n[:, 2] > 0) * (f < .3)
    trunk = np.maximum(trunk, spine_line)
    hind = stripes(lh, around, side, 31, .06, .86, .062, .027, (-.2, .95), .3); fore = stripes(lf, 1 - around, side, 41, .30, .82, .075, .018, (-.2, .62), .1)
    rings = np.zeros(len(p), f32); c = .03
    while c < tail_total:
        d = np.abs(ts - c - .008 * np.sin(np.arctan2(l, u) * 2)); hw_ = .014 + .006 * rng.random(); rings = np.maximum(rings, step(1.1, .75, d / hw_)); c += .062 + .012 * rng.random()
    rings = np.maximum(rings, step(tail_total - .045, tail_total - .03, ts))
    tw_, fw_, hw2, hd = R[:, 1], R[:, 2] + .4 * R[:, 3], R[:, 4] + .75 * R[:, 5], R[:, 0]
    dark = np.maximum.reduce([trunk * step(.25, .55, 1 - tw_ - fw_ * 1.1 - hw2 - hd * 1.2), rings * step(.4, .7, tw_), hind * step(.35, .65, hw2), fore * step(.35, .65, fw_)])

    # face
    H_ = to_head(p).astype(f32); hh = mirror(H_) + warp * .35; a, b, c_ = hh[:, 0], hh[:, 1], hh[:, 2]
    near = lambda c, r: np.exp(-(((hh - np.array(c, f32)) / np.array(r, f32)) ** 2).sum(-1))
    fw = np.maximum.reduce([step(.22, .75, near((EYE[0] - .016, EYE[1] + .008, EYE[2] + .032), (.034, .036, .022))),
                            step(.052, .078, b) * step(.012, -.016, c_ - .25 * (a - .15)) * step(.215, .175, a), step(.195, .225, a) * step(.004, -.012, c_), step(-.050, -.068, c_), .8 * step(-.055, -.085, c_)])
    fd = np.zeros(len(p), f32); top = step(.030, .045, c_)
    for a0, bow, l0, l1, th in ((.148, .50, .003, .024, .0040), (.128, -.9, .006, .052, .0060), (.112, .55, .000, .030, .0050), (.092, -.7, .010, .078, .0072), (.082, .3, .0, .02, .004), (.066, .45, .000, .036, .0060), (.044, -.4, .010, .085, .0076), (.026, .5, .000, .050, .0056), (.000, .6, .0, .08, .007)):
        t = np.clip((b - l0) / (l1 - l0), 0, 1); d = np.abs(a - a0 + bow * b * b * 5); hw3 = th * np.where((b >= l0) & (b <= l1), arch(np.clip(.18 + .82 * t, 0, 1)) ** .6, 0)
        fd = np.maximum(fd, top * step(1.2, .7, d / np.maximum(hw3, 1e-5)) * (hw3 > 3e-4))
    rad = np.hypot(a - .205, (c_ + .005) * 1.05); ang = np.arctan2(-(c_ + .005), .205 - a)
    for r0, a0, a1, th in ((.066, .25, .80, .0040), (.088, -.50, .75, .0060), (.112, -.35, 1.05, .0066), (.140, -.10, 1.15, .0060), (.166, -.40, 1.10, .0078), (.195, -.2, 1.2, .008)):
        t = np.clip((ang - a0) / (a1 - a0), 0, 1); hw3 = th * np.where((ang > a0) & (ang < a1), arch(t) ** .6, 0)
        fd = np.maximum(fd, step(.046, .060, b) * step(1.2, .7, np.abs(rad - r0 - .012 * np.sin(ang * 3)) / np.maximum(hw3, 1e-5)) * (hw3 > 3e-4))
    eye_d = np.linalg.norm((hh - np.array(EYE, f32)) / np.array([1.05, 1.15, 1.0], f32), axis=1); liner = step(.0235, .0195, eye_d)
    tear = .75 * step(.0046, .0018, np.linalg.norm(hh[:, :2] - np.stack([np.clip(a, EYE[0] + .008, .200), np.interp(a, [.178, .200], [.036, .027])], -1), axis=1)) * (c_ > .0)
    lips = step(.0044, .0022, mouth_distance(H_)); cleft = step(.0030, .0015, np.abs(H_[:, 1])) * step(-.058, -.056, H_[:, 2]) * step(-.020, -.026, H_[:, 2]) * (a > .25)
    spots = np.zeros(len(p), f32)
    for r_ in range(4):
        for j in range(5): spots = np.maximum(spots, step(.0030, .0016, np.hypot(a - .283 + .015 * j + .003 * r_, c_ + .017 + .0088 * r_)))
    nose = step(.292, .299, a + .30 * (c_ + .008)) * step(-.034, -.028, c_) * step(.0215, .0180, b + .85 * np.clip(-c_ - .014, 0, 1) + 1.1 * np.clip(c_ + .004, 0, 1))
    hb = step(.45, .75, hd); white_ = white_ * (1 - hb) + fw * hb; fd = np.maximum(fd * (1 - nose), 0)
    dark = np.maximum(dark, hb * fd)
    col = mix(col, WHITE, np.clip(white_, 0, 1)); dark = dark * (.80 + .4 * strand); dark = np.clip(dark, 0, 1)
    col = col * (.70 + .60 * strand)[:, None]; col = mix(col, BLACK * (.7 + .9 * strand)[:, None], dark)
    for m_, c0 in ((np.maximum.reduce([liner, tear * .9, lips, cleft, spots * .75]) * hb, rgb(26, 19, 17)), (nose * hb, rgb(116, 76, 68))): col = mix(col, c0, np.clip(m_, 0, 1))
    col = col * (1 - .45 * hb * nose * step(.010, .004, np.linalg.norm(hh - np.array([.303, .013, -.012], f32), axis=1)))[:, None]

    # separate parts
    m = pt == 1; r_ = np.arccos(np.clip(pp[m, 2] / (np.linalg.norm(pp[m], axis=1) + 1e-6), -1, 1)); th = np.arctan2(pp[m, 1], pp[m, 0])
    fib = .5 + .5 * np.sin(th * 46 + 3 * np.sin(th * 7)); iris = mix(np.broadcast_to(rgb(182, 146, 66), (m.sum(), 3)), rgb(104, 82, 34), np.clip(.55 * fib + step(.35, .62, r_) * .5, 0, 1))
    iris = mix(iris, rgb(8, 7, 7), step(.245, .215, r_)); iris = mix(iris, rgb(18, 13, 10), step(.63, .70, r_)); col[m] = iris
    col[pt == 2] = rgb(24, 18, 16); col[pt == 5] = rgb(226, 222, 212)
    m = pt == 3; q = np.hypot(pp[m, 0], (pp[m, 1] - .1) * 1.1); col[m] = mix(np.broadcast_to(BLACK, (m.sum(), 3)), WHITE, step(.42, .30, q)) * (.75 + .5 * strand[m])[:, None]
    m = pt == 4; q = np.hypot(pp[m, 0], pp[m, 1]); col[m] = mix(np.broadcast_to(rgb(112, 78, 62), (m.sum(), 3)), WHITE, step(.35, .75, q + .3 * (strand[m] - .5))) * (.7 + .6 * strand[m])[:, None]
    m = (pt > 0) | (nose * hb > .5); strand[m] = .5

    # ------------------------------------------------ files
    assert np.isfinite(col).all(), "a colour is not a number"
    img = np.zeros((SIZE, SIZE, 3), f32); img[mask] = col; albedo = save('tigress_albedo', grow(img, mask), out, True)
    img[mask] = np.stack([strand, ln / .03, (1 - dark)], -1); fur = save('tigress_fur', grow(img, mask), out, False)
    base = bake_normals(body, fine)
    ht = np.full((SIZE, SIZE), .5, f32); ht[mask] = strand; ht = grow(ht, mask)
    gx, gy = (np.roll(ht, -1, 1) - np.roll(ht, 1, 1)), (np.roll(ht, -1, 0) - np.roll(ht, 1, 0))
    nn = np.zeros((SIZE, SIZE, 3), f32); nn[..., 2] = 1; b_ = base[mask] * 2 - 1; b_[pt > 0] = (0, 0, 1); nn[mask] = b_
    k = .55 * step(0, .006, ln); nn[mask, 0] -= gx[mask] * k; nn[mask, 1] -= gy[mask] * k
    nn /= np.linalg.norm(nn, axis=2, keepdims=True); normal = save('tigress_normal', grow(nn * .5 + .5, mask), out, False)

    lay = me.attributes.new('hair', 'FLOAT_VECTOR', 'POINT'); lay.data.foreach_set('vector', (flow * .85 + no * .50).ravel() * np.repeat(length, 3))
    print('PAINTED in', round(time.time() - clock, 1), 's; texel', round(1000 * float(np.sqrt((np.linalg.norm(np.cross(e1, e2), axis=1) / 2).sum() / mask.sum())), 2), 'mm; tris', nt)

def bake_normals(body, fine):
    """Carries the carved face from the fine model to the light one."""
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 1
    im = bpy.data.images.new('bake', SIZE, SIZE, alpha=False, float_buffer=True); im.colorspace_settings.name = 'Non-Color'
    mat = bpy.data.materials.new('Bake'); mat.use_nodes = True; node = mat.node_tree.nodes.new('ShaderNodeTexImage'); node.image = im; mat.node_tree.nodes.active = node
    body.data.materials.clear(); body.data.materials.append(mat); fine.hide_render = False
    for p_ in fine.data.polygons: p_.use_smooth = True
    arm = [m for m in body.modifiers if m.type == 'ARMATURE']; [setattr(m, 'show_render', False) or setattr(m, 'show_viewport', False) for m in arm]
    bpy.ops.object.select_all(action='DESELECT'); fine.select_set(True); body.select_set(True); bpy.context.view_layer.objects.active = body
    bpy.ops.object.bake(type='NORMAL', use_selected_to_active=True, cage_extrusion=.012, max_ray_distance=.03, margin=0, normal_space='TANGENT')
    [setattr(m, 'show_render', True) or setattr(m, 'show_viewport', True) for m in arm]; fine.hide_render = True
    a = np.empty(SIZE * SIZE * 4, f32); im.pixels.foreach_get(a); a = a.reshape(SIZE, SIZE, 4)[..., :3]; body.data.materials.clear()
    bad = a.sum(-1) < .1; a[bad] = (.5, .5, 1); return a
