"""Corbett's movements, made by rules: planted feet stay where they are, legs follow by two-bone IK.

People of people.py use the same rules with their own list of movements.

Run:  blender -b <output folder>/corbett.blend -P corbett_moves.py -- <output folder> [check] [video] [export]
check: contact sheets, video: frames for every clip, export: writes Corbett.fbx and its pictures into the Unity project.
"""
import bpy, math, os, shutil, sys
import numpy as np
from mathutils import Matrix, Vector, Quaternion
A = sys.argv[sys.argv.index('--') + 1:]; OUT = os.path.abspath(A[0]); FPS = 30; sc = bpy.context.scene; sc.render.fps = FPS
NAME = next(o.name for o in bpy.data.objects if o.type == 'ARMATURE'); low_ = NAME.lower(); OTHER = NAME != 'Corbett'; rig, body = bpy.data.objects[NAME], bpy.data.objects[NAME + 'Body']; B = rig.data.bones; H0 = {b.name: b.head_local.copy() for b in B}; R0 = {b.name: b.matrix_local.to_3x3() for b in B}; order = [b.name for b in B if b.parent] ; X = Vector((1, 0, 0)); rad = math.radians
order.sort(key=lambda n: len(B[n].parent_recursive))
rot = lambda deg, ax: Matrix.Rotation(rad(deg), 3, ax)
SOLE_Z = 0.; ANKLE = H0['foot_l']; BALL = Vector((H0['ball_l'].x, H0['ball_l'].y, 0)); HEEL = Vector((ANKLE.x, ANKLE.y + .055, 0))

# speed m/s, frames in one stride, share of the stride a foot is planted, hip drop, bob, lean, foot half width, how far ahead the foot lands (share), heel lift in swing
MOVES = dict(
    Walk=dict(v=1.8, n=29, duty=.60, drop=.055, bob=.018, lean=4, wide=.075, ahead=.425, lift=.09, strike=16, off=52, yaw=6, arm=24, flex=22, flexs=9, curl=16, flight=0),
    Jog=dict(v=3.5, n=22, duty=.38, drop=.085, bob=.035, lean=9, wide=.060, ahead=.37, lift=.25, strike=3, off=52, yaw=8, arm=32, flex=82, flexs=12, curl=52, flight=1),
    Run=dict(v=5.5, n=19, duty=.29, drop=.095, bob=.040, lean=13, wide=.050, ahead=.37, lift=.38, strike=-4, off=56, yaw=11, arm=46, flex=92, flexs=16, curl=60, flight=1),
    Crouch=dict(v=.9, n=36, duty=.66, drop=.33, bob=.010, lean=33, wide=.095, ahead=.50, lift=.09, strike=4, off=34, yaw=5, arm=12, flex=58, flexs=6, curl=30, flight=0))

if OTHER:                                                                    # shorter legs, calmer steps
    SH = H0['pelvis'].z / .98; WOMAN = 'thigh_l' in H0 and NAME in ('Basanti', 'Hira', 'Parvati')
    MOVES = dict(
        Walk=dict(MOVES['Walk'], v=1.15, n=32, duty=.62, drop=.035, bob=.012, lean=3, lift=.07, strike=10, off=44, arm=12 if WOMAN else 18, yaw=4),
        Run=dict(MOVES['Jog'], v=3.4 if WOMAN else 4.2, n=21, duty=.36, drop=.075, lift=.20, off=48, lean=11))
    for q in MOVES.values(): q.update({w: q[w] * SH for w in ('drop', 'bob', 'wide', 'lift')})

