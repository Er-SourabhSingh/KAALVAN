"""Button pictures, drawn by us from lines and circles. White on clear, 256 x 256.
Run: blender -b --factory-startup -P icons.py -- [sheet.png]"""
import bpy, math, os, sys
import numpy as np
OUT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', '_Project', 'Resources', 'Icons')); os.makedirs(OUT, exist_ok=True)
N = 256; y, x = np.mgrid[0:N, 0:N]; x = (x + .5) / N * 100; y = (y + .5) / N * 100            # 0..100, y goes up

def line(pts, w=7., close=False):
    d = np.full((N, N), 1e9); pts = list(pts) + ([pts[0]] if close else [])
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        dx, dy = bx - ax, by - ay; t = np.clip(((x - ax) * dx + (y - ay) * dy) / max(dx * dx + dy * dy, 1e-6), 0, 1); d = np.minimum(d, np.hypot(x - ax - t * dx, y - ay - t * dy))
    return d - w / 2
def disc(cx, cy, r): return np.hypot(x - cx, y - cy) - r
def ring(cx, cy, r, w): return np.abs(np.hypot(x - cx, y - cy) - r) - w / 2
def poly(pts):
    inside = np.zeros((N, N), bool)
    for (ax, ay), (bx, by) in zip(pts, pts[1:] + pts[:1]):
        c = ((ay > y) != (by > y)); xs = (bx - ax) * (y - ay) / (by - ay if by != ay else 1e-9) + ax; inside ^= c & (x < xs)
    return np.where(inside, -1, 1) * (line(pts, 0, True))
def u(*s): return np.minimum.reduce(s)
def cut(a, b): return np.maximum(a, -b)
arc = lambda cx, cy, r, a, b, n=20: [(cx + r * math.cos(math.radians(a + (b - a) * i / n)), cy + r * math.sin(math.radians(a + (b - a) * i / n))) for i in range(n + 1)]

