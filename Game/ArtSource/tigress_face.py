"""The tigress's head: carved details and separate parts (eyes, lids, ears, whiskers)."""
import bpy, bmesh, math
import numpy as np
from mathutils import Vector, Matrix

# Head space: a = towards the nose, l = left, u = up. Before HEAD_SIZE is applied, in metres.
EYE, EYE_R, GAZE = (.170, .050, .048), .0180, (.89, .36, .20)
MOUTH = ((.180, .200, .235, .268, .292, .330), (-.0560, -.0585, -.0600, -.0580, -.0530, -.0520))     # height of the lips along the head, seen from the side
EAR = (.014, .100, .066)

def line_distance(p, pts):
    best = np.full(p.shape[:-1], 9., np.float32)
    for a, b in zip(pts, pts[1:]):
        d = b - a; t = np.clip(((p - a) @ d) / (d @ d), 0, 1)
        best = np.minimum(best, np.linalg.norm(p - a - t[..., None] * d, axis=-1))
    return best

def mouth_distance(h):
    """How far above or below the line of the lips; far away behind the corner of the mouth."""
    return np.abs(h[..., 2] - np.interp(h[..., 0], *MOUTH) + .20 * np.abs(h[..., 1])) + np.clip(.184 - h[..., 0], 0, None) * 3

def mirror(h):
    m = h.copy(); m[..., 1] = np.abs(m[..., 1]); return m

def sculpt(ob, to_head):
    me = ob.data; n = len(me.vertices)
    co = np.empty(n * 3, np.float32); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    no = np.empty(n * 3, np.float32); me.vertices.foreach_get('normal', no); no = no.reshape(-1, 3)
    h = mirror(to_head(co)); bump = np.zeros(n, np.float32)
    near = lambda c, r: np.exp(-(((h - np.array(c)) / np.array(r)) ** 2).sum(-1))
    bump -= .012 * near((EYE[0] + .008, EYE[1], EYE[2] + .010), (.022, .024, .022))      # eye socket
    bump -= .006 * near((.200, .030, .030), (.022, .014, .020))                          # beside the nose bridge
    bump -= .008 * np.exp(-(mouth_distance(h) / .0050) ** 2)                       # mouth
    bump -= .005 * np.exp(-(line_distance(h, np.array([(.306, 0, -.022), (.300, 0, -.052)])) / .004) ** 2)
    bump -= .007 * near((.303, .013, -.012), (.010, .006, .006))                         # nostril
    bump += .007 * near((.158, .046, .070), (.018, .030, .012))                         # brow ridge above the eye
    bump -= .004 * near((.150, 0, .085), (.030, .012, .030))                            # groove down the forehead
    bump += .005 * near((.130, .070, -.020), (.030, .030, .026))                         # cheekbone
    co += no * bump[:, None]
    me.vertices.foreach_set('co', co.ravel()); me.update()