def smooth(t): t = min(max(t, 0), 1); return t * t * (3 - 2 * t)
def foot(side, ph, m):
    """Ankle position and pitch (toe down is positive) at phase ph, which starts when the foot lands."""
    T = m['n'] / FPS; st = m['duty'] * T; v = m['v']; x = side * m['wide']; travel = v * st
    def planted(u):
        y = -(m['ahead'] * travel) + v * st * u - .03                    # -Y is forward, so the ground moves towards +Y
        land, rise = .16, .52
        if u < land: p = -m['strike'] * (1 - smooth(u / land)); piv = HEEL if m['strike'] > 0 else BALL
        elif u < rise: p, piv = 0, BALL
        else: p = m['off'] * ((u - rise) / (1 - rise)) ** 1.6; piv = BALL
        a = Vector((0, y, 0)) + piv - ANKLE + rot(p, 'X') @ (ANKLE - piv); a.x = x; a.z += ANKLE.z; return Vector((a.x, a.y, a.z)), p
    if ph < m['duty']: return *planted(ph / m['duty']), True
    s = (ph - m['duty']) / (1 - m['duty']); (a, pa), (b, pb) = planted(1), planted(0); a1, b1 = planted(.99)[0], planted(.01)[0]; k = (1 - m['duty']) / m['duty'] / .01 * .75; va, vb = (a - a1) * k, (b1 - b) * k
    h = [2 * s ** 3 - 3 * s ** 2 + 1, s ** 3 - 2 * s ** 2 + s, -2 * s ** 3 + 3 * s ** 2, s ** 3 - s ** 2]; q = a * h[0] + va * h[1] * .55 + b * h[2] + vb * h[3] * .55; q.z = max(q.z, ANKLE.z * .9); q.z += m['lift'] * math.sin(math.pi * min(1, s ** (.60 if m['flight'] else .72))) ** 1.5
    p = pa + (pb - pa) * smooth(s * 1.15) + (18 if m['flight'] else 4) * math.sin(math.pi * min(1, s * 1.5)) * (s < .67); q.x = x; return q, p, False

def frame(d, f): z = d.normalized(); y = (f - z * f.dot(z)).normalized(); x = y.cross(z); return Matrix((x, y, z)).transposed()
def aim(n, child, d, f, f0=Vector((0, -1, 0))): return frame(d, f) @ frame(H0[child] - H0[n], f0).transposed()
def limb(a, t, l1, l2, pole):
    v = t - a; d = min(max(v.length, abs(l1 - l2) + .01), (l1 + l2) * .9985); over = v.length - d; v.normalize(); c = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d); p = (pole - v * pole.dot(v)).normalized(); return a + v * (l1 * c) + p * (l1 * math.sqrt(max(0, 1 - c * c))), over

