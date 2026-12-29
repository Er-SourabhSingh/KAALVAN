"""Pictures and video of the painted tigress, with the same layered fur the High quality level will use.

Run:  blender -b <output folder>/tigress.blend -P tigress_preview.py -- <output folder> stills [names] | render side | render front   [low]
"""
import bpy, bmesh, os, sys, math
import numpy as np
from mathutils import Vector

SHELLS = 10

def material(out, fur):
    m = bpy.data.materials.new('Fur' if fur else 'Skin'); m.use_nodes = True; n, k = m.node_tree.nodes, m.node_tree.links; b = n['Principled BSDF']
    def tex(name, colour):
        t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(out, name + ".png"), check_existing=True)
        t.image.colorspace_settings.name = "sRGB" if colour else "Non-Color"; return t
    alb = tex('tigress_albedo', True); b.inputs['Specular IOR Level'].default_value = .25; b.inputs['Roughness'].default_value = .72
    nm = n.new('ShaderNodeNormalMap'); k.new(tex('tigress_normal', False).outputs[0], nm.inputs['Color']); k.new(nm.outputs[0], b.inputs['Normal'])
    if not fur: k.new(alb.outputs[0], b.inputs['Base Color']); return m
    m.surface_render_method = 'DITHERED'; info = n.new('ShaderNodeObjectInfo'); sep = n.new('ShaderNodeSeparateColor'); k.new(tex('tigress_fur', False).outputs[0], sep.inputs[0])
    lvl = n.new('ShaderNodeSeparateColor'); k.new(info.outputs['Color'], lvl.inputs[0])
    r = n.new('ShaderNodeMapRange'); r.interpolation_type = 'LINEAR'; k.new(sep.outputs[0], r.inputs['Value'])
    lo = n.new('ShaderNodeMath'); lo.operation = 'MULTIPLY_ADD'; k.new(lvl.outputs[0], lo.inputs[0]); lo.inputs[1].default_value = .55; lo.inputs[2].default_value = .22
    hi = n.new('ShaderNodeMath'); hi.operation = 'ADD'; k.new(lo.outputs[0], hi.inputs[0]); hi.inputs[1].default_value = .12
    k.new(lo.outputs[0], r.inputs['From Min']); k.new(hi.outputs[0], r.inputs['From Max'])
    has = n.new('ShaderNodeMath'); has.operation = 'GREATER_THAN'; k.new(sep.outputs[1], has.inputs[0]); has.inputs[1].default_value = .06
    al = n.new('ShaderNodeMath'); al.operation = 'MULTIPLY'; k.new(r.outputs[0], al.inputs[0]); k.new(has.outputs[0], al.inputs[1]); k.new(al.outputs[0], b.inputs['Alpha'])
    mul = n.new('ShaderNodeVectorMath'); mul.operation = 'SCALE'; k.new(alb.outputs[0], mul.inputs[0]); s = n.new('ShaderNodeMath'); s.operation = 'MULTIPLY_ADD'
    k.new(lvl.outputs[0], s.inputs[0]); s.inputs[1].default_value = .55; s.inputs[2].default_value = .75; k.new(s.outputs[0], mul.inputs['Scale']); k.new(mul.outputs[0], b.inputs['Base Color'])
    return m

def strip(me):
    """Eyes, lids, ears and whiskers have no fur layers."""
    bm = bmesh.new(); bm.from_mesh(me); part = bm.faces.layers.int["part"]
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[part]], context="FACES"); bm.to_mesh(me); bm.free()

