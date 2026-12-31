"""The icon of the app: the face of the tigress coming out of the dark. Drawn by calculation, so it needs no licence.
Run: blender -b --factory-startup -P app_icon.py [-- <preview.png>]
Writes icon_front.png and icon_back.png (432 px, for Android's round and square shapes) and icon.png (512 px)."""
import bpy, os, sys
import numpy as np
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets', '_Project', 'Art', 'Icon'); os.makedirs(OUT, exist_ok=True)
N = 864; Y, X = np.mgrid[0:N, 0:N].astype(np.float32); X = ((X + .5) / N * 2 - 1) / 1.30; Y = (1 - (Y + .5) / N * 2) / 1.30 - .02; A = np.abs(X); SOFT = 2.2 / N

def lerp(a, b, t): return a + (b - a) * t[..., None]
def cover(d, soft=SOFT): return np.clip(.5 - d / soft, 0, 1)                      # d < 0 is inside
def ellipse(x, y, cx, cy, a, b, turn=0.):
    c, s = np.cos(turn), np.sin(turn); u, v = (x - cx) * c + (y - cy) * s, -(x - cx) * s + (y - cy) * c; k = np.sqrt((u / a) ** 2 + (v / b) ** 2); return (k - 1) * min(a, b)
def bezier(p, n=40): t = np.linspace(0, 1, n)[:, None]; p = np.array(p, float); return (1 - t) ** 2 * p[0] + 2 * t * (1 - t) * p[1] + t * t * p[2]
def stroke(x, y, p, w):
    """A brush mark that is thin at both ends."""
    q = bezier(p); d = np.full(x.shape, 9., np.float32)
    for i in range(len(q) - 1):
        a, b = q[i], q[i + 1]; ab = b - a; t = np.clip(((x - a[0]) * ab[0] + (y - a[1]) * ab[1]) / (ab @ ab), 0, 1); s = (i + .5) / (len(q) - 1); d = np.minimum(d, np.hypot(x - a[0] - ab[0] * t, y - a[1] - ab[1] * t) - w * np.sin(np.pi * min(1, s * .85 + .12)) ** .8)
    return d
def poly(x, y, pts):
    inside = np.zeros(x.shape, bool); d = np.full(x.shape, 9., np.float32); n = len(pts)
    for i in range(n):
        (ax, ay), (bx, by) = pts[i], pts[(i + 1) % n]; dx, dy = bx - ax, by - ay; t = np.clip(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1); d = np.minimum(d, np.hypot(x - ax - dx * t, y - ay - dy * t)); inside ^= ((ay > y) != (by > y)) & (x < (bx - ax) * (y - ay) / (by - ay + 1e-9) + ax)
    return np.where(inside, -d, d)
def smooth(pts, times=3):
    p = np.array(pts, float)
    for _ in range(times): q = np.roll(p, -1, 0); p = np.stack([p * .75 + q * .25, p * .25 + q * .75], 1).reshape(-1, 2)
    return p.tolist()