def refine_head(ob, to_head):
    """Four times as many faces on the face, where people look."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    def inside(f):
        a, l, u = to_head(np.array(f.calc_center_median())); return a > .045
    edges = {e for f in bm.faces if inside(f) for e in f.edges}
    bmesh.ops.subdivide_edges(bm, edges=list(edges), cuts=1, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bm.to_mesh(ob.data); bm.free()

def add_parts(body, H):
    """Adds low-poly parts to the body mesh. The face attribute 'part' tells the painter what each face is."""
    me = body.data; bm = bmesh.new(); bm.from_mesh(me)
    part = bm.faces.layers.int.new('part'); deform = bm.verts.layers.deform.verify(); g = body.vertex_groups['head'].index
    uvw = bm.verts.layers.float_vector.new('partpos')
    O = H(0, 0, 0); A, L, U = ((H(*v) - O) for v in ((1, 0, 0), (0, 1, 0), (0, 0, 1)))
    toward = lambda a, l, u: (A * a + L * l + U * u).normalized()
    def grid(rows, pid, locals_, closed=False, out=None):
        """out: a function giving the outward direction at a point, so every face looks the right way."""
        vs = [[bm.verts.new(p) for p in r] for r in rows]
        for r, lr in zip(vs, locals_):
            for v, lv in zip(r, lr): v[deform][g] = 1; v[uvw] = Vector(lv)
        for r0, r1 in zip(vs, vs[1:]):
            m = len(r0)
            for i in range(m if closed else m - 1):
                f = bm.faces.new([r0[i], r0[(i + 1) % m], r1[(i + 1) % m], r1[i]]); f.normal_update()
                if out and f.normal.dot(out(f.calc_center_median())) < 0: f.normal_flip()
                f[part] = pid; f.smooth = True
        return vs
    k = H(1, 0, 0) - H(0, 0, 0); size = k.length
    for s in (1, -1):
        c = H(EYE[0], s * EYE[1], EYE[2]); r = EYE_R * size
        z = toward(GAZE[0], s * GAZE[1], GAZE[2])
        corner = toward(-.36, s * .84, .46); x = (corner - z * corner.dot(z)).normalized(); y = z.cross(x)
        if y.dot(U) < 0: y = -y
        # eyeball: rings about the gaze
        rows, loc = [], []
        for th in (0.03, .22, .42, .62, .85, 1.15, 1.5):
            ring = [(math.sin(th) * math.cos(a), math.sin(th) * math.sin(a), math.cos(th)) for a in (2 * math.pi * i / 12 for i in range(12))]
            rows.append([c + (x * p[0] + y * p[1] + z * p[2]) * r for p in ring]); loc.append(ring)
        grid(rows, 1, loc, closed=True, out=lambda p, c=c: p - c)
        # lids turn about the line from corner to corner, which leaves an almond opening
        for up_, edge in ((1, math.radians(31)), (-1, math.radians(33))):
            rows, loc = [], []
            for j in range(5):
                e = up_ * (edge + (math.radians(88) - edge) * j / 4); rad = r * (1.10 + .10 * (j == 1) + .02 * j)
                pts = [(math.cos(t), math.sin(t) * math.sin(e), math.sin(t) * math.cos(e)) for t in (math.pi * i / 8 for i in range(9))]
                rows.append([c + (x * p[0] + y * p[1] + z * p[2]) * rad for p in pts]); loc.append([(p[0], j / 4, up_) for p in pts])
            grid(rows, 2, loc, out=lambda p, c=c: p - c)
        # ear: a cup with an outer and an inner skin sharing the rim
        e = H(EAR[0], s * EAR[1], EAR[2]); face_ = toward(.84, s * .50, .10); up = toward(-.10, s * .50, .86)
        up = (up - face_ * up.dot(face_)).normalized(); sd = up.cross(face_)
        for pid, depth, way in ((3, -.030, -face_), (4, -.016, face_)):
            rows, loc = [], []
            for q in (1.0, .82, .55, .28, .02):
                row, lr = [], []
                for i in range(14):
                    a = 2 * math.pi * i / 14; ex, ey = math.cos(a), math.sin(a)
                    w = .035; hgt = .037 if ey > 0 else .036
                    row.append(e + (sd * (ex * q * w) + up * (.020 + ey * q * hgt) + face_ * (depth * (1 - q * q) - .012 * max(0, -ey) * q)) * size); lr.append((ex * q, ey * q, 0))
                rows.append(row); loc.append(lr)
            grid(rows, pid, loc, closed=True, out=lambda p, way=way: way)
        # whiskers: thin tapered strips
        for row in range(3):
            for j in range(4):
                b = H(.275 - .014 * j, s * (.050 + .008 * j), -.030 - .011 * row); L_ = (.10 + .022 * j) * size
                d = toward(.28 - .22 * j, s * 1, .16 - .20 * row); pts = [b - d * .012, b + d * L_ * .5, b + d * L_ - U.normalized() * L_ * .16]
                w = U.normalized() * .0011
                grid([[p + w * t, p - w * t] for p, t in zip(pts, (1, .7, .15))], 5, [[(0, 0, 0)] * 2] * 3)
    bm.normal_update(); bm.to_mesh(me); bm.free(); me.update()