def run(body, rig, P, H, OUT, ARGS, FPS, FRAMES, SPEED):
    sc = bpy.context.scene; me = body.data; me.materials.clear(); me.materials.append(material(OUT, False)); sc.collection.objects.link
    if 'low' not in ARGS:
        fur = material(OUT, True); nv = len(me.vertices); co = np.empty(nv * 3, np.float32); me.vertices.foreach_get('co', co); hair = np.empty(nv * 3, np.float32); me.attributes['hair'].data.foreach_get('vector', hair)
        for i in range(1, SHELLS + 1):
            t = i / SHELLS; ob = body.copy(); ob.data = me.copy(); sc.collection.objects.link(ob); ob.data.vertices.foreach_set('co', co + hair * (t ** 1.1)); ob.data.materials.clear(); ob.data.materials.append(fur); strip(ob.data); ob.color = (t, t, t, 1); ob.visible_shadow = i % 3 == 0
    g = bpy.data.materials.new('Ground'); g.use_nodes = True; n, k = g.node_tree.nodes, g.node_tree.links
    co_ = n.new('ShaderNodeTexCoord'); no = n.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 3; no.inputs['Detail'].default_value = 8; k.new(co_.outputs['Object'], no.inputs['Vector']); ra = n.new('ShaderNodeValToRGB')
    ra.color_ramp.elements[0].color = (.045, .040, .022, 1); ra.color_ramp.elements[1].color = (.17, .145, .075, 1); ra.color_ramp.elements[0].position = .35; ra.color_ramp.elements[1].position = .68; k.new(no.outputs[0], ra.inputs[0]); b = n['Principled BSDF']; k.new(ra.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = 1
    bpy.ops.mesh.primitive_plane_add(size=60); bpy.context.object.data.materials.append(g)
    w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.42, .50, .56, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .75
    sun = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN')); sun.data.energy = 3.6; sun.data.angle = .03; sun.data.color = (1, .90, .74); sun.rotation_euler = (-(Vector((.55, -.45, .75)))).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(sun)
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam
    sc.render.engine = 'BLENDER_EEVEE_NEXT'; sc.eevee.taa_render_samples = 16; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = .35
    sc.render.resolution_x, sc.render.resolution_y = 960, 540; sc.render.image_settings.file_format = 'PNG'
    def shot(name, frm, to, lens, frame, shift=Vector()):
        sc.frame_set(frame); cam.data.lens = lens; cam.location = frm + shift; cam.rotation_euler = (to - frm).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(OUT, name); bpy.ops.render.render(write_still=True)
    side = (P(-.12, 6, .75), P(-.12, 0, .50), 78); front = (P(3.6, 2.6, 1.1), P(-.05, 0, .50), 70)
    fc = H(.14, 0, -.03) - P(0, 0, .035)
    views = dict(side=(*side, 9), front=(*front, 4), face=(fc + P(1.5, .55, .12), fc, 80, 0), face2=(fc + P(1.6, 0, .02), fc, 80, 0), profile=(fc + P(.35, 1.6, .1), fc, 80, 0), flank=(P(-.3, 2.6, 1.0), P(-.25, 0, .62), 70, 9))
    if "stills" in ARGS:
        for name, v in views.items():
            if name in ARGS or not set(views) & set(ARGS): shot(f"s_{name}.png", *v)
    if 'render' in ARGS:
        N = FRAMES * 3; view, base = (front, N) if 'front' in ARGS else (side, 0)
        for i in range(N):
            step_ = P(SPEED * i / FPS, 0, 0); rig.location = step_; shot(f'frames/{base + i:04d}.png', *view, i % FRAMES, step_)

if __name__ == "__main__":
    ARGS = sys.argv[sys.argv.index("--") + 1:]; sc = bpy.context.scene; of, ou, pitch, size = sc["head"]; fps, frames, speed = sc["walk"]
    P = lambda f, l, u: Vector((l, -f, u))
    def H(a, l, u):
        a, l, u = a * size, l * size, u * size; return P(of + a * math.cos(pitch) - u * math.sin(pitch), l, ou + a * math.sin(pitch) + u * math.cos(pitch))
    run(bpy.data.objects["TigressBody"], bpy.data.objects["Tigress"], P, H, os.path.abspath(ARGS[0]), ARGS, int(fps), int(frames), speed)