def pose(m, ph, still=None):
    """Turns of every bone relative to rest, in the space of the figure."""
    c1, c2, s1 = math.cos(2 * math.pi * ph), math.cos(4 * math.pi * ph), math.sin(2 * math.pi * ph); D, P = {}, {}
    if still: br = still(ph); m = dict(m, **br.get('m', {}))
    hip = H0['pelvis'].copy(); st = m['duty']; mid = st / 2
    b2 = math.cos(4 * math.pi * (ph - mid))                                # highest in mid stance when walking, lowest when running
    hip.z -= m['drop'] - m['bob'] * b2 * (-1 if m['flight'] else 1); hip.x += (.022 if not m['flight'] else .008) * math.cos(2 * math.pi * (ph - mid)); hip.y += (.10 if m['drop'] > .3 else 0)
    if still: hip.z += br['z']; hip.x = br['x']
    yaw = -m['yaw'] * math.cos(2 * math.pi * (ph - .02)); lst = (3 if not m['flight'] else 4) * math.sin(2 * math.pi * (ph - .02)) * (0 if still else 1)
    if still: yaw = 0
    lean = m['lean'] + (0 if not m['flight'] else 2 * c2); D['pelvis'] = rot(yaw, 'Z') @ rot(lean * .35, 'X') @ rot(lst, 'Y'); P['pelvis'] = hip
    for n, k, y in (('spine_01', .60, .4), ('spine_02', .85, -.1), ('spine_03', 1.0, -.75)): D[n] = rot(yaw * y, 'Z') @ rot(lean * k + (br['chest'] * k if still else 0), 'X') @ rot(-lst * (1 - k) * .5, 'Y')
    look = br['look'] if still else 0; D['neck_01'] = rot(-yaw * .3 + look * .5, 'Z') @ rot(lean * .55, 'X'); D['head'] = rot(look, 'Z') @ rot(min(lean, 12) * .15 + (br['nod'] if still else 0), 'X')
    def head_of(n): p = B[n].parent.name; return P[p] + D[p] @ (H0[n] - H0[p])
    for n in ('spine_01', 'spine_02', 'spine_03', 'neck_01', 'head'): P[n] = head_of(n)
    over = 0; planted = {}
    for sd, S in (('l', 1), ('r', -1)):
        q = (ph + (0 if S > 0 else .5)) % 1
        if still: an, pi, pl = Vector((S * m['wide'] * 1.35, ANKLE.y + (-.03 if S > 0 else .05) * (3.2 if m['drop'] > .3 and 'toe' not in br else 1), ANKLE.z)), br.get('toe', 0), True
        else: an, pi, pl = foot(S, q, m)
        if still and m['drop'] > .3 and S < 0 and 'toe' not in br: an, pi = an + Vector((0, .035, .060)), 30
        t, k, f, bl = 'thigh_' + sd, 'calf_' + sd, 'foot_' + sd, 'ball_' + sd; P[t] = head_of(t); l1, l2 = (H0[k] - H0[t]).length, (H0[f] - H0[k]).length; out = .10 + (.20 if m['drop'] > .3 else 0); pole = Vector((S * out, -1, 0)); kn, o = limb(P[t], an, l1, l2, pole); over = max(over, o)
        D[t] = aim(t, k, kn - P[t], pole); P[k] = kn; D[k] = aim(k, f, an - kn, pole); P[f] = P[k] + D[k] @ (H0[f] - H0[k]); tw = rot(S * 6, 'Z'); D[f] = tw @ rot(pi, 'X'); P[bl] = head_of(bl); D[bl] = tw @ rot(pi if pi < 0 or not pl else pi * .08, 'X') if pl else tw @ rot(pi * .6, 'X'); planted[sd] = pl
        # Arm: opposite to the leg on the same side.
        sw = -m['arm'] * math.cos(2 * math.pi * (q - .02)) * (0 if still else 1); fx = m['flex'] + m['flexs'] * math.cos(2 * math.pi * (q - .5)); cl, ua, la, ha = 'clavicle_' + sd, 'upperarm_' + sd, 'lowerarm_' + sd, 'hand_' + sd; P[cl] = head_of(cl)
        if still: fx += br['chest'] * .6
        arms = br.get('hands', {}).get(sd) if still else None
        D[cl] = D['spine_03'] @ rot(S * (4 if m['flight'] else 7) - (S * br['chest'] * .7 if still else 0), 'Y'); P[ua] = head_of(ua); base = rot(yaw * -.75, 'Z') @ rot(lean * .35 if m['drop'] < .3 else 4, 'X'); swing = rot(-(-sw + (6 if m['flight'] else 2)) if False else sw + 3, 'X')
        d1 = base @ swing @ Vector((S * (.20 if m['flight'] else .17), 0, -1)); D[ua] = aim(ua, la, d1, base @ swing @ Vector((S * .25, -1, 0)), D0F[ua]); P[la] = head_of(la)
        d2 = base @ swing @ rot(-fx, 'X') @ Vector((S * (-.16 if m['flight'] else .02), 0, -1)); D[la] = aim(la, ha, d2, base @ swing @ rot(-fx, 'X') @ Vector((S * .30, -1, 0)), D0F[la]); P[ha] = head_of(ha); D[ha] = D[la]
        w = d2.normalized(); now = D[la] @ PALM[sd]; want = Vector((-S, .25, -.25)); now = (now - w * w.dot(now)).normalized(); want = (want - w * w.dot(want)).normalized()        # palms look at the body
        tw_ = math.atan2(w.dot(now.cross(want)), now.dot(want)); D[la] = Matrix.Rotation(tw_ * .5, 3, w) @ D[la]; D[ha] = Matrix.Rotation(tw_ * .5, 3, w) @ D[la]; P[ha] = head_of(ha)
        if arms:                                                             # the hand goes to a place, given from the middle of the shoulders in the turned chest
            (x_, y_, z_), out_, face_ = arms; goal = (P['upperarm_l'] if sd == 'r' and 'upperarm_l' in P else P[ua]).copy(); goal.x = P['spine_03'].x; goal = goal + D['spine_03'] @ (Vector((x_, y_, z_)) * SH); l1, l2 = (H0[la] - H0[ua]).length, (H0[ha] - H0[la]).length; el, o_ = limb(P[ua], goal, l1, l2, D['spine_03'] @ Vector(out_)); o_ = min(o_, 9)
            f_ = (goal - el).normalized(); D[ua] = aim(ua, la, el - P[ua], f_, D0F[ua]); P[la] = head_of(la); D[la] = aim(la, ha, goal - P[la], -(el - P[ua]).normalized() + f_ * .01, D0F[la]); w = (goal - el).normalized(); now = D[la] @ PALM[sd]; want = D['spine_03'] @ Vector(face_); now = (now - w * w.dot(now)).normalized(); want = (want - w * w.dot(want)).normalized(); tw_ = math.atan2(w.dot(now.cross(want)), now.dot(want)); D[la] = Matrix.Rotation(tw_ * .5, 3, w) @ D[la]; D[ha] = Matrix.Rotation(tw_ * .5, 3, w) @ D[la]; P[ha] = head_of(ha)
        palm = PALM[sd]
        for fi in ('thumb', 'index', 'middle', 'ring', 'pinky'):
            tot = 0
            for i in (1, 2, 3):
                n = f'{fi}_0{i}_{sd}'; tot += m['curl'] * ((.5, .8, .8)[i - 1] if fi != 'thumb' else .35) * (1 + .12 * ('index', 'middle', 'ring', 'pinky').index(fi) if fi != 'thumb' else 1); nx = f'{fi}_0{min(i + 1, 3)}_{sd}'; dr = (H0[f'{fi}_02_{sd}'] - H0[f'{fi}_01_{sd}']); ax = dr.cross(palm).normalized(); D[n] = D[ha] @ Matrix.Rotation(rad(tot), 3, ax); P[n] = head_of(n)
    return D, P, over, planted

