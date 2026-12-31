"""Goat, water buffalo, hill dog and ghooral, built with the tools of kakar.py from tables of measures (SPEC-25).

Run:  blender -b --factory-startup -P beasts.py -- <output folder> <Goat|Buffalo|Dog|Ghooral> [stills] [export]
Measures: f = forward, l = left, u = up, in the size of the barking deer; SIZE_IN_GAME says how much larger the game shows them.
Shaped from general knowledge of the animals, not from measured ones.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
text = open(os.path.join(HERE, 'kakar.py'), encoding='utf8').read(); mark = 'bpy.ops.wm.read_factory_settings(use_empty=True); scene'; tools, work = text.split(mark); work = mark + work
def swap(a, b):
    global work
    assert work.count(a) >= 1, a
    work = work.replace(a, b)
exec(compile(tools, 'kakar.py', 'exec')); KIND = ARGS[1]

LEGS = dict(
    slim=dict(fore=[('scapula', .165, .052, .49), ('humerus', .215, .062, .380), ('radius', .130, .062, .315), ('metacarpal', .150, .058, .180), ('forehoof', .155, .055, .048), (None, .182, .055, .010)],
              hind=[('femur', -.335, .057, .460), ('tibia', -.250, .074, .330), ('metatarsal', -.385, .062, .225), ('hindhoof', -.355, .057, .048), (None, -.328, .057, .010)]),
    heavy=dict(fore=[('scapula', .165, .070, .46), ('humerus', .215, .088, .345), ('radius', .130, .092, .275), ('metacarpal', .150, .086, .165), ('forehoof', .155, .083, .052), (None, .182, .083, .012)],
               hind=[('femur', -.335, .080, .435), ('tibia', -.250, .100, .300), ('metatarsal', -.385, .090, .205), ('hindhoof', -.355, .084, .052), (None, -.328, .084, .012)]),
    paw=dict(fore=[('scapula', .165, .048, .48), ('humerus', .215, .058, .375), ('radius', .130, .060, .300), ('metacarpal', .150, .056, .100), ('forehoof', .165, .055, .034), (None, .200, .055, .010)],
             hind=[('femur', -.335, .052, .445), ('tibia', -.245, .066, .315), ('metatarsal', -.390, .058, .155), ('hindhoof', -.350, .055, .034), (None, -.312, .055, .010)]))

def horn(*q): return [q]
K = dict(
Goat=dict(legs='slim', head=(.330, .640), pitch=-38, neck_bones=((.17, .455), (.265, .545), (.345, .625)), nose=(.475, .535), tail_bone=((-.42, .505), (-.480, .560)), eye=(.046, .0425, .0135),
    body=[(-.452, .468, .022, .025, .038), (-.432, .468, .058, .055, .085), (-.375, .458, .090, .080, .118), (-.29, .448, .108, .100, .142), (-.17, .438, .126, .106, .168), (-.03, .428, .128, .112, .172), (.09, .424, .108, .114, .150), (.17, .428, .088, .108, .126), (.23, .438, .064, .086, .096), (.27, .445, .035, .045, .05)],
    neck=[(.11, .438, .076, .098, .115), (.18, .482, .064, .082, .098), (.24, .530, .052, .066, .078), (.295, .582, .045, .054, .060), (.332, .622, .040, .044, .046), (.350, .640, .032, .034, .034)],
    skull=[(-.048, -.004, .018, .018, .02), (-.030, 0, .037, .034, .036), (.008, .003, .047, .041, .046), (.045, .001, .044, .038, .047), (.080, -.006, .034, .032, .041), (.115, -.013, .0265, .0265, .034), (.145, -.018, .0230, .0225, .0275), (.166, -.021, .0195, .0180, .0215), (.176, -.022, .010, .010, .012)],
    balls=[(.048, .034, .026, .020, .012, .011), (.018, .030, -.026, .034, .014, .024), (.160, .010, -.012, .013, .009, .010)], lumps=[(-.265, 0, .300, .050, .048, .040)],
    fore=[(.150, .042, .470, .058, .032), (.180, .057, .395, .060, .037), (.145, .063, .318, .040, .028), (.143, .060, .250, .0245, .0215), (.150, .058, .185, .0200, .0190), (.152, .056, .118, .0135, .0130), (.154, .055, .062, .0160, .0150), (.166, .055, .030, .0170, .0160), (.176, .055, .004, .0195, .0170)],
    hind=[(-.345, .042, .470, .078, .044), (-.320, .060, .405, .086, .048), (-.275, .072, .338, .060, .037), (-.310, .068, .280, .035, .025), (-.372, .062, .228, .0250, .0195), (-.368, .059, .158, .0160, .0145), (-.357, .057, .070, .0165, .0155), (-.345, .057, .032, .0175, .0165), (-.334, .057, .004, .0205, .0175)],
    tail=[(-.425, .505, .020, .026), (-.448, .528, .015, .026), (-.470, .556, .012, .022), (-.486, .582, .004, .010)], tubes=[[(.098, 0, -.018, .018, .015), (.094, 0, -.048, .0165, .0145), (.084, 0, -.082, .0135, .0120), (.074, 0, -.112, .0085, .0080), (.069, 0, -.126, .004, .004)]],
    horns=[(-.012, .018, .036, .0125), (-.034, .024, .066, .0115), (-.066, .032, .092, .0095), (-.104, .044, .100, .0068), (-.134, .056, .092, .0012)], ear=((-.014, .040, .016), (-.020, .096, -.030), .0240), hair=.0050, dish=.0,
    radii=dict(pelvis=.105, spine1=.125, chest=.120, neck1=.075, neck2=.055, head=.046, tail=.020, scapula=.048, humerus=.047, radius=.030, metacarpal=.017, forehoof=.016, femur=.062, tibia=.034, metatarsal=.017, hindhoof=.017), tris=4600,
    eat=(13, 55, 50, -34), fall=dict(mid=.43, half=.118, legs=.058), walk=.62, run=(5.6, 14)),
Ghooral=dict(legs='slim', head=(.322, .628), pitch=-32, neck_bones=((.17, .455), (.262, .540), (.338, .615)), nose=(.472, .540), tail_bone=((-.42, .505), (-.470, .42)), eye=(.048, .0410, .0120),
    body=[(-.450, .478, .022, .025, .035), (-.432, .476, .060, .056, .076), (-.375, .470, .092, .088, .112), (-.29, .460, .106, .110, .130), (-.17, .446, .114, .112, .142), (-.03, .434, .116, .110, .150), (.09, .426, .106, .108, .142), (.17, .428, .090, .106, .126), (.23, .438, .068, .086, .096), (.27, .446, .035, .045, .05)],
    neck=[(.11, .440, .080, .100, .114), (.18, .478, .070, .086, .098), (.24, .524, .059, .072, .080), (.29, .572, .050, .058, .062), (.326, .608, .044, .048, .048), (.344, .628, .034, .036, .036)],
    skull=[(-.050, -.002, .018, .018, .02), (-.032, 0, .036, .034, .036), (.006, .002, .045, .040, .046), (.045, 0, .043, .038, .047), (.078, -.007, .034, .031, .040), (.112, -.015, .0265, .0260, .032), (.142, -.020, .0230, .0220, .0260), (.163, -.022, .0190, .0180, .0205), (.174, -.023, .010, .010, .012)],
    balls=[(.050, .032, .023, .020, .012, .012), (.020, .029, -.026, .033, .014, .023), (.160, .010, -.014, .013, .009, .010)], lumps=[],
    fore=[(.150, .042, .475, .058, .033), (.180, .057, .400, .061, .039), (.145, .063, .322, .042, .030), (.143, .060, .252, .0260, .0225), (.150, .058, .187, .0210, .0200), (.152, .056, .118, .0145, .0140), (.154, .055, .062, .0165, .0155), (.166, .055, .030, .0175, .0165), (.176, .055, .004, .0200, .0175)],
    hind=[(-.345, .042, .480, .080, .044), (-.320, .060, .412, .090, .050), (-.275, .072, .343, .065, .040), (-.310, .068, .283, .037, .027), (-.372, .062, .230, .0260, .0205), (-.368, .059, .158, .0170, .0155), (-.357, .057, .070, .0170, .0160), (-.345, .057, .032, .0180, .0170), (-.334, .057, .004, .0210, .0180)],
    tail=[(-.410, .512, .020, .026), (-.436, .486, .015, .024), (-.456, .446, .011, .018), (-.468, .400, .004, .007)], tubes=[],
    horns=[(-.014, .016, .036, .0110), (-.030, .019, .058, .0098), (-.050, .023, .080, .0076), (-.074, .028, .098, .0046), (-.090, .031, .106, .0008)], ear=((-.022, .038, .024), (-.052, .084, .066), .0215), hair=.0042, dish=.0,
    radii=dict(pelvis=.100, spine1=.112, chest=.112, neck1=.078, neck2=.056, head=.046, tail=.018, scapula=.048, humerus=.048, radius=.032, metacarpal=.018, forehoof=.016, femur=.064, tibia=.036, metatarsal=.018, hindhoof=.017), tris=4500,
    eat=(13, 56, 50, -40), fall=dict(mid=.44, half=.108, legs=.058), walk=.62, run=(6.2, 14)),
Buffalo=dict(legs='heavy', head=(.395, .485), pitch=-30, neck_bones=((.17, .430), (.295, .452), (.410, .484)), nose=(.590, .385), tail_bone=((-.43, .475), (-.49, .27)), eye=(.050, .0590, .0130),
    body=[(-.470, .420, .034, .055, .055), (-.450, .426, .088, .082, .120), (-.385, .422, .132, .096, .165), (-.30, .412, .146, .102, .182), (-.17, .398, .170, .112, .206), (-.03, .388, .176, .122, .212), (.09, .388, .154, .134, .198), (.15, .394, .132, .140, .186), (.21, .402, .102, .118, .160), (.255, .410, .064, .080, .112), (.285, .412, .024, .032, .045)],
    neck=[(.11, .404, .104, .118, .172), (.18, .418, .086, .098, .150), (.25, .434, .070, .080, .124), (.32, .454, .059, .064, .098), (.385, .474, .053, .052, .072), (.415, .486, .040, .038, .042)],
    skull=[(-.052, 0, .026, .024, .026), (-.034, .001, .054, .042, .044), (.010, .002, .064, .047, .055), (.058, -.002, .057, .043, .056), (.108, -.009, .045, .037, .048), (.158, -.014, .0385, .0330, .0400), (.198, -.017, .0410, .0320, .0370), (.226, -.018, .0370, .0270, .0300), (.241, -.018, .016, .013, .015)],
    balls=[(.042, .049, .026, .024, .014, .013), (.015, .042, -.030, .044, .019, .034), (.216, .021, .002, .017, .013, .013), (-.030, .044, .030, .024, .022, .020)], lumps=[(-.250, 0, .232, .062, .060, .040), (-.36, .090, .478, .044, .032, .028)],
    fore=[(.150, .066, .440, .078, .050), (.178, .084, .360, .080, .056), (.150, .092, .280, .056, .043), (.145, .089, .222, .0385, .0335), (.150, .086, .168, .0330, .0310), (.152, .084, .112, .0235, .0230), (.154, .083, .066, .0275, .0265), (.164, .083, .034, .0290, .0285), (.172, .083, .004, .0340, .0320)],
    hind=[(-.345, .072, .440, .112, .064), (-.325, .092, .370, .116, .066), (-.285, .102, .298, .082, .053), (-.315, .098, .246, .049, .038), (-.373, .090, .204, .0375, .0300), (-.368, .087, .146, .0265, .0245), (-.357, .084, .072, .0280, .0270), (-.345, .084, .036, .0300, .0295), (-.334, .084, .004, .0350, .0330)],
    tail=[(-.445, .486, .022, .024), (-.484, .452, .014, .015), (-.502, .380, .0105, .0105), (-.504, .310, .0090, .0090), (-.503, .262, .0110, .0110), (-.500, .220, .0130, .0130), (-.496, .182, .0050, .0050)], tubes=[],
    horns=[(-.030, .046, .024, .0190), (-.056, .088, .030, .0185), (-.100, .128, .044, .0165), (-.146, .138, .076, .0130), (-.172, .112, .110, .0085), (-.168, .080, .128, .0016)], ear=((-.018, .056, .008), (-.034, .134, -.012), .0255), hair=.0012, dish=.010,
    radii=dict(pelvis=.140, spine1=.170, chest=.165, neck1=.108, neck2=.076, head=.062, tail=.016, scapula=.070, humerus=.068, radius=.043, metacarpal=.028, forehoof=.027, femur=.095, tibia=.050, metatarsal=.028, hindhoof=.028), tris=5400,
    eat=(8, 32, 31, -24), fall=dict(mid=.385, half=.165, legs=.086, drop=.14, neck=(16, 14, 6)), walk=.46, run=(2.5, 17)),
Dog=dict(legs='paw', head=(.318, .600), pitch=-20, neck_bones=((.17, .455), (.250, .525), (.326, .590)), nose=(.470, .540), tail_bone=((-.40, .500), (-.490, .600)), eye=(.056, .0315, .0185),
    body=[(-.440, .462, .022, .025, .035), (-.420, .462, .060, .050, .072), (-.365, .458, .086, .072, .102), (-.29, .454, .092, .078, .106), (-.17, .448, .094, .084, .108), (-.03, .436, .108, .096, .138), (.09, .424, .112, .108, .158), (.17, .424, .098, .108, .142), (.23, .436, .076, .088, .106), (.27, .446, .040, .046, .055)],
    neck=[(.11, .444, .094, .104, .122), (.18, .484, .086, .094, .110), (.235, .526, .076, .080, .094), (.285, .566, .064, .062, .072), (.325, .600, .053, .048, .052), (.345, .615, .036, .034, .036)],
    skull=[(-.054, 0, .024, .024, .024), (-.036, .002, .050, .042, .040), (.002, .004, .060, .049, .050), (.036, .002, .055, .045, .050), (.062, -.006, .043, .034, .044), (.088, -.012, .0345, .0275, .0370), (.118, -.015, .0310, .0250, .0330), (.142, -.015, .0275, .0240, .0290), (.153, -.014, .018, .018, .019)],
    balls=[(.044, .024, .032, .018, .012, .010), (.016, .038, -.022, .036, .018, .024), (.150, 0, .004, .010, .013, .010), (.105, .016, -.030, .030, .014, .014)], lumps=[],
    fore=[(.150, .042, .465, .064, .038), (.180, .056, .390, .064, .042), (.145, .061, .310, .046, .034), (.138, .060, .240, .0320, .0290), (.145, .058, .170, .0260, .0245), (.150, .056, .110, .0215, .0210), (.156, .055, .060, .0205, .0215), (.172, .055, .030, .0260, .0250), (.186, .055, .012, .0300, .0260)],
    hind=[(-.345, .040, .465, .078, .046), (-.318, .055, .395, .090, .052), (-.272, .065, .325, .064, .042), (-.305, .064, .255, .039, .031), (-.375, .059, .175, .0280, .0240), (-.378, .057, .130, .0215, .0205), (-.366, .055, .070, .0200, .0205), (-.350, .055, .032, .0250, .0245), (-.332, .055, .012, .0290, .0260)],
    tail=[(-.415, .500, .024, .028), (-.452, .522, .030, .032), (-.486, .562, .037, .037), (-.494, .612, .040, .039), (-.470, .654, .038, .037), (-.428, .668, .032, .031), (-.392, .652, .022, .022), (-.372, .630, .009, .009)], tubes=[],
    horns=[], ear=((-.006, .042, .030), (.012, .074, -.022), .0240), hair=.0048, dish=.0,
    radii=dict(pelvis=.095, spine1=.100, chest=.115, neck1=.090, neck2=.066, head=.050, tail=.036, scapula=.052, humerus=.050, radius=.034, metacarpal=.022, forehoof=.024, femur=.062, tibia=.036, metatarsal=.022, hindhoof=.024), tris=4600,
    eat=(9, 40, 34, -18), fall=dict(mid=.43, half=.100, legs=.055), walk=.72, run=(6.0, 13)))[KIND]

HEAD_O, HEAD_PITCH = K['head'], rad(K['pitch']); n0, n1, n2 = K['neck_bones']; EYE = K['eye']
SPINE = {'root': ((-.33, .42), (-.33, .50), None), 'pelvis': ((-.33, .465), (-.20, .465), 'root'), 'spine1': ((-.20, .465), (-.03, .455), 'pelvis'), 'chest': ((-.03, .455), n0, 'spine1'), 'neck1': (n0, n1, 'chest'), 'neck2': (n1, n2, 'neck1'), 'head': (n2, K['nose'], 'neck2'), 'tail': (*K['tail_bone'], 'pelvis')}
SPINE = {n: ((W(a[0]), a[1]), (W(b[0]), b[1]), p) for n, (a, b, p) in SPINE.items()}; FORE, HIND = ([(n, W(f), l, u) for n, f, l, u in LEGS[K['legs']][k]] for k in ('fore', 'hind'))
EAR = {s: (H(K['ear'][0][0], k * K['ear'][0][1], K['ear'][0][2]), H(K['ear'][1][0], k * K['ear'][1][1], K['ear'][1][2])) for s, k in (('L', 1), ('R', -1))}

def flesh():
    X, Z = Vector((1, 0, 0)), Vector((0, 0, 1)); bm = bmesh.new(); loft(bm, [(B(f, 0, u), X, Z, w, hu, hd) for f, u, w, hu, hd in curve(K['body'], 2)])
    nk = curve(K['neck'], 2); c = [B(p[0], 0, p[1]) for p in nk]; rings = []
    for i, p in enumerate(nk): d = (c[min(i + 1, len(c) - 1)] - c[max(i - 1, 0)]).normalized(); up = d.cross(X); up = up if up.z > 0 else -up; rings.append((c[i], X, up, p[2], p[3], p[4]))
    loft(bm, rings); hu = (H(0, 0, 1) - H(0, 0, 0)).normalized(); loft(bm, [(H(a, 0, u), X, hu, w, t, b) for a, u, w, t, b in curve(K['skull'], 2)])
    for q in K['tubes']: tube(bm, [H(a, l, u) for a, l, u, _, _ in q], [(d, w) for *_, d, w in q], 10)
    for s in (1, -1):
        for a, l, u, *size in K['balls']: ball(bm, H(a, s * l, u), size)
        for f, l, u, *size in K['lumps']: ball(bm, B(f, s * l, u), size)
        limb(bm, K['fore'], s); limb(bm, K['hind'], s)
    tube(bm, [B(f, 0, u) for f, u, _, _ in K['tail']], [(a, b) for *_, a, b in K['tail']])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('KakarBody'); bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new('KakarBody', me); bpy.context.collection.objects.link(ob); bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    mod(ob, 'REMESH', mode='VOXEL', voxel_size=.0044); mod(ob, 'SMOOTH', factor=.5, iterations=14); carve(ob); return ob

def arrays(me): n = len(me.vertices); out = []; [(me.vertices.foreach_get(k, a := np.empty(n * 3, np.float32)), out.append(a.reshape(-1, 3))) for k in ('co', 'normal')]; return out
END = K['skull'][-1][0]; LIPU = K['skull'][-2][1] - .006; LIP = lambda a: np.interp(a, (END - .09, END - .04, END), (LIPU - .001, LIPU - .006, LIPU - .003))
def carve(ob):
    me = ob.data; co, no = arrays(me); h = to_head(co); h[:, 1] = np.abs(h[:, 1]); near = lambda c, r: np.exp(-(((h - np.array(c)) / np.array(r)) ** 2).sum(-1)); st = T.step
    b = -.0055 * near(EYE, (.014, .016, .011)) - .0035 * near((END - .006, .010 if KIND != 'Buffalo' else .019, LIPU + .016), (.005, .005, .004)) - .0022 * np.exp(-((h[:, 2] - LIP(h[:, 0])) / .0022) ** 2) * (h[:, 0] > END - .085) * (h[:, 0] < END + .02) * (np.abs(h[:, 1]) < .06)
    f, l, u = UNW(-co[:, 1]), np.abs(co[:, 0]), co[:, 2]; face = (h[:, 0] > -.02) & (h[:, 2] > -.07); b -= K['dish'] * np.exp(-((f + .235) / .050) ** 2 - ((u - .440) / .045) ** 2) * (l > .06)     # hollow before the hip
    coat = K['hair'] * st(.0, .10, l + .10 * (f < .25)) * np.where(u > .16, 1, .25) * ~face; q = co * np.array([1, 1, .35], np.float32); b += coat * ((T.noise(q, 55) - .5) * 1.1 + (T.noise(q, 120) - .5) * .9)                                    # locks of hair, hanging down
    if KIND == 'Dog': b += .010 * np.exp(-((f - .20) / .09) ** 2) * (u > .36) * (u < .60) * ~face + .008 * np.exp(-((f + .36) / .06) ** 2) * (u < .44) * (u > .24)                                                              # mane and trousers
    me.vertices.foreach_set('co', (co + no * b[:, None]).ravel()); me.update()

def parts(body):
    """Eyes, ears, horns, collar. Face attribute 'part': 1 eye, 2 horn, 3 ear, 4 iron."""
    def add(name, bm, pid, bone):
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); o.vertex_groups.new(name=bone).add(range(len(me.vertices)), 1, 'REPLACE'); me.attributes.new('part', 'INT', 'FACE').data.foreach_set('value', [pid] * len(me.polygons)); return o
    body.data.attributes.new('part', 'INT', 'FACE'); new = []
    for sd, s in (('L', 1), ('R', -1)):
        r = .0105 if KIND == 'Dog' else .0128; bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=r); bmesh.ops.translate(bm, verts=bm.verts, vec=H(EYE[0], s * (EYE[1] - r * .68), EYE[2])); new.append(add('Eye', bm, 1, 'head'))
        if K['horns']: bm = bmesh.new(); q = curve([H(a, s * l, u)[:] + (r,) for a, l, u, r in K['horns']], 3); tube(bm, [Vector(p[:3]) for p in q], [(p[3] * (.72 if KIND == 'Buffalo' else 1.15), p[3] * (1.15 if KIND == 'Buffalo' else .85)) for p in q], 8); new.append(add('Horn', bm, 2, 'head'))
        a, b = EAR[sd]; d = (b - a).normalized(); front = (H(1, s * .45, .12) - H(0, 0, 0)); front = (front - d * front.dot(d)).normalized(); side = d.cross(front); L = (b - a).length * 1.14; bm = bmesh.new(); rows = []
        for i in range(8):
            t = i / 7; w = K['ear'][2] * (max(math.sin(math.pi * (.10 + .87 * t) ** .82), 0) ** .75) + .001; rows.append([a - d * .008 + d * L * t + side * (w * x) - front * .55 * w * (1 - x * x) * (1 - .4 * t) for x in (k / 3 - 1 for k in range(7))])
        fr = [[bm.verts.new(p + front * .0013) for p in r] for r in rows]; bk = [[bm.verts.new(p - front * .0013) for p in r] for r in rows]
        for i in range(7):
            for k in range(6): bm.faces.new((fr[i][k], fr[i][k + 1], fr[i + 1][k + 1], fr[i + 1][k])); bm.faces.new((bk[i][k], bk[i + 1][k], bk[i + 1][k + 1], bk[i][k + 1]))
            for k in (0, 6): bm.faces.new((fr[i][k], fr[i + 1][k], bk[i + 1][k], bk[i][k]))
        new.append(add('Ear', bm, 3, f'ear.{sd}'))
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in new + [body]]; bpy.context.view_layer.objects.active = body; bpy.ops.object.join()
    for p in body.data.polygons: p.use_smooth = True

C = lambda *c: np.array(c, np.float32)
def paint(body):
    T.unwrap(body); [coat(body, v) for v in range(2 if KIND == 'Goat' else 1)]
def coat(body, v):
    me = body.data; me.calc_loop_triangles(); tri = np.array([t.vertices[:] for t in me.loop_triangles]); lp = np.array([t.loops[:] for t in me.loop_triangles]); uv = np.array([l.uv[:] for l in me.uv_layers[0].data])[lp]; pid = np.array([me.attributes['part'].data[t.polygon_index].value for t in me.loop_triangles])
    co, no = arrays(me); tid, bc = T.raster(uv, tri); m = tid >= 0; q = tid[m]; w = bc[m][..., None]; p = (co[tri[q]] * w).sum(1).astype(np.float32); n = (no[tri[q]] * w).sum(1); part = pid[q]
    f, l, u = UNW(-p[:, 1]), np.abs(p[:, 0]), p[:, 2]; side = p[:, 0]; h = to_head(p); hl = np.abs(h[:, 1]); st = T.step; nz = lambda k, sx=1, sy=1, sz=1: T.noise(p * C(sx, sy, sz), k); mix = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[:, None]
    face = (h[:, 0] > -.05) & (h[:, 2] > -.075) & (part == 0) & (f > .26); hide = (part == 0) & ~face; black = C(.013, .011, .010); hoof = C(.030, .024, .018); full = lambda c: np.repeat(c[None], len(p), 0)
    muzzle = face * st(END - .030, END - .008, h[:, 0]); er = np.hypot(h[:, 0] - EYE[0], h[:, 2] - EYE[2]); lip = face & (np.abs(h[:, 2] - LIP(h[:, 0])) < .0015) & (h[:, 0] > END - .080); wild = .40
    if KIND == 'Goat':
        base, second, pale = ((C(.030, .024, .020), C(.055, .030, .016), C(.50, .45, .37)), (C(.150, .070, .030), C(.040, .024, .016), C(.62, .57, .48)))[v]; col = full(base) * (.8 + .4 * nz(10))[:, None]; col = mix(col, second, hide * st(.50, .56, u) * .7)
        patch = nz(5.2 if v else 4.3) + .20 * nz(24) + (.10 if v else .02) * (side > 0) - (.665 if v else .735); col = mix(col, pale, hide * st(.0, .05, patch)); col = mix(col, pale * .85, hide * st(.17, .12, u + .02 * nz(40)) * (1 if v else .0) * st(.05, .06, u))
        stripe = face * st(.010, .006, np.abs(hl - np.interp(h[:, 0], (0, .15), (.030, .012))) + .003 * nz(80)); col = mix(col, pale, stripe * .85 if not v else face * st(.017, .011, hl + .006 * nz(60)) * (h[:, 2] > -.0)); col = mix(col, black * 1.6, muzzle * .7); col = mix(col, pale * .7, (part == 0) * (h[:, 0] > .07) * (h[:, 2] < -.05) * (f > .3) * (.8 if v else .25)); ears = base * 1.1, pale * .30; hc = C(.16, .135, .10)
    if KIND == 'Ghooral':
        grey, dark, pale = C(.135, .098, .066), C(.034, .025, .019), C(.60, .55, .46); col = full(grey) * (.78 + .44 * nz(12))[:, None]; col = mix(col, dark, hide * st(.034, .012, l) * st(.48, .52, u) * .85); col = mix(col, C(.20, .115, .058), hide * st(.26, .16, u) * .7); col = mix(col, dark, hide * st(.022, .008, np.abs(l - np.interp(u, (.05, .3), (.052, .075)))) * (n[:, 1] < -.5) * (f > 0) * (u < .30) * .7)
        col = mix(col, pale * .55, hide * st(-.5, -.95, n[:, 2]) * (u > .24) * .7); col = mix(col, pale, hide * (f > .20) * (u > .47) * st(-.45, -.95, n @ C(0, .55, .83)) * st(.040, .014, l + .012 * nz(45)) * st(.46, .52, u) * .85); col = mix(col, pale * .8, face * st(-.026, -.040, h[:, 2]) * st(.13, .10, h[:, 0]) * .9); col = mix(col, dark, face * st(.013, .007, hl) * (h[:, 2] > 0) * .55); col = mix(col, black * 1.5, muzzle * .85); col = mix(col, dark, (part == 0) * (f < -.43) * st(.47, .43, u) * .9); ears = grey * .9, pale * .45; hc = C(.030, .025, .022)
    if KIND == 'Buffalo':
        skin, dust, pale = C(.034, .029, .027), C(.135, .105, .078), C(.24, .20, .17); col = full(skin) * (.80 + .40 * nz(9))[:, None]; col = mix(col, dust, hide * st(.50, .75, nz(7) + .25 * nz(30) + .25 * st(.25, .08, u) - .10) * .55); col = mix(col, C(.075, .050, .034), hide * st(.44, .52, u) * nz(35, 1, .3, 1) * .55); wr = np.abs(np.sin((f * 1.3 + u * .5 + .05 * nz(8)) * 95)) ** 6; col = mix(col, skin * .5, hide * (f > .16) * (f < .36) * wr * .35)
        col = mix(col, pale, hide * st(.014, .006, np.abs(u - .075)) * .25); col = mix(col, pale * .8, hide * (f > .16) * (f < .34) * st(-.6, -.9, n[:, 2]) * .5); col = mix(col, black * 1.2, muzzle); col = mix(col, pale * .55, face * st(.016, .008, np.abs(h[:, 0] - (END - .045))) * .4); ears = skin * 1.1, C(.10, .066, .055); hc = C(.052, .046, .042); wild = .22
    if KIND == 'Dog':
        coat_, tan, pale = C(.020, .016, .014), C(.190, .092, .038), C(.55, .50, .42); col = full(coat_) * (.7 + .7 * nz(18))[:, None]; col = mix(col, C(.060, .034, .020), hide * st(.45, .70, nz(6) + .2 * nz(30) - .05) * .6); col = mix(col, tan, hide * st(.175, .11, u + .03 * nz(30)) * .9); col = mix(col, tan, hide * st(-.45, -.9, n[:, 2]) * (u > .2) * (f < -.20) * .8); col = mix(col, tan * .9, (part == 0) * (f < -.42) * st(-.1, -.6, n[:, 2]) * (u > .48) * .6)
        chest = hide & (f > .17) & (n[:, 1] < -.2); col = mix(col, pale, chest * st(.034, .016, l + .02 * nz(40)) * st(.33, .37, u) * st(.50, .44, u)); col = mix(col, tan, face * st(.012, .007, np.hypot(h[:, 0] - (EYE[0] - .004), hl - .020)) * (h[:, 2] > EYE[2] + .010)); col = mix(col, tan, face * st(.060, .080, h[:, 0]) * st(.006, -.004, h[:, 2] + .012) * .9); col = mix(col, black * .8, face * st(END - .014, END - .009, h[:, 0]) * (h[:, 2] > LIPU + .004)); ears = coat_ * 1.2, C(.09, .055, .04); hc = coat_
    col = np.where(lip[:, None], black, col); col = mix(col, black * 1.3, face * st(.0150, .0112, er) * (hl > EYE[1] * .55) * .95)
    if KIND != 'Dog': col = mix(col, hoof, hide * st(.034, .026, u))
    hair = nz(620, 1, .3, .16) * .5 + nz(280, 1, .4, .22) * .5; col *= np.where(part == 0, 1 - wild / 2 + wild * 1.15 * hair, 1)[:, None]; col = mix(col, C(.16, .12, .08), nz(16) * st(.26, .06, u) * hide * .45)
    ear = part == 3; col[ear] = (np.where((n[:, 1] < -.35)[:, None], ears[1], ears[0]) * (.75 + .5 * nz(300))[:, None])[ear]; col[part == 1] = (.060, .036, .010) if KIND == 'Goat' else (.012, .007, .004); hn = part == 2; ring = .5 + .5 * np.sin(np.linalg.norm(h - C(*[K['horns'][0][0], 0, K['horns'][0][2]] if K['horns'] else (0, 0, 0)), axis=1) * (420 if KIND == 'Ghooral' else 300)); col[hn] = (full(hc) * (.62 + .5 * ring * nz(160))[:, None])[hn]
    if KIND == 'Goat': slot = (part == 1) & (np.abs(h[:, 2] - EYE[2]) < .0026) & (np.abs(h[:, 0] - EYE[0]) < .0078); col[slot] = .004
    col *= (.80 + .20 * np.clip(n[:, 2] * .5 + .75, 0, 1))[:, None]; lin = np.clip(col, 0, 1); srgb = np.where(lin < .0031308, lin * 12.92, 1.055 * lin ** (1 / 2.4) - .055); shine = np.choose(part, (.30 if KIND == 'Buffalo' else .12, .92, .42, .1)); shine = np.where(muzzle > .6, .5, shine)
    img = np.zeros((SIZE, SIZE, 4), np.float32); img[m, :3] = srgb; img[m, 3] = shine; img = T.grow(img, m, 8); name = KIND.lower() + ('2' if v else '') + '_albedo'; im = bpy.data.images.new(name, SIZE, SIZE, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'; im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(img.ravel()); im.filepath_raw = os.path.join(OUT, name + '.png'); im.file_format = 'PNG'; im.save()

FLICK = lambda t, *at: sum(20 * pulse(t, a, .012) for a in at); WAG = 26 if KIND == 'Dog' else 10
def a_stand(t):
    y = 24 * smooth((t - .10) / .10) - 48 * smooth((t - .44) / .14) + 24 * smooth((t - .82) / .12); chew = 0 if KIND == 'Dog' else s_(t, 14) * (s_(t, 2) > -.3); pant = 1.2 * s_(t, 18) if KIND == 'Dog' else 0
    return dict(u=-.004 + .0014 * s_(t, 4), neck1=(y * .30, 2 + .5 * s_(t, 4), 0), neck2=(y * .35, 2, 0), head=(y * .4 + .8 * chew, -2 + 1.2 * s_(t, 2) + pant, .8 * chew), chest=(0, .4 * s_(t, 4), 0), tail=(WAG * s_(t, 12) * max(0, s_(t, 1, .3)), 0, 0), feet=STAND, **{'ear.L': (FLICK(t, .18, .55, .80), 0, 0), 'ear.R': (-FLICK(t, .33, .70), 0, 0)})
def a_eat(t):
    c, n1_, n2_, hd = K['eat']; b = s_(t, 8) * (.55 + .45 * s_(t, 1)); y = 6 * s_(t)
    return dict(u=-.030, f=.012, pelvis=(0, 2, 0), spine1=(0, 3, 0), chest=(0, c, 0), neck1=(y * .6, n1_ + 1.5 * s_(t, 2), 0), neck2=(y * .7, n2_ + 1.5 * s_(t, 2, .1), 0), head=(y * .4 + 1.5 * b, hd + 3 * b, 0), tail=(WAG * (pulse(t, .30, .03) - pulse(t, .345, .03) + pulse(t, .39, .03)), 0, 0), feet=dict(fL=(.055, 0, 2, 0), fR=(-.035, 0, -3, 0), hL=(-.03, 0, 0, 0), hR=(.035, 0, 0, 0)), **{'ear.L': (FLICK(t, .35, .8), 0, 0), 'ear.R': (-FLICK(t, .15, .6), 0, 0)})
def a_run(t):
    S = run_trunk(t); S['tail'] = (0, 30 if KIND == 'Dog' else -20 if KIND == 'Goat' else 60, 0)
    if KIND == 'Buffalo': S['u'] = S['u'] * .6 - .01; S['pitch'] *= .6; S['neck1'] = (0, -4, 0); S['neck2'] = (0, -4, 0); S['head'] = (0, 4 + 3 * math.cos(2 * math.pi * (t - .2)), 0)
    return S
def a_walk(t):
    S = walk_trunk(t)
    if KIND in ('Buffalo', 'Dog'): S['neck1'] = (0, 5 + 1.5 * s_(t, 2, .35), 0); S['neck2'] = (0, 4 + 1.5 * s_(t, 2, .4), 0); S['head'] = (0, -7 - 2 * s_(t, 2, .38), 0)
    return S

R_ = K['radii']; swap("R_ = dict(pelvis=.095, spine1=.105, chest=.105, neck1=.070, neck2=.050, head=.045, tail=.018, scapula=.045, humerus=.045, radius=.028, metacarpal=.014, forehoof=.013, femur=.060, tibia=.032, metatarsal=.014, hindhoof=.014)", 'R_ = ' + repr(R_))
swap("(h[:, 0] > .02) & (co[:, 2] > .50) | (h[:, 2] > .05) & (co[:, 2] > .64)", "(h[:, 0] > .015) & (h[:, 2] > -.13) & (co[:, 1] < -.30)")
swap("to_head(np.array(f.calc_center_median()))[0] > -.03 and f.calc_center_median().z > .52", "to_head(np.array(f.calc_center_median()))[0] > -.03 and to_head(np.array(f.calc_center_median()))[2] > -.075 and f.calc_center_median().y < -.28")
swap("4300 /", f"{K['tris']} /"); rv, rn = K['run']; wv = K['walk']; big = KIND == 'Buffalo'
swap("Walk=(24, gait(.7, 24, .62, W, .045, 45, walk_trunk), .7, .62), Run=(14, gait(7., 14, .13, R, .12, 60, run_trunk, (44, 38)), 7., .13), Graze=(180, graze), Stand=(150, stand), Alert=(120, alert), Bark=(24, bark), Fall=(39, faller(), 0, 1, False)",
     f"Walk=({30 if big else 24}, gait({wv}, {30 if big else 24}, .62, W, {.035 if big else .045}, 40, a_walk), {wv}, .62), Run=({rn}, gait({rv}, {rn}, {.26 if big else .15}, R, {.07 if big else .10}, 55, a_run, (40, 34)), {rv}, {.26 if big else .15}), Stand=(180, a_stand), Eat=(180, a_eat), Fall=({48 if big else 39}, faller(**K['fall']), 0, 1, False)")
low_ = KIND.lower(); swap("kakar_albedo", low_ + '_albedo'); swap("'Kakar.fbx'", f"'{KIND}.fbx'"); swap("'Animals', 'Kakar'", f"'Animals', '{KIND}'"); swap("KakarLow", KIND + 'Low'); swap("KakarSkin", KIND + 'Skin')
if KIND == 'Goat': swap("ART); print('EXPORTED'", "ART); shutil.copy(os.path.join(OUT, 'goat2_albedo.png'), ART); print('EXPORTED'")
swap("('Graze', (0,)), ('Alert', (66,)), ('Bark', (5,)), ('Stand', (45,)), ('Fall', (0, 10, 18, 26, 39))", "('Eat', (0,)), ('Stand', (45,)), ('Fall', (6, 14, 20, 39))"); swap("f'k_{k}_{i}.png'", f"f'{low_}_{{k}}_{{i}}.png'")
for a in ('side', 'front', 'back', 'face'): swap(f"'k_{a}.png'", f"'{low_}_{a}.png'")
work = work.replace("rig = armature();", f"rig = armature(); rig.name = '{KIND}';", 1)
exec(compile(work, f'kakar.py ({KIND})', 'exec'))
