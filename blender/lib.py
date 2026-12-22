"""Joe's Towing - tiny modelling toolkit on top of Blender's bmesh.

Everything is authored in "driver space":  +x = right, +y = forward, +z = up, metres.
On export it is rotated so that Unity sees +x right, +y up, +z forward.

There are no texture files. Each face gets a palette material and on export that becomes:
    vertex colour rgb  = albedo (sRGB)
    uv0                = (smoothness, metallic)
    uv1                = (surface id, code)
The game's single TowWorld shader reads those. See PAL below for the ids.
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix, Euler

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'game', 'Assets', 'Resources', 'Models')
FONTS = os.path.join(HERE, 'fonts')

# surface ids (procedural detail texture used by the shader)
PLAIN, PAINT, BRICK, CONCRETE, ASPHALT, GRASS, SIDING, SHINGLE, CORRUGATED, STONE, WINDOWS, LEAF, RUST, DIRT, FABRIC, BARK = range(16)
# light / tint codes
C_NONE, C_ON, C_HEAD, C_BRAKE, C_STROBE_A, C_STROBE_B, C_WINDOW, C_BLINK_L, C_BLINK_R, C_NEON, C_REVERSE = range(11)
C_PAINT1, C_PAINT2 = 20, 21

PAL = {}
def mat(name, hexcol, smooth=.3, metal=0., surf=PLAIN, code=C_NONE):
    h = hexcol.lstrip('#')
    PAL[name] = (tuple(int(h[i:i+2], 16)/255 for i in (0, 2, 4)), smooth, metal, surf, code)
    return name

mat('paint', '#ffffff', .82, .12, PAINT, C_PAINT1)
mat('paint2', '#ffffff', .82, .12, PAINT, C_PAINT2)
mat('paintdark', '#b9b9b9', .7, .12, PAINT, C_PAINT1)
mat('oldpaint', '#ffffff', .38, .05, RUST, C_PAINT1)
mat('oldpaint2', '#ffffff', .32, .05, RUST, C_PAINT2)
mat('primer', '#7d7f80', .2, 0, RUST)
mat('glass', '#10161c', .95, .1)
mat('clearglass', '#9fc0cc', .95, 0)
mat('chrome', '#e4e8ea', .92, 1)
mat('steel', '#9aa0a4', .6, .9)
mat('darksteel', '#3a3d40', .5, .7)
mat('alu', '#b6bcc0', .55, .85, CORRUGATED)
mat('aluflat', '#b6bcc0', .55, .85)
mat('black', '#15161a', .35)
mat('gloss', '#0e0f12', .85, .1)
mat('rubber', '#1b1b1d', .15)
mat('tread', '#111113', .08)
mat('cable', '#6d7276', .5, .8)
mat('red', '#c8161d', .75, .1, PAINT)
mat('white', '#f1f0ea', .6)
mat('cream', '#e8dcc0', .4)
mat('yellow', '#f6b51c', .6)
mat('safety', '#d8f21c', .4)
mat('orange', '#f26a1b', .5)
mat('blue', '#1f4fa3', .6)
mat('green', '#2c7a3f', .5)
mat('gold', '#e0a526', .62, .55)
mat('rust', '#7a4425', .15, .2, RUST)
mat('duct', '#a9adb0', .5, .5)
mat('leather', '#5b3a26', .35)
mat('plaid', '#7b2f2a', .1, 0, FABRIC)
mat('dash', '#2a2b2f', .25)
mat('wood', '#8a5f3b', .2, 0, BARK)
mat('woodpale', '#c39b6a', .2, 0, BARK)
mat('head', '#fff6dd', .9, 0, PLAIN, C_HEAD)
mat('tail', '#b3121a', .85, 0, PLAIN, C_BRAKE)
mat('strobeA', '#ff9a16', .85, 0, PLAIN, C_STROBE_A)
mat('strobeB', '#ff9a16', .85, 0, PLAIN, C_STROBE_B)
mat('strobeR', '#ff2020', .85, 0, PLAIN, C_STROBE_A)
mat('strobeU', '#2050ff', .85, 0, PLAIN, C_STROBE_B)
mat('blinkL', '#ff8c10', .85, 0, PLAIN, C_BLINK_L)
mat('blinkR', '#ff8c10', .85, 0, PLAIN, C_BLINK_R)
mat('reverse', '#f5f5f5', .85, 0, PLAIN, C_REVERSE)
mat('marker', '#ff9a16', .85, 0, PLAIN, C_HEAD)
mat('plate', '#eef2f4', .5)
# buildings
mat('brick', '#8d4a36', .15, 0, BRICK)
mat('brickdark', '#5d3a30', .15, 0, BRICK)
mat('bricktan', '#b08c68', .15, 0, BRICK)
mat('brickpaint', '#ffffff', .15, 0, BRICK, C_PAINT1)
mat('stone', '#c7b999', .2, 0, STONE)
mat('limestone', '#d8ceb4', .25, 0, CONCRETE)
mat('terracotta', '#c98d5a', .25, 0, CONCRETE)
mat('concrete', '#a7a59d', .2, 0, CONCRETE)
mat('concretedark', '#74736e', .2, 0, CONCRETE)
mat('siding', '#ffffff', .25, 0, SIDING, C_PAINT1)
mat('sidingwhite', '#eceae3', .25, 0, SIDING)
mat('trim', '#f4f1ea', .35)
mat('shingle', '#4b4440', .12, 0, SHINGLE)
mat('shinglered', '#74392c', .12, 0, SHINGLE)
mat('corr', '#ffffff', .45, .5, CORRUGATED, C_PAINT1)
mat('corrsilver', '#aab0b3', .5, .8, CORRUGATED)
mat('window', '#1b2933', .92, .1, PLAIN, 12)      # a room behind glass
mat('shopwin', '#1b2933', .94, .1, PLAIN, 11)     # a shop behind glass
mat('facade', '#24343f', .9, .2, WINDOWS, C_WINDOW)
mat('neonred', '#ff3b30', .8, 0, PLAIN, C_NEON)
mat('neonblue', '#35b7ff', .8, 0, PLAIN, C_NEON)
mat('neongreen', '#49f27a', .8, 0, PLAIN, C_NEON)
mat('neonyellow', '#ffd23d', .8, 0, PLAIN, C_NEON)
mat('neonpink', '#ff4fa8', .8, 0, PLAIN, C_NEON)
mat('neonwhite', '#fff7e6', .8, 0, PLAIN, C_NEON)
mat('asphalt', '#3b3c3f', .2, 0, ASPHALT)
mat('grass', '#5f7f38', .1, 0, GRASS)
mat('dirt', '#7a4a33', .1, 0, DIRT)
mat('copper', '#4fa088', .3, .2)
mat('bark', '#5d4634', .1, 0, BARK)
mat('wacky', '#e8352c', .45, 0, PLAIN, 13)          # inflatable tube man: flails in the vertex shader
mat('wackyface', '#fff3d6', .45, 0, PLAIN, 13)
mat('flagred', '#c8202a', .3, 0, FABRIC, 14)
mat('flagblue', '#22458f', .3, 0, FABRIC, 14)
mat('flagwhite', '#f1efe8', .3, 0, FABRIC, 14)
mat('flagsky', '#4f9ccf', .3, 0, FABRIC, 14)
mat('mustard', '#c9962e', .3)
mat('teal', '#2b8a86', .4)
mat('sage', '#8a9b78', .3)
mat('plum', '#6a3550', .35)
mat('stucco', '#ffffff', .12, 0, CONCRETE, C_PAINT1)
mat('stuccotan', '#d9c3a0', .12, 0, CONCRETE)
mat('tile', '#a8492c', .3, 0, SHINGLE)
mat('fencewood', '#94714f', .1, 0, BARK)
mat('fenceold', '#8c857a', .1, 0, BARK)
mat('leaf', '#4f7a30', .15, 0, LEAF)
mat('leaf2', '#6b8a34', .15, 0, LEAF)
mat('leafdark', '#335c2f', .15, 0, LEAF)
mat('leafc', '#5b8636', .15, 0, LEAF, 15)
mat('leaf2c', '#789a3c', .15, 0, LEAF, 15)
mat('leafdarkc', '#3f6c34', .15, 0, LEAF, 15)
mat('hay', '#cfae5b', .1, 0, FABRIC)
mat('whale', '#3f8fd0', .55)
mat('whalebelly', '#dfeaf2', .5)
mat('water', '#2e6f8a', .95, .1)
mat('bronze', '#6e4a2c', .55, .7)
# people
mat('skin', '#e6a983', .38)
mat('skin2', '#a96f4c', .38)
mat('skin3', '#6f4530', .38)
mat('skinred', '#ee9b78', .38)
mat('eye', '#ffffff', .85)
mat('pupil', '#1c1410', .9)
mat('teeth', '#ffffff', .7)
mat('mouth', '#5e1f1c', .3)
mat('beardbrown', '#5a4030', .1, 0, FABRIC)
mat('beardgrey', '#a39a8e', .1, 0, FABRIC)
mat('denim', '#35507c', .1, 0, FABRIC)
mat('jacket', '#1a1c21', .25, 0, FABRIC)
mat('hivis', '#d4f531', .4, 0, PLAIN)
mat('reflect', '#d9dde0', .8, .5)
mat('boot', '#6b4427', .3)
mat('khaki', '#a8946a', .1, 0, FABRIC)
mat('fur', '#c39b6a', .12, 0, FABRIC)
mat('bun', '#c98f4e', .42)


def srgb2lin(c): return c/12.92 if c <= .04045 else ((c+.055)/1.055)**2.4

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def bmat(name):
    m = bpy.data.materials.get(name)
    if not m:
        m = bpy.data.materials.new(name)
        rgb, s, me, surf, code = PAL[name]
        m.use_nodes = True
        b = m.node_tree.nodes.get('Principled BSDF')
        c = [srgb2lin(x) for x in rgb]
        if code == C_PAINT1: c = [a*b2 for a, b2 in zip(c, PREVIEW[0])]
        if code == C_PAINT2: c = [a*b2 for a, b2 in zip(c, PREVIEW[1])]
        b.inputs['Base Color'].default_value = (*c, 1)
        b.inputs['Roughness'].default_value = 1-s
        b.inputs['Metallic'].default_value = me
        if name == 'clearglass':
            b.inputs['Alpha'].default_value = .25
        if code in (C_ON, C_HEAD, C_NEON, C_STROBE_A, C_STROBE_B):
            b.inputs['Emission Color'].default_value = (*c, 1)
            b.inputs['Emission Strength'].default_value = 1.2
        if code not in (C_PAINT1, C_PAINT2):
            at = m.node_tree.nodes.new('ShaderNodeVertexColor'); at.layer_name = 'Col'
            m.node_tree.links.new(at.outputs['Color'], b.inputs['Base Color'])
        m['pal'] = name
    return m
PREVIEW = [(1, 1, 1), (1, 1, 1)]


class Model:
    """A set of parts. Each part becomes a separate mesh with its own pivot."""
    def __init__(self, name):
        self.name = name
        self.parts = {}      # part -> list of objects
        self.pivots = {'body': Vector((0, 0, 0))}
        self.parents = {}
        self.empties = {}
        self.cur = 'body'
        self.xf = Matrix.Identity(4)
        self.mirror = False
        self.cols = []

    def part(self, name, pivot=(0, 0, 0), parent=None):
        self.cur = name
        self.pivots.setdefault(name, self.xf @ Vector(pivot))
        if parent: self.parents[name] = parent
        self.parts.setdefault(name, [])
        return self

    def anchor(self, name, loc, parent=None):
        self.empties[name] = (self.xf @ Vector(loc), parent)

    def col(self, loc, size):
        """Box collider for static scenery: centre + size in driver space."""
        self.cols.append([loc[0], loc[2], loc[1], size[0], size[2], size[1]])

    # ---- mesh plumbing
    def add_bm(self, bm, material, smooth=35, loc=None, rot=None, scale=None):
        m = Matrix.Identity(4)
        if loc is not None: m = Matrix.Translation(loc)
        if rot is not None: m = m @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()
        if scale is not None: m = m @ Matrix.Diagonal((*scale, 1))
        bm.transform(self.xf @ m)
        if (self.xf @ m).determinant() < 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
        me = bpy.data.meshes.new(material)
        bm.to_mesh(me); bm.free()
        me.materials.append(bmat(material))
        for p in me.polygons: p.use_smooth = True
        me.set_sharp_from_angle(angle=math.radians(smooth))
        o = bpy.data.objects.new(self.cur, me)
        bpy.context.scene.collection.objects.link(o)
        self.parts.setdefault(self.cur, []).append(o)
        return o

    # ---- primitives
    def box(self, size, loc, material, bevel=0., rot=None, seg=1, taper=None):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        for v in bm.verts:
            v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
            if taper and v.co.z > 0:
                v.co.x *= taper[0]; v.co.y *= taper[1]
        if bevel > 0:
            bevel = min(bevel, min(size)*.45)
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)
        return self.add_bm(bm, material, loc=loc, rot=rot)

    def hexa(self, c, material, bevel=0., seg=1):
        """8 corners: bottom 4 (ccw) then top 4."""
        bm = bmesh.new()
        v = [bm.verts.new(p) for p in c]
        for f in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            bm.faces.new([v[i] for i in f])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)
        return self.add_bm(bm, material)

    def frustum(self, y0, y1, z0, hw0, y0t, y1t, z1, hw1, material, bevel=0., seg=1):
        """Prism symmetric in x: bottom rect y0..y1 at z0, top rect y0t..y1t at z1."""
        return self.hexa([(-hw0, y0, z0), (hw0, y0, z0), (hw0, y1, z0), (-hw0, y1, z0),
                          (-hw1, y0t, z1), (hw1, y0t, z1), (hw1, y1t, z1), (-hw1, y1t, z1)], material, bevel, seg)

    def cyl(self, r, h, loc, material, axis='z', seg=20, bevel=0., r2=None, rot=None, cap=True):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=cap, cap_tris=False, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
        if bevel:
            es = [e for e in bm.edges if abs(e.verts[0].co.z-e.verts[1].co.z) < 1e-5]
            bmesh.ops.bevel(bm, geom=es, offset=bevel, segments=2, profile=.5, affect='EDGES', clamp_overlap=True)
        if axis == 'x': bm.transform(Matrix.Rotation(math.pi/2, 4, 'Y'))
        if axis == 'y': bm.transform(Matrix.Rotation(-math.pi/2, 4, 'X'))
        return self.add_bm(bm, material, loc=loc, rot=rot)

    def sphere(self, r, loc, material, scale=(1, 1, 1), seg=16, rings=10, rot=None):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=r)
        return self.add_bm(bm, material, 60, loc=loc, rot=rot, scale=scale)

    def blob(self, r, loc, material, scale=(1, 1, 1), sub=2, noise=0., seed=0, rot=None, smooth=60):
        import random
        rnd = random.Random(seed)
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
        for v in bm.verts: v.co *= 1+rnd.uniform(-noise, noise)
        return self.add_bm(bm, material, smooth, loc=loc, rot=rot, scale=scale)

    def tube(self, pts, r, material, seg=8, closed=False, r1=None):
        """Pipe through a list of points."""
        pts = [Vector(p) for p in pts]
        bm = bmesh.new(); rings = []
        n = len(pts); up = Vector((0, 0, 1)); prev = None
        for i, p in enumerate(pts):
            a = pts[i-1] if (i or closed) else p
            b = pts[(i+1) % n] if (i < n-1 or closed) else p
            t = (b-a).normalized()
            if prev is None:
                s = t.cross(up)
                if s.length < .1: s = t.cross(Vector((0, 1, 0)))
                s.normalize()
            else:
                s = (prev - t*prev.dot(t)).normalized()
            prev = s
            u = s.cross(t)
            rr = r if r1 is None else r+(r1-r)*i/(n-1)
            # widen on corners so pipes keep thickness
            if 0 < i < n-1:
                c = (pts[i]-pts[i-1]).normalized().dot((pts[i+1]-pts[i]).normalized())
                k = 1/max(.6, math.cos(math.acos(max(-1, min(1, c)))/2))
            else: k = 1
            rings.append([bm.verts.new(p+(s*math.cos(q)+u*math.sin(q))*rr*(1 if abs(math.sin(q)) < .01 else (1+(k-1)*.5)))
                          for q in [2*math.pi*j/seg for j in range(seg)]])
        for i in range(n if closed else n-1):
            A, B = rings[i], rings[(i+1) % n]
            for j in range(seg):
                bm.faces.new((A[j], A[(j+1) % seg], B[(j+1) % seg], B[j]))
        if not closed:
            bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return self.add_bm(bm, material, 50)

    def lathe(self, prof, material, loc=(0, 0, 0), axis='z', seg=24, rot=None, smooth=35):
        """prof: list of (radius, height)."""
        bm = bmesh.new(); rings = []
        for r, h in prof:
            if r < 1e-5: rings.append([bm.verts.new((0, 0, h))])
            else: rings.append([bm.verts.new((r*math.cos(2*math.pi*j/seg), r*math.sin(2*math.pi*j/seg), h)) for j in range(seg)])
        for A, B in zip(rings, rings[1:]):
            for j in range(seg):
                k = (j+1) % seg
                if len(A) == 1 and len(B) == 1: continue
                if len(A) == 1: bm.faces.new((A[0], B[k], B[j]))
                elif len(B) == 1: bm.faces.new((A[j], A[k], B[0]))
                else: bm.faces.new((A[j], A[k], B[k], B[j]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if axis == 'x': bm.transform(Matrix.Rotation(math.pi/2, 4, 'Y'))
        if axis == 'y': bm.transform(Matrix.Rotation(-math.pi/2, 4, 'X'))
        return self.add_bm(bm, material, smooth, loc=loc, rot=rot)

    def prism(self, poly, h, loc, material, axis='x', bevel=0., rot=None, seg=1):
        """Extrude a 2D outline. axis x: poly is (y,z). axis y: (x,z). axis z: (x,y). Centred on the axis."""
        bm = bmesh.new()
        f = {'x': lambda a, b, c: (c, a, b), 'y': lambda a, b, c: (a, c, b), 'z': lambda a, b, c: (a, b, c)}[axis]
        A = [bm.verts.new(f(a, b, -h/2)) for a, b in poly]
        B = [bm.verts.new(f(a, b, h/2)) for a, b in poly]
        n = len(poly)
        bm.faces.new(A[::-1]); bm.faces.new(B)
        for i in range(n): bm.faces.new((A[i], A[(i+1) % n], B[(i+1) % n], B[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if bevel:
            es = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > .5]
            bmesh.ops.bevel(bm, geom=es, offset=bevel, segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        return self.add_bm(bm, material, loc=loc, rot=rot)

    def loft(self, sections, material, cap=True, smooth=40, closed=True):
        """sections: list of equally sized point rings."""
        bm = bmesh.new()
        R = [[bm.verts.new(p) for p in s] for s in sections]
        n = len(R[0])
        for A, B in zip(R, R[1:]):
            for j in range(n if closed else n-1):
                bm.faces.new((A[j], A[(j+1) % n], B[(j+1) % n], B[j]))
        if cap and closed:
            bm.faces.new(R[0][::-1]); bm.faces.new(R[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return self.add_bm(bm, material, smooth)

    def text(self, s, size, loc, material, font='LilitaOne-Regular.ttf', depth=.02, rot=(90, 0, 180), align='CENTER', res=2, sx=1.):
        """Extruded lettering. rot=(90,0,180) reads correctly from the front (+y side)."""
        cu = bpy.data.curves.new('t', 'FONT')
        cu.body = s; cu.size = size; cu.extrude = depth/2; cu.align_x = align; cu.align_y = 'CENTER'
        cu.resolution_u = res
        p = os.path.join(FONTS, font)
        f = next((x for x in bpy.data.fonts if os.path.basename(x.filepath) == font), None)
        cu.font = f or bpy.data.fonts.load(p)
        o = bpy.data.objects.new('t', cu)
        bpy.context.scene.collection.objects.link(o)
        me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(o)
        bm = bmesh.new(); bm.from_mesh(me)
        bpy.data.meshes.remove(me)
        for face in bm.faces: face.material_index = 0
        return self.add_bm(bm, material, 30, loc=loc, rot=rot, scale=(sx, 1, 1))

    def cut(self, obj, cutters):
        """Boolean-subtract cutter objects (removed afterwards) from obj."""
        for c in cutters:
            m = obj.modifiers.new('b', 'BOOLEAN'); m.object = c; m.operation = 'DIFFERENCE'; m.solver = 'EXACT'
        dg = bpy.context.evaluated_depsgraph_get(); dg.update()
        me = bpy.data.meshes.new_from_object(obj.evaluated_get(dg))
        obj.modifiers.clear()
        name = obj.data.materials[0]
        obj.data = me
        me.materials.clear(); me.materials.append(name)
        for p in me.polygons: p.material_index = 0; p.use_smooth = True
        me.set_sharp_from_angle(angle=math.radians(35))
        for c in cutters:
            for l in self.parts.values():
                if c in l: l.remove(c)
            bpy.data.objects.remove(c)

    def fuse(self, objs, material, voxel=.012, smooth=5, tris=2000, angle=80, factor=.5):
        """Voxel-union a pile of primitives into one sculpted, smoothed skin."""
        flat = []
        for o in objs:
            if isinstance(o, (tuple, list)): flat += [x for x in o if x is not None]
            elif o is not None: flat.append(o)
        bm = bmesh.new()
        for o in flat:
            bm.from_mesh(o.data)
            for l in self.parts.values():
                if o in l: l.remove(o)
            bpy.data.objects.remove(o)
        me = bpy.data.meshes.new('fuse'); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('fuse', me); bpy.context.scene.collection.objects.link(ob)
        r = ob.modifiers.new('r', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = voxel; r.use_smooth_shade = True
        s = ob.modifiers.new('s', 'SMOOTH'); s.iterations = smooth; s.factor = factor
        dg = bpy.context.evaluated_depsgraph_get(); dg.update()
        n = len(ob.evaluated_get(dg).data.polygons)*2
        d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, tris/max(1, n))
        dg = bpy.context.evaluated_depsgraph_get(); dg.update()
        out = bpy.data.meshes.new_from_object(ob.evaluated_get(dg)); bpy.data.objects.remove(ob)
        out.materials.clear(); out.materials.append(bmat(material))
        for p in out.polygons: p.use_smooth = True; p.material_index = 0
        out.set_sharp_from_angle(angle=math.radians(angle))
        o = bpy.data.objects.new(self.cur, out); bpy.context.scene.collection.objects.link(o)
        self.parts.setdefault(self.cur, []).append(o)
        return o

    def paint(self, obj, fn):
        """Per-vertex colour: fn(co, normal) -> sRGB tuple. Used for blush, stubble, grey hairs."""
        a = obj.data.attributes.new('over', 'FLOAT_COLOR', 'POINT')
        for v in obj.data.vertices:
            c = fn(v.co, v.normal); a.data[v.index].color = (*[max(0, min(1, q)) for q in c], 1)
        return obj

    def pair(self, fn):
        """Run fn twice, once mirrored in x."""
        old = self.xf.copy()
        fn(1)
        self.xf = old @ Matrix.Diagonal((-1, 1, 1, 1))
        fn(-1)
        self.xf = old

    # ---- finishing
    def join(self):
        """One mesh per part, baked vertex data, correct pivots + parents."""
        out = {}
        flip = Matrix.Rotation(math.pi, 4, 'Z')
        for part, objs in self.parts.items():
            objs = [o for o in objs if len(o.data.polygons)]
            if not objs: continue
            bm = bmesh.new()
            uv0 = bm.loops.layers.uv.new('UVMap'); uv1 = bm.loops.layers.uv.new('UV2')
            col = bm.loops.layers.color.new('Col')
            me = bpy.data.meshes.new(part)
            piv = self.pivots.get(part, Vector((0, 0, 0)))
            mats = []
            verts, faces, fm, sharp, smooth, over = [], [], [], set(), [], {}
            base = 0
            for o in objs:
                d = o.data; pal = d.materials[0]['pal']
                if pal not in mats: mats.append(pal)
                mi = mats.index(pal)
                verts += [flip @ (v.co-piv) for v in d.vertices]
                ov = d.attributes.get('over')
                if ov:
                    for v in d.vertices: over[base+v.index] = tuple(ov.data[v.index].color)[:3]
                for p in d.polygons:
                    faces.append([base+i for i in p.vertices]); fm.append(mi)
                sa = d.attributes.get('sharp_edge')
                if sa:
                    for e in d.edges:
                        if sa.data[e.index].value: sharp.add((base+min(e.vertices), base+max(e.vertices)))
                base += len(d.vertices)
            bm.free()
            me.from_pydata(verts, [], faces)
            for n in mats: me.materials.append(bmat(n))
            c = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
            u0 = me.uv_layers.new(name='UVMap'); u1 = me.uv_layers.new(name='UV2')
            cols, a0, a1 = [], [], []
            for p in me.polygons:
                p.material_index = fm[p.index]; p.use_smooth = True
                rgb, s, m, surf, code = PAL[mats[fm[p.index]]]
                if code in (11, 12):
                    # interior-mapped glass: colour = (random, width/16, height/16), uv0 = position inside the pane
                    n = p.normal
                    if abs(n.z) > .7 or p.area < .12: code = 0
                    else:
                        T = Vector((0, 0, 1)).cross(n).normalized(); us = [me.vertices[me.loops[li].vertex_index].co for li in p.loop_indices]; a = [v.dot(T) for v in us]; b = [v.z for v in us]; w = max(.05, max(a)-min(a)); h = max(.05, max(b)-min(b)); c0 = p.center; r = math.sin(c0.x*12.9+c0.y*78.2+c0.z*37.7)*43758.5; r -= math.floor(r)
                        for x, y in zip(a, b): cols += [r, min(1, w/16), min(1, h/16), 1.0]; a0 += [(x-min(a))/w, (y-min(b))/h]; a1 += [surf, code]
                        continue
                if code == 15 and len(p.loop_indices) == 4:
                    # a spray of leaves: the shader cuts the leaf shapes, k picks one of 8 arrangements
                    k = (p.index*7 % 8)*2
                    for li, (x, y) in zip(p.loop_indices, ((0, 0), (1, 0), (1, 1), (0, 1))): cols += [*rgb, 1.0]; a0 += [k+x, y]; a1 += [surf, code]
                    continue
                for li in p.loop_indices:
                    cols += [*over.get(me.loops[li].vertex_index, rgb), 1.0]; a0 += [s, m]; a1 += [surf, code]
            c.data.foreach_set('color_srgb', cols)
            u0.data.foreach_set('uv', a0); u1.data.foreach_set('uv', a1)
            sa = me.attributes.new('sharp_edge', 'BOOLEAN', 'EDGE')
            for e in me.edges:
                if (min(e.vertices), max(e.vertices)) in sharp: sa.data[e.index].value = True
            me.validate()
            for o in objs: bpy.data.objects.remove(o)
            ob = bpy.data.objects.new(part, me)
            bpy.context.scene.collection.objects.link(ob)
            out[part] = ob
        for name, (loc, parent) in self.empties.items():
            e = bpy.data.objects.new(name, None)
            e.empty_display_size = .1
            bpy.context.scene.collection.objects.link(e)
            out[name] = e
            self.pivots[name] = loc
            if parent: self.parents[name] = parent
        for name, ob in out.items():
            par = self.parents.get(name)
            piv = self.pivots.get(name, Vector((0, 0, 0)))
            pp = self.pivots.get(par, Vector((0, 0, 0))) if par else Vector((0, 0, 0))
            ob.location = flip @ (piv-pp)
            if par and par in out: ob.parent = out[par]
        self.out = out
        return out

    def tris(self):
        t = 0
        for o in self.out.values():
            if o.type == 'MESH':
                o.data.calc_loop_triangles(); t += len(o.data.loop_triangles)
        return t

    def out_name(self, obname): return next(k for k, o in self.out.items() if o.name == obname)

    def export(self, sub=''):
        d = os.path.join(OUT, sub); os.makedirs(d, exist_ok=True)
        # smoothing: python FBX exporter writes custom normals from sharp edges
        bpy.ops.object.select_all(action='DESELECT')
        # Blender's baked axis conversion breaks nested parts, so export them flat as "part@parent"; ModelImport.cs rebuilds the tree
        bpy.context.view_layer.update()
        for name, o in self.out.items():
            o.select_set(True); par = o.parent.name if o.parent else None; o['tree'] = name + ('@' + self.out_name(par) if par else '')
        world = {n: o.matrix_world.copy() for n, o in self.out.items()}
        for n, o in self.out.items(): o.parent = None; o.matrix_world = world[n]
        for o in self.out.values(): o.name = o['tree']
        bpy.ops.export_scene.fbx(filepath=os.path.join(d, self.name+'.fbx'), use_selection=True, object_types={'MESH', 'EMPTY'},
            apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
            colors_type='SRGB', mesh_smooth_type='OFF', use_triangles=True, bake_anim=False, path_mode='STRIP', use_custom_props=False, use_metadata=False)
        print(f'EXPORT {self.name}: {self.tris()} tris, parts {[k for k in self.out]}')


def wheel(m, part, loc, r, w, style='steel', side=1, dual=False, parent=None):
    """Wheel with its own pivot. side=+1 right side (hub faces +x)."""
    m.part(part, loc, parent)
    old = m.xf.copy()
    m.xf = old @ Matrix.Translation(loc) @ Matrix.Diagonal((side, 1, 1, 1))
    offs = [0] if not dual else [0, -(w*1.12)]
    for k, ox in enumerate(offs):
        rr = r*.62 if style != 'truck' else r*.60
        s = 22
        m.lathe([(rr, -w*.42), (r*.90, -w*.5), (r*.985, -w*.40), (r, -w*.3), (r, w*.3), (r*.985, w*.40), (r*.90, w*.5), (rr, w*.42)], 'rubber', (ox, 0, 0), 'x', s)
        # tread grooves
        for g in (-.16, .0, .16):
            m.lathe([(r*1.004, w*g-.008), (r*1.004, w*g+.008)], 'tread', (ox, 0, 0), 'x', s)
        m.lathe([(rr*1.0, -w*.42), (rr*.96, -w*.1), (rr*.96, w*.30), (rr*1.02, w*.43), (rr*.95, w*.44)], 'steel' if style != 'rusty' else 'rust', (ox, 0, 0), 'x', s)
    if style in ('truck',):
        m.lathe([(rr*.96, w*.25), (rr*.8, w*.10), (rr*.55, w*.02), (rr*.5, w*.34), (rr*.42, w*.42), (0, w*.44)], 'chrome', (0, 0, 0), 'x', 24)
        for i in range(10):
            a = i*math.tau/10
            m.cyl(rr*.07, .04, (w*.08, math.cos(a)*rr*.66, math.sin(a)*rr*.66), 'black', 'x', 8)
            m.cyl(rr*.035, .06, (w*.36, math.cos(a)*rr*.45, math.sin(a)*rr*.45), 'steel', 'x', 6)
    elif style in ('steel', 'rusty'):
        c = 'steel' if style == 'steel' else 'rust'
        m.lathe([(rr*.97, w*.28), (rr*.75, w*.16), (rr*.5, w*.26), (rr*.42, w*.34), (0, w*.36)], c, (0, 0, 0), 'x', 20)
        for i in range(8):
            a = i*math.tau/8
            m.cyl(rr*.09, .03, (w*.2, math.cos(a)*rr*.7, math.sin(a)*rr*.7), 'black', 'x', 8)
        m.lathe([(rr*.3, w*.3), (rr*.28, w*.42), (0, w*.45)], 'chrome', (0, 0, 0), 'x', 14)
    else:  # alloy spokes
        n = {'alloy5': 5, 'alloy6': 6, 'alloy10': 10}.get(style, 5)
        m.lathe([(rr*.96, -w*.05), (0, -w*.05)], 'black', (0, 0, 0), 'x', 18)
        for i in range(n):
            a = i*360/n
            m.box((w*.12, rr*.26 if n < 10 else rr*.13, rr*.80), (0, 0, 0), 'steel', .01, rot=None).data.transform(
                (m.xf @ Matrix.Translation((w*.33, 0, 0)) @ Matrix.Rotation(math.radians(a), 4, 'X') @ Matrix.Translation((0, 0, rr*.52))) @ m.xf.inverted())
        m.lathe([(rr*.24, w*.25), (rr*.22, w*.42), (0, w*.44)], 'chrome', (0, 0, 0), 'x', 14)
    m.xf = old
    m.cur = 'body'


# ---------------------------------------------------------------- preview renders
def studio(path, target=(0, 0, 1), dist=9, az=35, el=16, res=(960, 600), lens=45, ground=True, sun=3.2, front=False):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y = res
    w = bpy.data.worlds.get('W') or bpy.data.worlds.new('W'); sc.world = w
    w.use_nodes = True
    bg = w.node_tree.nodes.get('Background')
    bg.inputs[0].default_value = (.55, .68, .85, 1); bg.inputs[1].default_value = .9
    cam = bpy.data.objects.get('cam')
    if not cam:
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
        l = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(l)
        l.data.energy = sun; l.data.angle = .05; l.rotation_euler = (math.radians(48), 0, math.radians(-30+180) if not front else math.radians(-35))
        if ground:
            g = bpy.data.meshes.new('g'); g.from_pydata([(-200, -200, 0), (200, -200, 0), (200, 200, 0), (-200, 200, 0)], [], [(0, 1, 2, 3)])
            go = bpy.data.objects.new('ground', g); sc.collection.objects.link(go)
            gm = bpy.data.materials.new('gm'); gm.use_nodes = True
            gm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.16, .16, .17, 1)
            gm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .5
            g.materials.append(gm)
    sc.camera = cam
    cam.data.lens = lens
    # driver space -> export space (rotated 180 about z)
    t = Vector((-target[0], -target[1], target[2]))
    a, e = math.radians(az), math.radians(el)
    d = Vector((math.sin(a)*math.cos(e), -math.cos(a)*math.cos(e), math.sin(e)))
    cam.location = t+d*dist
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.view_settings.view_transform = 'Standard' if front else 'AgX'
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