# Forward direction of arm bones at rest: the side of the elbow bend. Palm direction from the knuckles.
D0F, PALM = {}, {}
for sd, S in (('l', 1), ('r', -1)):
    u, l, h = H0['upperarm_' + sd], H0['lowerarm_' + sd], H0['hand_' + sd]; a, b = (l - u).normalized(), (h - l).normalized(); D0F['upperarm_' + sd] = (b - a * a.dot(b)).normalized(); D0F['lowerarm_' + sd] = (-a + b * a.dot(b)).normalized()
    k = (H0['pinky_01_' + sd] - H0['index_01_' + sd]).cross(H0['middle_01_' + sd] - h) * S; PALM[sd] = k.normalized()
    if PALM[sd].z > 0: PALM[sd] = -PALM[sd]

def key(name, m, still=None, once=False):
    ac = bpy.data.actions.new(name); ac.use_fake_user = True; rig.animation_data_create().action = ac; worst = 0; N = m['n']; slip = []; last = None
    for pb in rig.pose.bones: pb.rotation_mode = 'QUATERNION'
    prev = {}
    for f in range(N + 1):
        D, P, over, pl = pose(m, f / N if once else (f % N) / N, still)
        if once: g, by = still(f / N)['after'](P['pelvis']); D = {n: g @ d for n, d in D.items()}; P['pelvis'] = by
        worst = max(worst, over); W = {'Root': Matrix.Identity(3)}; HP = {'Root': H0['Root'].copy()}
        for n in order:
            p = B[n].parent.name; W[n] = D.get(n, W[p]); HP[n] = HP[p] + W[p] @ (H0[n] - H0[p]); q = (R0[n].transposed() @ W[p].transposed() @ W[n] @ R0[n]).to_quaternion(); pb = rig.pose.bones[n]
            if n in prev and q.dot(prev[n]) < 0: q.negate()
            prev[n] = q; pb.rotation_quaternion = q; pb.keyframe_insert('rotation_quaternion', frame=f)
            if n == 'pelvis': pb.location = R0[n].transposed() @ (P[n] - HP[n]); pb.keyframe_insert('location', frame=f); HP[n] = P[n]
        if not still:
            for sd in 'lr':
                e = HP['ball_' + sd] + W['ball_' + sd] @ Vector((0, 0, 0)); e = e + W['foot_' + sd] @ (BALL - Vector((BALL.x, BALL.y, H0['ball_l'].z)))
                q = (f % N) / N; q = (q + (0 if sd == 'l' else .5)) % 1
                slip.append((sd, f, q, e.copy()))
    if not still:
        for sd in 'lr':
            z = [(f, q, e) for s, f, q, e in slip if s == sd and m['duty'] * .17 < q < m['duty'] * .97 and f < N]; y = [e.y - m['v'] * q * N / FPS for f, q, e in z]
            print(f"{name} {sd}: slip {100 * (max(y) - min(y)):.1f} cm, sole height {min(e.z for *_, e in z) * 100:.1f}..{max(e.z for *_, e in z) * 100:.1f} cm, leg too short by {worst * 100:.1f} cm")
    ac.frame_range = (0, N) if False else ac.frame_range; return ac

