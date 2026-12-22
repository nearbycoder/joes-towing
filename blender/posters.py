"""The loading screen art. Renders each poster in layers (colour, light, ink) and assets/posters.py paints over them.
    ./blender/run.sh posters.py [names]  then  python3 assets/posters.py [names]"""
import os, sys, math, bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
import people, trucks, trucks2, world, cars, city
PEOPLE = people.ALL; TRUCKS = dict(heavy=trucks.big_red, **trucks2.ALL)
OUT_ = os.path.join(HERE, '..', 'builds', 'posters'); os.makedirs(OUT_, exist_ok=True)
Q = .5 if '--fast' in sys.argv else 1

def place(m, loc=(0, 0, 0), yaw=0, scale=1, tilt=(0, 0)):
    """Driver space: +y is forward, so yaw 0 looks away from a camera at -y; yaw 180 looks at it."""
    e = bpy.data.objects.new('root', None); bpy.context.scene.collection.objects.link(e)
    for o in m.out.values():
        if not o.parent: o.parent = e
    e.location = loc; e.rotation_euler = (math.radians(tilt[0]), math.radians(tilt[1]), math.radians(yaw)); e.scale = (scale,)*3; return e
def turn(m, part, x=0, y=0, z=0):
    """x swings a limb forward (minus) or back, z spreads it."""
    if part in m.out: m.out[part].rotation_euler = (math.radians(x), math.radians(y), math.radians(z))
def make(f, colours=None):
    PREVIEW[:] = colours or [(1, 1, 1), (1, 1, 1)]
    for n in ('paint', 'paint2', 'oldpaint', 'oldpaint2', 'paintdark', 'brickpaint', 'siding', 'stucco', 'corr'):      # each model has its own paint
        o = bpy.data.materials.get(n)
        if o: o.name = n+'_was'
    m = f(); m.join(); return m
def someone(k, loc, yaw, pose, scale=1):
    m = make(PEOPLE[k]); r = place(m, loc, yaw, scale)
    for p, a in pose.items(): turn(m, p, *a)
    return m, r
def light(az, el, power, size=.02, colour=(1, 1, 1), n='key'):
    l = bpy.data.objects.new(n, bpy.data.lights.new('l', 'SUN')); bpy.context.scene.collection.objects.link(l); l.data.energy = power; l.data.angle = size; l.data.color = colour; l.rotation_euler = (math.radians(90-el), 0, math.radians(az)); return l
def camera(at, look, lens):
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(c); c.data.lens = lens; c.location = at; c.rotation_euler = (Vector(look)-Vector(at)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.camera = c; c.data.clip_end = 3000; return c
def shoot(name, res, ink=2.2, creases=True):
    """colour.png: flat colours.  light.png and rim.png: a white clay version under the front lamp and under the one behind.  ink.png: the outlines."""
    sc = bpy.context.scene; sc.render.resolution_x, sc.render.resolution_y = int(res[0]*Q), int(res[1]*Q); sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'; sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 24
    w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; ms = [m for m in bpy.data.materials if m.use_nodes and m.node_tree.nodes.get('Principled BSDF')]
    def go(tag): sc.render.filepath = f'{OUT_}/{name}_{tag}.png'; bpy.ops.render.render(write_still=True)
    # colour: everything glows with exactly its own paint
    keep = {}
    for m in ms:
        t = m.node_tree; b = t.nodes['Principled BSDF']; out = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL'); src = b.inputs['Base Color'].links[0].from_socket if b.inputs['Base Color'].links else None; em = t.nodes.new('ShaderNodeEmission')
        if src: t.links.new(src, em.inputs[0])
        else: em.inputs[0].default_value = b.inputs['Base Color'].default_value
        if m.get('pal', '') in ('clearglass', 'glass', 'window', 'shopwin'): [t.links.remove(l) for l in list(em.inputs[0].links)]; em.inputs[0].default_value = (.02, .045, .08, 1)
        t.links.new(em.outputs[0], out.inputs[0]); keep[m.name] = (b, out, em)
    bg.inputs[1].default_value = 0; go('colour')
    # light: grey clay, but shiny things stay shiny
    for m in ms:
        b, out, em = keep[m.name]; t = m.node_tree
        for l in list(b.inputs['Base Color'].links): t.links.remove(l)
        glow = b.inputs['Emission Strength'].default_value > 0 and b.inputs['Emission Color'].default_value[0] > .2 and m.get('pal', '') in ('head', 'marker', 'strobeA', 'strobeB') or m.get('pal', '').startswith('neon')
        metal = b.inputs['Metallic'].default_value; b.inputs['Base Color'].default_value = (.8, .8, .8, 1); b.inputs['Emission Color'].default_value = (1, 1, 1, 1); b.inputs['Emission Strength'].default_value = 1.4 if glow else 0; b.inputs['Metallic'].default_value = min(metal, .25); b.inputs['Alpha'].default_value = 1; b.inputs['Roughness'].default_value = max(.22, b.inputs['Roughness'].default_value); t.links.new(b.outputs[0], out.inputs[0])
    bg.inputs[0].default_value = (.5, .6, .8, 1); bg.inputs[1].default_value = .10; lamps = [o for o in bpy.data.objects if o.type == 'LIGHT']
    for o in lamps: o.hide_render = not o.name.startswith('key')
    go('light'); bg.inputs[1].default_value = 0
    for o in lamps: o.hide_render = not o.name.startswith('rim')
    go('rim')
    # ink: lines only
    sc.render.use_freestyle = True; vl = sc.view_layers[0]; vl.use_freestyle = True; fs = vl.freestyle_settings; fs.as_render_pass = True; fs.crease_angle = math.radians(118); ls = fs.linesets[0] if fs.linesets else fs.linesets.new('ink'); ls.select_silhouette = True; ls.select_border = False; ls.select_crease = creases; ls.select_external_contour = True; ls.select_material_boundary = True
    ls.linestyle = ls.linestyle or bpy.data.linestyles.new('ink'); st = ls.linestyle; st.thickness = ink*Q*res[1]/900; st.color = (1, 1, 1); st.use_chaining = True; md = st.thickness_modifiers.new('along', 'ALONG_STROKE'); md.value_min = st.thickness*.25; md.value_max = st.thickness*1.1; md.mapping = 'CURVE'; c = md.curve.curves[0]; c.points[0].location = (0, .1); c.points[1].location = (1, .1); c.points.new(.5, 1); md.curve.update()
    for m in ms: b, out, em = keep[m.name]; t = m.node_tree; [t.links.remove(l) for l in list(em.inputs[0].links)]; em.inputs[0].default_value = (0, 0, 0, 1); t.links.new(em.outputs[0], out.inputs[0])
    fs.as_render_pass = False; bg.inputs[1].default_value = 0; go('ink')
    sc.render.use_freestyle = False
FIG = (1300, 1500)
exec(open(os.path.join(HERE, 'posters_scenes.py')).read())
if __name__ == '__main__':
    names = [a for a in sys.argv[sys.argv.index('--')+1:] if not a.startswith('--')]
    for k, f in SCENES.items():
        if names and not any(k.startswith(n) for n in names): continue
        reset(); f(); print('DONE', k)