def face():
    c = np.zeros((N, N, 3), np.float32); a = np.zeros((N, N), np.float32)
    def put(col, m):
        nonlocal c, a; m = np.clip(m, 0, 1); c = lerp(c, np.array(col, np.float32) if not isinstance(col, np.ndarray) or col.ndim == 1 else col, m); a = np.maximum(a, m)
    orange, deep, cream, black = (.93, .47, .10), (.52, .19, .04), (.97, .89, .74), (.045, .03, .025)
    ear = ellipse(A, Y, .40, .47, .165, .175, .5); put(black, cover(ear)); put((.80, .62, .44), cover(ellipse(A, Y, .385, .445, .092, .105, .5), .05))
    half = [(0, .60), (.22, .585), (.42, .44), (.545, .20), (.60, -.03), (.56, -.24), (.43, -.41), (.27, -.55), (.13, -.645), (0, -.66)]
    head = poly(X, Y, smooth(half + [(-x, y) for x, y in half[-2:0:-1]])); m = cover(head)
    body = lerp(np.broadcast_to(np.array(orange, np.float32), c.shape), np.array(deep, np.float32), np.clip((A - .16) * 1.25 + np.clip(-Y - .1, 0, 1) * .5, 0, .85)); body = lerp(body, np.array((1., .60, .20), np.float32), np.clip(1 - np.hypot(X * 2.6, Y - .28) * 1.7, 0, .7)); put(body, m)
    cut = lambda d, soft=SOFT: np.minimum(cover(d, soft), m)
    put(cream, cut(ellipse(A, Y, .245, .225, .125, .070, .42), .03)); put(cream, cut(ellipse(A, Y, .50, -.22, .125, .23, -.25), .10)); put(cream, cut(ellipse(A, Y, .155, -.355, .20, .165, .12), .04)); put(cream, cut(ellipse(X, Y, 0, -.54, .17, .13), .05))   # brows, cheeks, muzzle, chin
    marks = [([(.0, .58), (.0, .50), (.0, .37)], .020), ([(.05, .57), (.075, .47), (.045, .34)], .022), ([(.13, .565), (.17, .47), (.11, .36)], .024), ([(.23, .53), (.27, .44), (.20, .345)], .024), ([(.06, .30), (.10, .245), (.055, .17)], .016),
             ([(.555, .20), (.45, .22), (.36, .29)], .026), ([(.60, .05), (.50, .07), (.425, .14)], .026), ([(.60, -.10), (.50, -.05), (.42, .01)], .026), ([(.575, -.22), (.47, -.17), (.385, -.09)], .026), ([(.50, -.35), (.42, -.28), (.36, -.18)], .024), ([(.40, -.45), (.345, -.40), (.32, -.31)], .018), ([(.345, .47), (.36, .40), (.31, .33)], .018)]
    for p, w in marks: put(black, cut(stroke(A, Y, p, w)))
    put((.86, .36, .07), cut(poly(A, Y, smooth([(-.2, .12), (.075, .12), (.085, -.05), (.115, -.17), (-.2, -.17)])), .05) * .35)                                                   # bridge of the nose
    eye = np.maximum(ellipse(A, Y, .232, .052, .122, .082, .34), (Y - (.082 + .42 * (A - .232))) * .92); put(black, cut(eye - .026)); put(black, cut(stroke(A, Y, [(.085, .005), (.20, .105), (.385, .185)], .034))); put(black, cut(stroke(A, Y, [(.15, .02), (.10, -.03), (.085, -.12)], .017)))
    glow = np.hypot(A - .232, Y - .055); iris = lerp(np.broadcast_to(np.array((1., .86, .22), np.float32), c.shape), np.array((.80, .40, .02), np.float32), np.clip(glow / .095, 0, 1) ** 2); put(iris, cut(eye)); put(black, np.minimum(cover(glow - .034), cover(eye))); put((1, 1, .95), cover(np.hypot(X - (np.sign(X) * .232 - .022), Y - .066) - .012))
    nose = poly(X, Y, smooth([(-.115, -.165), (.115, -.165), (.085, -.235), (0, -.285), (-.085, -.235)], 2)); put((.55, .22, .18), cut(nose)); put(black, cut(ellipse(A, Y, .05, -.225, .026, .015, .5))); put(black, cut(nose - .010) - cut(nose))
    put(black, cut(stroke(A, Y, [(-.001, -.28), (0, -.34), (.0, -.385)], .012))); put(black, cut(stroke(A, Y, [(-.02, -.385), (.10, -.40), (.225, -.475)], .017)))
    for i in range(3):
        for k in range(3): put(black, cut(np.hypot(A - (.115 + k * .055), Y - (-.315 - i * .034 - k * .006)) - .0085))
    side = np.clip((X + .16) * 1.75, 0, 1) ** 1.2 * .965; c *= (1 - side)[..., None]                                                                                                # one half stays in the dark
    put((1., .74, .12), np.minimum(cover(eye), cover(.034 - glow)) * (X > 0) * .75); rim = np.clip(1 - np.abs(head + .012) / .02, 0, 1) * m * (X > .1); c = lerp(c, np.array((.45, .20, .06), np.float32), rim * .55)
    return c, a

def back():
    d = np.hypot(X + .22, Y - .10); return lerp(np.broadcast_to(np.array((.115, .20, .13), np.float32), (N, N, 3)), np.array((.012, .022, .016), np.float32), np.clip(d * .95, 0, 1))

def save(name, rgb, alpha, size, path=None):
    k = N // size if N % size == 0 else 0
    pre = np.concatenate([rgb * alpha[..., None], alpha[..., None]], 2)
    if k: pre = pre.reshape(size, k, size, k, 4).mean((1, 3))
    else: i = (np.arange(size * 3) + .5) * N / (size * 3); i = i.astype(int); pre = pre[i][:, i].reshape(size, 3, size, 3, 4).mean((1, 3))
    al = pre[..., 3:]; px = np.concatenate([pre[..., :3] / np.maximum(al, 1e-4), al], 2)[::-1]; im = bpy.data.images.new(name, size, size, alpha=True); im.pixels.foreach_set(np.clip(px, 0, 1).astype(np.float32).ravel()); im.filepath_raw = path or os.path.join(OUT, name + '.png'); im.file_format = 'PNG'; im.save()

rgb, a = face(); b = back(); one = np.ones((N, N), np.float32); save('icon', lerp(b, rgb, a), one, 512)
# Android cuts away up to a third of the picture: the face is drawn smaller in the layers.
i = np.clip(((np.arange(N) + .5 - N / 2) / .72 + N / 2), 0, N - 1).astype(int); inside = np.abs((np.arange(N) + .5 - N / 2) / .72) < N / 2; sa = a[i][:, i] * inside[:, None] * inside[None]; save('icon_front', rgb[i][:, i], sa, 432); save('icon_back', b, one, 432)
P = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
if P: save('preview', lerp(b, rgb, a), one, 432, P[0])
print('REPORT app icon written to', OUT)