breathe = lambda ph: dict(z=-.004 * math.cos(2 * math.pi * ph * 2), x=.030 + .010 * math.sin(2 * math.pi * ph), chest=-1.6 * (.5 - .5 * math.cos(4 * math.pi * ph)), look=9 * math.sin(2 * math.pi * ph) * smooth(abs(math.sin(2 * math.pi * ph)) * 1.4), nod=1.2 * math.sin(2 * math.pi * ph + 1))
IDLE = dict(MOVES['Walk'], n=150, drop=.018, bob=0, lean=1.5, arm=0, flex=14, flexs=0, curl=17); CIDLE = dict(MOVES.get('Crouch', MOVES['Walk']), n=120, bob=0, lean=30, arm=0, flexs=0, wide=.085, drop=.40)
bpy.context.view_layer.objects.active = rig; ACTS = {k: key(k, m) for k, m in MOVES.items()}; ACTS['Idle'] = key('Idle', IDLE, breathe); LEN = {**{k: m['n'] for k, m in MOVES.items()}, 'Idle': 150}
if not OTHER: ACTS['CrouchIdle'] = key('CrouchIdle', CIDLE, breathe); LEN['CrouchIdle'] = 120
else:
    S2 = lambda ph, n=1, o=0: math.sin(2 * math.pi * (ph * n + o))
    def both(x, y, z, out=(.6, .2, -1), face=(-1, 0, 0)): return {'l': ((x, y, z), out, face), 'r': ((-x, y, z), (-out[0], *out[1:]), (-face[0], *face[1:]))}
    def talk(ph): b = breathe(ph); g = smooth(max(0, S2(ph)) * 1.6); b['nod'] = 3 * S2(ph, 3) * g; b['look'] *= .4; b['hands'] = {'r': ((-.17 - .05 * S2(ph, 2), -.20 - .13 * g, -.38 + .20 * g + .03 * S2(ph, 4)), (-.7, .3, -1), (.5, 0, 1))}; return b
    def greet(ph): b = breathe(ph); b['look'] = 0; b['nod'] = 9 * (.5 - .5 * math.cos(2 * math.pi * ph)); b['hands'] = both(.018, -.235, -.11, (1, .1, -.55), (-1, 0, 0)); return b
    def shout(ph): b = breathe(ph); b['chest'] = -7 * (.5 + .5 * S2(ph, 2)); b['nod'] = -9; b['look'] = 14 * S2(ph); w = .06 * S2(ph, 4); b['hands'] = both(.075, -.17, .125, (1, -.1, -.3), (-1, .3, 0)); b['hands']['r'] = ((-.30 + w, -.10, .46 + .05 * S2(ph, 4, .25)), (-1, -.2, 0), (0, -1, 0)); return b
    def drum(ph):
        b = breathe(ph); b['nod'] = 4 * abs(S2(ph, 2)); b['look'] *= .5; hit = lambda q: abs(math.sin(math.pi * q)) ** .6
        b['hands'] = {'l': ((.31, -.23, -.36 + .15 * hit(ph * 4)), (1, .3, -.4), (-1, 0, -.4)), 'r': ((-.31, -.23, -.36 + .15 * hit(ph * 4 + .5)), (-1, .3, -.4), (1, 0, -.4))}; return b
    def squat(ph): b = breathe(ph); b['x'] = 0; b['look'] *= 1.5; b['hands'] = both(.13, -.40, -.27 + .01 * S2(ph), (1, 0, -.1), (0, 0, -1)); return b
    def reap(ph): b = breathe(ph); b['x'] = .01 * S2(ph); b['look'] = 0; b['nod'] = 6; s = smooth(.5 - .5 * math.cos(2 * math.pi * ph)); b['hands'] = {'l': ((.10, -.44, -.42), (1, .2, 0), (-1, 0, 0)), 'r': ((-.34 + .36 * s, -.40 + .10 * math.sin(math.pi * s), -.44), (-1, .2, 0), (0, -.4, -1))}; return b
    I = lambda n, **q: dict(IDLE, n=n, wide=.075 * SH, **q)
    for n_, m_, f_ in (('Talk', I(150), talk), ('Greet', I(90), greet), ('Shout', I(120), shout), ('Drum', I(40), drum), ('Squat', I(150) | dict(drop=.62 * SH, lean=24, wide=.11 * SH), squat), ('Reap', I(60) | dict(drop=.17 * SH, lean=52, wide=.12 * SH), reap)): ACTS[n_] = key(n_, m_, f_); LEN[n_] = m_['n']
    def fall(t):
        """The knees give way and the body tips forward; it lies on its front, the head to one side."""
        a, r, e = smooth(t / .36), smooth((t - .24) / .46), smooth((t - .45) / .5); drop = (.02 + .40 * a * (1 - e)) * SH; go = lambda p, q, k: tuple(x + (y - x) * k for x, y in zip(p, q)); up = min(a, 1)
        def after(p): th = rad(88 * r); hp = p.z; return Matrix.Rotation(th, 3, 'X'), Vector((p.x, p.y - hp * math.sin(th) * .8, hp * math.cos(th) + .118 * SH * math.sin(th)))
        lh = go(go((.22, -.08, -.50), (.20, -.38, -.20), up), (.30, -.085, .13), e); rh = go(go((-.22, -.08, -.50), (-.20, -.34, -.26), up), (-.33, -.075, -.40), e)
        return dict(z=0, x=.02, chest=0, look=62 * e, nod=14 * a * (1 - e), toe=10 * a + 52 * e, m=dict(drop=drop, lean=2 + 26 * a * (1 - e), flex=20), after=after, hands={'l': (lh, (1, .2, -.4 + .4 * e), (0, -1, .1)), 'r': (rh, (-1, .3, -.5), (0, -1, 0))})
    ACTS['Fall'] = key('Fall', I(42), fall, True); LEN['Fall'] = 42