I = dict(
    run=u(disc(62, 83, 8.5), line([(57, 70), (47, 46)], 13), line([(56, 68), (71, 58), (82, 66)], 7), line([(55, 67), (38, 66), (31, 53)], 7), line([(48, 46), (65, 37), (61, 16), (70, 15)], 8.5), line([(47, 46), (38, 29), (18, 28), (15, 34)], 8.5)),
    crouch=u(disc(60, 67, 8.5), line([(53, 56), (37, 37)], 14), line([(54, 54), (68, 44), (66, 31)], 7), line([(38, 36), (62, 30), (54, 14), (64, 13)], 8.5), line([(37, 35), (30, 14), (40, 13)], 8.5), line([(84, 80), (84, 52)], 5), line([(76, 60), (84, 50), (92, 60)], 5)),
    jump=u(disc(55, 84, 8.5), line([(52, 71), (47, 50)], 13), line([(53, 69), (68, 76), (77, 89)], 7), line([(51, 69), (36, 74), (29, 87)], 7), line([(49, 49), (65, 46), (62, 30)], 8.5), line([(46, 49), (35, 38), (22, 44)], 8.5), line([(28, 12), (72, 12)], 6)),
    climb=u(line([(76, 6), (76, 94)], 17), line([(76, 70), (94, 84)], 7), disc(43, 78, 8.5), line([(43, 65), (39, 42)], 13), line([(46, 64), (64, 80)], 7), line([(44, 60), (62, 56)], 7), line([(40, 42), (58, 40), (63, 27)], 8.5), line([(38, 41), (36, 22), (55, 14)], 8.5)),
    down=u(line([(50, 88), (50, 22)], 11), line([(24, 46), (50, 18), (76, 46)], 11)),
    aim=u(ring(50, 50, 30, 6), line([(50, 94), (50, 68)], 6), line([(50, 6), (50, 32)], 6), line([(6, 50), (32, 50)], 6), line([(94, 50), (68, 50)], 6), disc(50, 50, 5)),
    fire=u(poly([(8, 42), (54, 42), (66, 47), (70, 52), (66, 57), (54, 62), (8, 62)]), line([(78, 52), (94, 52)], 6), line([(75, 66), (88, 78)], 6), line([(75, 38), (88, 26)], 6)),
    load=u(*[cut(poly([(a, 12), (a + 15, 12), (a + 15, 62), (a + 12, 78), (a + 7.5, 88), (a + 3, 78), (a, 62)]), poly([(a - 2, 20), (a + 17, 20), (a + 17, 24), (a - 2, 24)])) for a in (17, 42.5, 68)]),
    map=u(line([(10, 22), (10, 82), (37, 72), (63, 84), (90, 74), (90, 14), (63, 24), (37, 12)], 6, True), line([(37, 72), (37, 12)], 5), line([(63, 84), (63, 24)], 5)),
    pause=u(line([(34, 24), (34, 76)], 14), line([(66, 24), (66, 76)], 14)),
    talk=u(cut(cut(np.hypot((x - 50) / 1.25, y - 56) - 32, u(disc(32, 56, 5.5), disc(50, 56, 5.5), disc(68, 56, 5.5))), disc(0, 0, 1)), poly([(24, 38), (48, 28), (20, 10)])),
    light=cut(poly([(50, 96), (60, 76), (74, 60), (80, 40), (72, 20), (50, 8), (28, 20), (20, 40), (28, 58), (38, 62), (40, 78)]), poly([(50, 54), (60, 38), (62, 26), (50, 16), (38, 26), (40, 38)])),
    door=u(line([(22, 8), (22, 92), (70, 92), (70, 8)], 7), poly([(30, 84), (56, 74), (56, 6), (30, 12)]), line([(8, 8), (92, 8)], 6)),
    store=u(line([(14, 62), (50, 70), (86, 62)], 7), line([(22, 60), (22, 14), (78, 14), (78, 60)], 7), poly([(8, 60), (18, 88), (82, 88), (92, 60)]), line([(42, 14), (42, 40), (58, 40), (58, 14)], 6)),
    lead=u(np.maximum(np.hypot((x - 56) / 1.55, y - 44) - 19, 0 * x - 1), line([(33, 48), (22, 68)], 13), disc(18, 74, 10), line([(20, 82), (30, 95)], 6), line([(38, 34), (38, 8)], 7.5), line([(50, 30), (50, 8)], 7.5), line([(68, 30), (68, 8)], 7.5), line([(79, 36), (79, 8)], 7.5), line([(83, 52), (92, 62)], 6)),
    swap=u(line([(16, 64), (80, 64)], 8), line([(64, 82), (84, 64), (64, 48)], 8), line([(84, 32), (20, 32)], 8), line([(36, 50), (16, 32), (36, 14)], 8)),
    drink=cut(u(poly([(50, 96), (24, 52), (76, 52)]), disc(50, 38, 29)), line(arc(50, 38, 17, 190, 260), 6)),
    meat=u(np.hypot((x - 38) / 1.15, y - 60) - 26, line([(56, 42), (80, 18)], 11), disc(84, 21, 8), disc(77, 13, 8)),
    cook=u(line([(12, 60), (88, 60)], 6), np.hypot((x - 50) / 1.9, y - 60) - 13, poly([(50, 44), (60, 28), (56, 12), (50, 8), (44, 12), (40, 28)]), poly([(28, 34), (36, 20), (32, 8), (24, 8), (20, 20)]), poly([(72, 34), (80, 20), (76, 8), (68, 8), (64, 20)]), line([(12, 60), (12, 82)], 6), line([(88, 60), (88, 82)], 6)),
    bag=cut(u(poly([(20, 10), (14, 54), (22, 66), (78, 66), (86, 54), (80, 10)]), line(arc(50, 62, 22, 0, 180), 7)), u(line([(18, 46), (82, 46)], 4), line([(50, 50), (50, 36)], 7))),
    deer=u(np.hypot((x - 50) / .62, (y - 34)) - 25, line([(50, 52), (50, 58)], 22), line([(38, 56), (20, 62)], 9), line([(62, 56), (80, 62)], 9), line([(43, 62), (34, 80), (38, 94)], 6), line([(57, 62), (66, 80), (62, 94)], 6), line([(35, 80), (24, 88)], 5), line([(65, 80), (76, 88)], 5)),
    post=u(line([(12, 22), (12, 76), (88, 76), (88, 22)], 7, True), line([(14, 74), (50, 44), (86, 74)], 6)),
    chat=u(cut(np.hypot((x - 38) / 1.2, y - 64) - 25, u(disc(26, 64, 4), disc(38, 64, 4), disc(50, 64, 4))), poly([(16, 52), (32, 42), (12, 30)]), cut(np.hypot((x - 68) / 1.1, y - 36) - 20, np.hypot((x - 38) / 1.2, y - 64) - 30), poly([(88, 28), (76, 18), (92, 8)])),
    you=poly([(50, 96), (82, 10), (50, 28), (18, 10)]),
    goal=cut(u(poly([(50, 4), (22, 48), (78, 48)]), disc(50, 62, 31)), disc(50, 62, 12)),
    north=u(line([(28, 14), (28, 86), (72, 14), (72, 86)], 13)),
    look=u(np.maximum(np.abs(np.hypot(x - 50, y - 14) - 48) - 4, 40 - y), np.maximum(np.abs(np.hypot(x - 50, y - 86) - 48) - 4, y - 60), disc(50, 50, 12)),
)
def save(name, a, w=N, h=N, path=None):
    px = np.ones((h, w, 4), np.float32); px[..., 3] = a; im = bpy.data.images.new(name, w, h, alpha=True); im.alpha_mode = 'STRAIGHT'; im.pixels.foreach_set(px.ravel()); im.filepath_raw = path or os.path.join(OUT, name + '.png'); im.file_format = 'PNG'; im.save()
tiles = []
for n, d in I.items(): a = np.clip(.5 - d / 100 * N, 0, 1); save(n, a); tiles.append(a)
arg = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
if arg:
    while len(tiles) % 6: tiles.append(np.zeros((N, N)))
    rows = [np.hstack(tiles[i:i + 6]) for i in range(0, len(tiles), 6)]; s = np.vstack(rows[::-1]); px = np.zeros((*s.shape, 4), np.float32); px[..., :3] = (s * .9 + .1)[..., None]; px[..., 3] = 1; im = bpy.data.images.new('s', s.shape[1], s.shape[0]); im.pixels.foreach_set(px.ravel()); im.filepath_raw = arg[0]; im.file_format = 'PNG'; im.save()
print('REPORT icons', ' '.join(I))