def stage():
    bpy.data.objects[NAME + 'Low'].hide_render = True
    for i, m in enumerate(body.data.materials):
        m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; b = n['Principled BSDF']; t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(OUT, low_ + '_albedo.png'), check_existing=True); t.image.alpha_mode = 'CHANNEL_PACKED'; l.new(t.outputs[0], b.inputs['Base Color'])
        if 'Hair' in m.name: l.new(t.outputs[1], b.inputs['Alpha']); m.surface_render_method = 'DITHERED'; b.inputs['Roughness'].default_value = .6
        else:
            r = n.new('ShaderNodeMath'); r.operation = 'SUBTRACT'; r.inputs[0].default_value = 1; l.new(t.outputs[1], r.inputs[1]); l.new(r.outputs[0], b.inputs['Roughness']); q = n.new('ShaderNodeTexImage'); q.image = bpy.data.images.load(os.path.join(OUT, low_ + '_normal.png'), check_existing=True); q.image.colorspace_settings.name = 'Non-Color'; k = n.new('ShaderNodeNormalMap'); l.new(q.outputs[0], k.inputs['Color']); l.new(k.outputs[0], b.inputs['Normal'])
    me = bpy.data.meshes.new('Floor'); s = 40; me.from_pydata([(-s, -s, 0), (s, -s, 0), (s, s, 0), (-s, s, 0)], [], [(0, 1, 2, 3)]); g = bpy.data.objects.new('Floor', me); sc.collection.objects.link(g); m = bpy.data.materials.new('Floor'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links
    c = n.new('ShaderNodeTexCoord'); ck = n.new('ShaderNodeTexChecker'); ck.inputs['Scale'].default_value = 2; ck.inputs[1].default_value = (.13, .115, .07, 1); ck.inputs[2].default_value = (.10, .09, .055, 1); l.new(c.outputs['Object'], ck.inputs[0]); l.new(ck.outputs[0], n['Principled BSDF'].inputs['Base Color']); n['Principled BSDF'].inputs['Roughness'].default_value = 1; me.materials.append(m)
    w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.42, .50, .56, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .75
    sun = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN')); sun.data.energy = 3.5; sun.data.angle = .03; sun.data.color = (1, .90, .74); sun.rotation_euler = (-Vector((.75, -.55, .75))).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(sun)
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam; sc.render.engine = 'BLENDER_EEVEE_NEXT'; sc.eevee.taa_render_samples = 8; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = .4; return cam, g

def shot(cam, path, f, t, lens, w, h):
    f, t = Vector(f), Vector(t); cam.location = f; cam.rotation_euler = (t - f).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens; sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.filepath = os.path.join(OUT, path); bpy.ops.render.render(write_still=True)
def use(k):
    rig.animation_data.action = ACTS[k]
    if ACTS[k].slots: rig.animation_data.action_slot = ACTS[k].slots[0]

if 'check' in A or 'video' in A: cam, floor = stage()
if 'check' in A:
    for k in ACTS:
        for i in range((2 if OTHER else 4) if 'Idle' not in k else 1):
            use(k); sc.frame_set(round(LEN[k] * i / (4 if OTHER else 8))); shot(cam, f'm_{k}_{i}.png' if not OTHER else f'm_{low_}_{k}_{i}.png', (4.2, -1.6, 1.15) if not OTHER else (2.9, -3.3, 1.3), (0, 0, .88), 62, 300, 480)
    if OTHER:
        use('Fall')
        for i, f in enumerate((8, 14, 20, 26, 42)): sc.frame_set(f); shot(cam, f'm_{low_}_Fall_{i}.png', (3.4, -2.6, 1.3), (0, -.45, .5), 45, 420, 480)
        sys.exit()
    use('Idle'); sc.frame_set(0); shot(cam, 'm_front.png', (.9, -4.2, 1.2), (0, 0, .90), 72, 540, 960); shot(cam, 'm_back.png', (-1.5, 4, 1.7), (0, 0, .92), 72, 540, 960); shot(cam, 'm_face.png', (.35, -1.2, 1.66), (.03, -.05, 1.61), 85, 720, 720)
if 'video' in A:
    os.makedirs(os.path.join(OUT, 'mf'), exist_ok=True); pick = [a for a in A if a in ACTS] or list(ACTS)
    for k in pick:
        use(k); N = LEN[k]; v = MOVES.get(k, {}).get('v', 0)
        for i in range(max(60, N) if v else 60): sc.frame_set(i % N); floor.location.y = (v * i / FPS) % 1.0; shot(cam, f'mf/{k}_{i:03d}.png', (4.2, -1.9, 1.15), (0, 0, .88), 50, 480, 480)
if 'export' in A:
    ART = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', '_Project', 'Art', 'People', NAME)); os.makedirs(ART, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); bpy.data.objects[NAME + 'Low'].hide_render = False; bpy.data.objects[NAME + 'Low'].select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=os.path.join(ART, NAME + '.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False, bake_anim=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_simplify_factor=0, mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y')
    for f in ('albedo', 'normal'): shutil.copy(os.path.join(OUT, f'{low_}_{f}.png'), ART)
    print('EXPORTED', os.listdir(ART))
