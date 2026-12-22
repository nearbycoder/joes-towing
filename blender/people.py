import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
"""Joe, the crew, the customers and the animals. Rigid cartoon parts, animated in code."""
from truckparts import *
import random

def H2(h): h = h.lstrip('#'); return tuple(int(h[i:i+2], 16)/255 for i in (0, 2, 4))
def mixc(a, b, t): t = max(0, min(1, t)); return tuple(p+(q-p)*t for p, q in zip(a, b))
def hashn(co, k=37.): return (math.sin(co.x*k*1.7+co.z*k*2.3)*math.sin(co.y*k*2.1+co.x*k)+math.sin(co.z*k*3.1+co.y*k*1.3))*.5
def ell(m, c, r, s=(1, 1, 1), rot=None, sub=3, mt='skin'): return m.blob(r, c, mt, s, sub, rot=rot)

HIP = .86; WAIST = HIP+.07; SHO = WAIST+.46; NECK = WAIST+.555

class Spec:
    """Everything that makes a person a person."""
    skin = 'skin'; blush = .5; stubble = 0.; freckles = False; stubblec = '#5a4030'
    headw = 1.; jaw = 1.; chin = 1.; cheek = 1.; nose = 1.; nosel = 1.; ears = 1.; brow = 1.; eye = 1.; eyegap = 1.; lid = .35; lidtilt = 0; iris = '#5b3d22'; browc = 'beardbrown'; browt = 1.; browa = 4; browh = 0.
    mouthw = 1.; smile = .35; teeth = True; lips = None; hs = 1.
    top = 'jacket'; pants = 'denim'; shoes = 'boot'; belly = 1.; chest = 1.; hips = 1.; arms = 1.; sleeve = 1.; height = 1.; belt = 'black'; tucked = True
    collar = None; bust = 0.
    def __init__(s, **k): s.__dict__.update(k)

def build(name, S):
    m = Model('p_'+name); sk = H2(PAL[S.skin][0] and '#%02x%02x%02x' % tuple(int(c*255) for c in PAL[S.skin][0]))
    red = mixc(sk, (.86, .28, .22), .55)
    # ---------------------------------------------------------------- pelvis + belt
    m.part('pelvis', (0, 0, HIP)); hp = S.hips
    m.fuse([ell(m, (0, -.005, HIP+.02), .165, (1.06*hp*S.belly**.25, .80*S.belly**.3, .62)), [ell(m, (q*.085*hp, -.045, HIP-.035), .105, (.95*hp, 1.0, .85)) for q in (-1, 1)], ell(m, (0, .02, HIP-.04), .09, (1.2, .9, .8))], S.pants, .014, 5, 900)
    bw, bd = .172*S.belly**.42*max(1, hp*.97), .132*S.belly**.5
    ring = lambda w, d, z, n=28: [(math.cos(a)*w, math.sin(a)*d+.005*(S.belly-1)*8*(math.sin(a) > 0)*math.sin(a), z) for a in [i*math.tau/n for i in range(n)]]
    if S.belt:
        m.loft([ring(bw, bd, WAIST-.035), ring(bw+.008, bd+.008, WAIST-.03), ring(bw+.008, bd+.008, WAIST+.005), ring(bw, bd, WAIST+.01)], S.belt, smooth=50)
        yb = bd+.005*(S.belly-1)*8+.010
        m.box((.062, .014, .046), (0, yb, WAIST-.012), 'gold', .010, seg=2); m.box((.036, .018, .022), (0, yb, WAIST-.012), S.belt, .004)
        for a in (35, 145, -40, -140): m.box((.016, .012, .052), (math.cos(math.radians(a))*(bw+.010), math.sin(math.radians(a))*(bd+.010), WAIST-.012), S.pants, .004, rot=(0, 0, a-90))
    # ---------------------------------------------------------------- torso
    m.part('torso', (0, 0, WAIST), 'pelvis')
    B = S.belly; C = S.chest
    secs = []
    for z, w, d, oy in ((-.005, .172, .126, 0), (.05, .186, .142, .004), (.13, .192, .150, .008), (.22, .194*C**.4, .146, .004), (.31, .204*C**.7, .142, 0), (.39, .205*C, .132, -.006), (.45, .175*C, .112, -.012), (.50, .110*C, .088, -.012), (.54, .072, .068, -.008)):
        k = max(0, 1-abs(z-.10)/.26); b = 1+(B-1)*k
        secs.append([(math.cos(a)*w*b**.62, (math.sin(a)*d*(b if math.sin(a) > 0 else b**.35))+oy, WAIST+z) for a in [i*math.tau/24 for i in range(24)]])
    bits = [m.loft(secs, S.top)]
    bits.append(m.pair(lambda s: 0) or None)
    def sh(s): bits.append(ell(m, (.188*C, -.008, SHO-.028), .080*C**.6, (1.0, .92, .95))); bits.append(m.tube([(.05, -.02, SHO+.075), (.12*C, -.018, SHO+.040), (.19*C, -.01, SHO+.0)], .052, S.top, 10, r1=.060*C**.5)); (bits.append(ell(m, (.085, .098, WAIST+.335), .085*S.bust, (1.0, .8, .92))) if S.bust else None); (bits.append(ell(m, (.095*C, .085, WAIST+.36), .085*C, (1.1, .55, .75))) if C > 1.1 else None)
    m.pair(sh)
    tors = m.fuse(bits, S.top, .015, 6, 2200)
    tors_base = PAL[S.top][0]
    # soft baked folds + shading so cloth never looks like plastic
    m.paint(tors, lambda co, n: tuple(c*(1-.10*max(0, -n.z)-.07*max(0, math.sin(co.z*58+math.sin(co.x*19)*1.6))*max(0, 1-abs(co.z-WAIST-.07)/.10)) for c in tors_base)) if PAL[S.top][4] == 0 else None
    hem = [(w, d) for w, d in ((bw+.004, bd+.006),)][0]
    if not S.tucked: m.loft([ring(hem[0]+.004, hem[1]+.006, WAIST-.055), ring(hem[0]+.014, hem[1]+.016, WAIST-.05), ring(hem[0]+.016, hem[1]+.018, WAIST+.0), ring(hem[0]+.008, hem[1]+.012, WAIST+.02)], S.top, smooth=60)
    # ---------------------------------------------------------------- head
    m.part('head', (0, 0, NECK-.01), 'torso'); hz = NECK+.205
    old = m.xf.copy(); k = 1.10*S.hs
    m.xf = Matrix.Translation((0, 0, NECK)) @ Matrix.Diagonal((k, k, k, 1)) @ Matrix.Translation((0, 0, -NECK))
    hw = S.headw; jw = S.jaw; skn = S.skin
    P = [ell(m, (0, -.018, hz+.045), .182, (.94*hw, 1.0, .98)), ell(m, (0, .030, hz-.070), .145, (.97*jw, .92, .88)), ell(m, (0, .098, hz-.150), .062, (1.25*S.chin, .72*S.chin, .68)),
         ell(m, (0, .130, hz+.070), .052, (2.1*hw, .62*S.brow, .52)), m.cyl(.070*jw**.5, .20, (0, -.018, hz-.190), skn, seg=18, r2=.066*jw**.5),
         m.tube([(0, .150, hz+.055), (0, .172, hz+.018), (0, .190, hz-.018)], .020*S.nose**.5, skn, 10, r1=.026*S.nose), ell(m, (0, .190+.010*S.nosel, hz-.026), .031*S.nose, (1.0, .95, .88))]
    def sidebits(s):
        P.append(ell(m, (.082*jw, .088, hz-.050), .066*S.cheek, (.95, .74, .82))); P.append(ell(m, (.023*S.nose, .176, hz-.032), .019*S.nose, (1, 1, .85)))
        P.append(ell(m, (.176*hw, -.020, hz-.002), .046*S.ears, (.34, .78, 1.15), rot=(0, -8, -18))); P.append(ell(m, (.186*hw, -.030, hz+.010), .040*S.ears, (.30, .85, 1.1), rot=(0, -12, -24)))
    m.pair(sidebits)
    head = m.fuse(P, skn, .0105, 4, 3000)
    st = H2(S.stubblec)
    def skinp(v, n):
        q = m.xf.inverted() @ v; x, y, z = abs(q.x), q.y, q.z-hz; c = sk
        bl = max(0, 1-((x-.080)**2+(z+.045)**2)**.5/.060)*(y > .05)+max(0, 1-(x*x+(z+.028)**2+(y-.19)**2)**.5/.055)*1.1+(x > .165*hw)*(abs(z) < .06)*.75
        c = mixc(c, red, bl*S.blush)
        if S.stubble and z < -.035 and y > -.06: c = mixc(c, st, S.stubble*min(1, (-.035-z)/.04)*(.75+.25*hashn(q, 160)))
        if z < -.17: c = tuple(a*.90 for a in c)
        if y > .10 and .0 < z < .06 and x > .03: c = tuple(a*.93 for a in c)       # soft eye sockets
        return c
    m.paint(head, skinp)
    m.pair(lambda s: ell(m, (.192*hw, -.006, hz+.002), .022*S.ears, (.30, .8, 1.25), rot=(0, -8, -18), sub=2, mt='skinred' if S.skin == 'skin' else S.skin))
    # eyes: big glossy ball, iris, pupil, highlight, real lids
    ex, ey, ez = .066*S.eyegap, .128, hz+.030; R = .0405*S.eye
    m.part('eyes', (0, ey, ez), 'head'); PAL['iris_'+name] = (H2(S.iris), .85, 0, 0, 0)
    def eye(s):
        m.sphere(R, (ex, ey, ez), 'eye', (1, .92, 1.08), 18, 12); fx = ex-.006
        m.sphere(R*.52, (fx, ey+R*.60, ez), 'iris_'+name, (1, .72, 1.05), 16, 10); m.sphere(R*.30, (fx-.001, ey+R*.82, ez), 'pupil', (1, .55, 1.05), 12, 8)
    m.pair(eye)
    m.sphere(R*.10, (ex-.006+.010, ey+R*.96, ez+.011), 'eye', (1, .5, 1), 8, 6); m.sphere(R*.10, (-ex+.006+.010, ey+R*.96, ez+.011), 'eye', (1, .5, 1), 8, 6)
    m.cur = 'head'
    def lid(s):
        for up in (1, -1):
            bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=18, v_segments=12, radius=R*1.10)
            cut = (.62-S.lid*1.05)*R if up > 0 else .66*R
            geom = bm.verts[:]+bm.edges[:]+bm.faces[:]
            nrm = Vector((math.sin(math.radians(S.lidtilt))*(1 if up > 0 else 0), -.18, up)).normalized()
            bmesh.ops.bisect_plane(bm, geom=geom, plane_co=nrm*cut, plane_no=nrm, clear_inner=True)
            es = [e for e in bm.edges if e.is_boundary]
            if es: r = bmesh.ops.extrude_edge_only(bm, edges=es); vs = [v for v in r['geom'] if isinstance(v, bmesh.types.BMVert)]; bmesh.ops.scale(bm, verts=vs, vec=(.90, .90, .94))
            o = m.add_bm(bm, skn, 60, loc=(ex, ey, ez), scale=(1, .93, 1.08)); m.paint(o, lambda v, n: tuple(a*(.90 if up > 0 else .95) for a in sk))
    m.pair(lid)
    # brows: tapered, sculpted
    def browf(s):
        y0 = .166+.012*S.brow; zb = hz+.092+S.browh; t = math.tan(math.radians(S.browa))
        o = m.fuse([m.tube([(.022, y0+.004, zb-.036*0-t*.030), (.060, y0, zb+.010), (.108, y0-.030, zb-.004+t*.040)], .0115*S.browt, S.browc, 8, r1=.0065*S.browt)], S.browc, .006, 2, 160)
    if S.browt: m.pair(browf)
    # mouth (scales open when talking)
    mz = hz-.092; my = .158; mw = .046*S.mouthw
    m.part('mouth', (0, my, mz+.010), 'head')
    n = 9; top, bot = [], []
    for i in range(n+1):
        t = i/n*2-1; x = t*mw; cur = S.smile*.018*(t*t); yy = my+.008-.026*t*t
        top.append((x, yy, mz+.010+cur)); bot.append((x, yy, mz+.010+cur-.020*(1-t*t)**.6-.002))
    m.loft([[(p[0], p[1]-.02, p[2]) for p in top]+[(p[0], p[1]-.02, p[2]) for p in bot[::-1]], top+bot[::-1]], 'mouth', smooth=30)
    if S.teeth: tt = [(p[0]*.86, p[1]+.003, p[2]-.001) for p in top[1:-1]]; m.loft([[(p[0], p[1]-.012, p[2]) for p in tt]+[(p[0], p[1]-.012, p[2]-.0085*(1-(p[0]/mw)**2)) for p in tt[::-1]], tt+[(p[0], p[1], p[2]-.0085*(1-(p[0]/mw)**2)) for p in tt[::-1]]], 'teeth', smooth=30)
    PAL['lip_'+name] = (H2(S.lips) if S.lips else mixc(sk, (.62, .22, .20), .42), .45, 0, 0, 0)
    m.tube([(p[0]*1.05, p[1]+.001, p[2]+.003) for p in top], .0052 if not S.lips else .0075, 'lip_'+name, 7); m.tube([(p[0]*1.03, p[1]+.003, p[2]-.003) for p in bot], .0062 if not S.lips else .0085, 'lip_'+name, 7)
    m.part('jaw', (0, .02, hz-.05), 'head'); m.sphere(.004, (0, 0, hz-.12), S.skin, seg=6, rings=4)
    m.cur = 'head'
    S.hz = hz; S.m = m
    if getattr(S, 'head', None): S.head(m, hz, S)
    m.xf = old; m.cur = 'torso'
    if getattr(S, 'torso', None): S.torso(m, WAIST, S)
    if S.collar:
        for s in (-1, 1): m.hexa([(s*.012, .060, NECK-.045), (s*.080, .045, NECK-.035), (s*.092, .078, NECK-.070), (s*.040, .115, NECK-.095), (s*.012, .068, NECK-.030), (s*.078, .050, NECK-.012), (s*.096, .088, NECK-.062), (s*.040, .124, NECK-.088)], S.collar, .004)
        m.lathe([(.082, -.02), (.080, .022), (.072, .024)], S.collar, (0, -.012, NECK-.02), seg=20, smooth=60)
    # ---------------------------------------------------------------- arms
    A = S.arms
    def wr(r0, r1, L, n=10, w=.045, f=3.0): return [(r0+(r1-r0)*i/n+(r0*w*math.sin(i*f)*(i/n if i < n else 0)), -L*i/n) for i in range(n+1)]
    for s, n_ in ((-1, 'L'), (1, 'R')):
        sx = s*.212*C; sz = SHO-.030
        m.part('armU_'+n_, (sx, -.006, sz), 'torso')
        cl = S.top if S.sleeve > .3 else S.skin
        m.lathe([(0, .062*A), (.040*A, .050*A), (.062*A, .015)]+wr(.066*A, .056*A, .25, 9, .035)+[(.03, -.268), (0, -.27)], cl, (sx, -.006, sz), seg=18, smooth=80)
        if S.sleeve <= .3: m.lathe([(0, .070*A), (.046*A, .056*A), (.070*A, .015), (.076*A, -.05), (.082*A, -.125), (.080*A, -.130), (.070*A, -.125)], S.top, (sx, -.006, sz), seg=20, smooth=60)
        ex_ = sx+s*.004; ez_ = sz-.245
        m.part('armL_'+n_, (ex_, -.006, ez_), 'armU_'+n_)
        c2 = S.top if S.sleeve > .7 else S.skin
        m.lathe([(0, .058*A), (.040*A, .044*A), (.056*A, .012)]+wr(.056*A, .043*A, .205, 9, .05 if S.sleeve > .7 else .0)+([(.050*A, -.212), (.051*A, -.232), (.044*A, -.236)] if S.sleeve > .7 else [(.034, -.225), (0, -.23)]), c2, (ex_, -.006, ez_), seg=18, smooth=80)
        # hand: palm, four curled fingers, thumb, all fused
        hx, hy, hz2 = ex_, -.002, ez_-.268; g = getattr(S, 'gloves', None) or S.skin; q = [ell(m, (hx, hy, hz2), .044, (.62, .98, 1.12)), m.cyl(.030, .06, (hx, hy-.002, hz2+.045), g, seg=12)]
        for i in range(4):
            y = hy-.032+i*.0215; L = (.036, .043, .045, .038)[i]; q.append(m.tube([(hx, y, hz2-.030), (hx-s*.004, y+.001, hz2-.040-L*.55), (hx-s*.018, y+.002, hz2-.044-L)], .0128, g, 8, r1=.0112))
        q.append(m.tube([(hx-s*.004, hy+.030, hz2+.014), (hx-s*.012, hy+.055, hz2-.012), (hx-s*.018, hy+.058, hz2-.040)], .0145, g, 8, r1=.0125))
        h = m.fuse(q, g, .0072, 2, 700)
        if g == S.skin: m.paint(h, lambda v, n: mixc(sk, red, .25*S.blush*max(0, min(1, (hz2-.045-v.z)/.04))))
        m.anchor('hand_'+n_, (hx, .02, hz2-.05), 'armL_'+n_)
        # ------------------------------------------------------------ legs
        lx = s*.092*hp*max(1, B**.22); pt = S.pants; T = getattr(S, 'thigh', 1.)
        m.part('legU_'+n_, (lx, 0, HIP-.02), 'pelvis'); m.lathe([(0, .085), (.06*T, .070), (.090*T, .03)]+wr(.094*T, .069*T, .375, 11, .03)+[(.03, -.398), (0, -.40)], pt, (lx, 0, HIP-.02), seg=20, smooth=80)
        m.box((.006, .085, .012), (lx+s*.088*T, .02, HIP-.075), S.pants if pt != 'denim' else 'blue', .003, rot=(28, 0, 0))
        m.part('legL_'+n_, (lx, 0, HIP-.40), 'legU_'+n_); m.lathe([(0, .070), (.05*T, .058), (.070*T, .02)]+wr(.070*T, .070*T**.5, .315, 11, .045, 2.4)+[(.078, -.33), (.080, -.352), (.066, -.356)], pt, (lx, 0, HIP-.40), seg=20, smooth=80)
        m.part('foot_'+n_, (lx, 0, .085), 'legL_'+n_)
        m.fuse([m.cyl(.058, .12, (lx, -.012, .105), S.shoes, seg=16), ell(m, (lx, -.018, .055), .058, (1.0, 1.05, .85)), ell(m, (lx, .070, .046), .060, (1.0, 1.45, .70)), ell(m, (lx, .118, .040), .050, (1.12, 1.05, .74))], S.shoes, .010, 4, 700)
        sole = [(lx+math.cos(a)*(.062 if math.sin(a) < 0 else .066), .045+math.sin(a)*.140) for a in [i*math.tau/20 for i in range(20)]]; m.prism(sole, .026, (0, 0, .014), 'black' if S.shoes != 'black' else 'dash', 'z', .005)
        for i in range(4): m.box((.050, .008, .008), (lx, .048+i*.020, .118-i*.0125), 'cream' if S.shoes != 'white' else 'steel', .003, rot=(-28, 0, 0))
    m.cur = 'pelvis'
    return m

# ---- hair + gear
def hair(m, S, pts, c, voxel=.011, smooth=3, tris=1600, dark=None, streak=None, k=70.):
    """pts: list of (center rel. to head, radius, scale). Fused into sculpted hair with strand shading."""
    o = m.fuse([ell(m, (p[0], p[1], S.hz+p[2]), r, sc, mt=c) for p, r, sc in pts], c, voxel, smooth, tris, 60); b = PAL[c][0]; d = H2(dark) if dark else tuple(x*.62 for x in b); st = H2(streak) if streak else None
    def f(v, n):
        w = .5+.5*math.sin(v.x*k*1.6+v.y*k*.7+math.sin(v.z*22)*2.2); c2 = mixc(d, b, .35+.65*w)
        return mixc(c2, st, .7) if st and hashn(v, 55) > .45 else c2
    return m.paint(o, f)
def cap(m, hz, S, c='red', back='white', front=None):
    z = hz+.086; w = S.headw*1.02
    dome = m.lathe([(.193, -.004), (.194, .02), (.190, .062), (.165, .112), (.112, .146), (.05, .160), (0, .163)], c, (0, -.016, z), seg=28, smooth=80); dome.data.transform(m.xf @ Matrix.Diagonal((.955*w, 1.0, 1, 1)) @ m.xf.inverted())
    base = PAL[c][0]; m.paint(dome, lambda v, n: tuple(x*(.80 if abs(math.sin(math.atan2(v.x, v.y+.016)*3)) < .06 else 1) for x in base))
    m.sphere(.011, (0, -.016, z+.165), c)
    pts = []
    for sy, dz in ((0, 0), (1, 0)): pass
    secs = []
    for i in range(6):
        t = i/5; y = .150+.125*t; hw = .128*math.cos(t*1.15)**.8+.004; dz = -.018*t
        secs.append([(x*hw, y-.030*x*x*(1-t*.4), z+.010+dz-.030*x*x+e) for x, e in [(-1, 0), (-.6, .003), (0, .005), (.6, .003), (1, 0), (.6, -.006), (0, -.004), (-.6, -.006)]])
    m.loft(secs, c, smooth=60)
    if front:
        p = m.box((.125, .030, .062), (0, .172, z+.058), back, .012, rot=(20, 0, 0), seg=2); m.text(front, .050, (0, .1905, z+.056), 'black', 'BarlowCondensed-Bold.ttf', .008, rot=(110, 0, 180))
    m.box((.10, .012, .022), (0, -.212, z+.02), 'black', .004)
def glasses(m, hz, S, c='black', w=.082, h=.052, r=.006, round_=False, tilt=0., lens=True):
    gx = .066*S.eyegap; y = .176+.010*S.brow
    def f(s):
        if round_: pts = [(gx+math.cos(a)*w/2, y-.012*max(0, math.cos(a)), hz+.028+math.sin(a)*h/2) for a in [i*math.tau/18 for i in range(18)]]
        else:
            q = .010; raw = [(-w/2+q, -h/2), (w/2-q, -h/2), (w/2, -h/2+q), (w/2+.002, h/2-q+tilt), (w/2-q+.004, h/2+tilt), (-w/2+q, h/2), (-w/2, h/2-q), (-w/2, -h/2+q)]; pts = [(gx+a, y-.018*max(0, a/(w/2)), hz+.028+b) for a, b in raw]
        m.tube(pts, r, c, 7, closed=True); m.tube([(gx+w/2, y-.018, hz+.040+tilt), (.186*S.headw, .050, hz+.036), (.190*S.headw, -.02, hz+.022)], r*.95, c, 6)
        if lens:
            m.part('lens', (0, 0, hz), 'head'); m.loft([[(p[0], p[1]-.001, p[2]) for p in pts], [(p[0], p[1]+.001, p[2]) for p in pts]], 'clearglass'); m.cur = 'head'
    m.pair(f); m.tube([(-(gx-w/2), y, hz+.036), (0, y+.004, hz+.043), (gx-w/2, y, hz+.036)], r*1.05, c, 6)
def headset(m, hz, S, big=True):
    """THE HEADSET. It never comes off. Nobody has ever seen it come off."""
    w = .198*S.headw; pts = [(w*math.cos(a), -.022, hz+.045+.190*math.sin(a)) for a in [math.radians(-4+i*188/18) for i in range(19)]]
    m.tube(pts, .0095, 'black', 8); m.tube([(x*1.012, y, z+.003) for x, y, z in pts[4:15]], .015, 'gloss', 10)
    m.lathe([(0, -.022), (.044, -.022), (.052, -.012), (.053, .006), (.044, .018), (0, .020)], 'black', (-w-.002, -.018, hz+.006), 'x', 24, smooth=50); m.lathe([(.034, 0), (.030, -.012), (0, -.014)], 'gloss', (-w-.022, -.018, hz+.006), 'x', 20); m.box((.012, .030, .070), (-w-.012, -.020, hz+.062), 'gloss', .006, seg=2)
    m.box((.016, .034, .060), (w-.002, -.020, hz+.030), 'black', .008, seg=2)
    m.tube([(-w-.012, .012, hz-.020), (-w-.004, .075, hz-.062), (-.158, .140, hz-.092), (-.108, .178, hz-.100)], .0052, 'black', 8); m.fuse([ell(m, (-.098, .184, hz-.100), .021, (1.25, 1, 1), sub=2, mt='black')], 'black', .008, 1, 220)
def patchpocket(m, x, y, z, c, w=.085, h=.075, rot=(6, 0, 0)): m.box((w, .010, h), (x, y, z), c, .004, rot=rot); m.box((w+.004, .013, .022), (x, y+.002, z+h/2-.010), c, .004, rot=rot)

def joe():
    def head(m, hz, S):
        glasses(m, hz, S, 'black', .090, .056, .0068); headset(m, hz, S)
        rnd = random.Random(11); brown, grey, lite = H2('#54382a'), H2('#b9afa3'), H2('#8a6446')
        def bpaint(v, n):
            q = m.xf.inverted() @ v; x, z = q.x, q.z-hz
            g = max(0, 1-abs(x+.012)/.075)*max(0, min(1, (-z-.135)/.08)); g = min(1, g*1.35+.22*max(0, hashn(q, 60))*(z < -.10)); strand = .5+.5*math.sin(x*230+math.sin(z*60)*2.4+q.y*90)
            c = mixc(brown, lite, .55*strand); c = mixc(c, grey, g*(.72+.28*strand)); return c if n.y > -.4 else tuple(a*.8 for a in c)
        # upper beard + moustache live on the head
        up = [m.pair(lambda s: 0)]
        def side(s):
            up.append(ell(m, (.150, .010, hz-.030), .034, (.55, .95, 1.5))); up.append(ell(m, (.138, .048, hz-.085), .050, (.70, .95, 1.10))); up.append(ell(m, (.100, .090, hz-.130), .056, (1, .85, 1.0)))
            up.append(m.tube([(.004, .196, hz-.054), (.034, .188, hz-.062), (.064, .164, hz-.084), (.080, .142, hz-.112)], .0165, 'beardbrown', 9, r1=.013))
            for i in range(5): up.append(ell(m, (.150-.012*i, .02+.018*i, hz-.06-.022*i+rnd.uniform(-.01, .01)), .022, (.8, 1, 1.2)))
        m.pair(side); m.paint(m.fuse([u for u in up if u], 'beardbrown', .0082, 2, 1500, 70), bpaint)
        # the glorious lower beard swings with the jaw
        m.part('jaw', (0, .02, hz-.05), 'head'); lo = [ell(m, (0, .070, hz-.180), .098, (1.14, .82, .72)), ell(m, (0, .092, hz-.250), .092, (1.10, .78, .90)), ell(m, (0, .108, hz-.315), .066, (1.05, .74, 1.0)), ell(m, (0, .152, hz-.140), .030, (1.1, .7, .8))]
        for i in range(46):
            a = rnd.uniform(-1.35, 1.35); t = rnd.random(); z = -.135-.235*t; w = .118*(1-.55*t*t); lo.append(m.tube([(math.sin(a)*w, .058+math.cos(a)*(.080+.018*t), hz+z+.02), (math.sin(a)*w*1.10+rnd.uniform(-.01, .01), .064+math.cos(a)*(.094+.018*t), hz+z-.018), (math.sin(a)*w*1.02+rnd.uniform(-.014, .014), .070+math.cos(a)*(.092+.018*t), hz+z-.052)], .0165, 'beardbrown', 7, r1=.006))
        m.paint(m.fuse(lo, 'beardbrown', .0078, 1, 3000, 70), bpaint); m.cur = 'head'
    def torso(m, z, S):
        # black softshell: standing collar, zip, hi-vis piping, grey shoulder patches, hoodie underneath
        def ringc(r, z0, y0, g=40): return [(math.sin(a)*r, -math.cos(a)*r*.92+y0, z0-.028*max(0, -math.cos(math.pi-a))) for a in [math.radians(g+i*(360-2*g)/22+180) for i in range(23)]]
        a, b = ringc(.092, NECK-.055, -.004), ringc(.104, NECK+.020, -.004); m.loft([a+[(x*1.10, y*1.10, zz) for x, y, zz in a[::-1]], b+[(x*1.09, y*1.09, zz) for x, y, zz in b[::-1]]], 'jacket', smooth=60)
        m.lathe([(.088, -.03), (.086, .006), (.076, .012)], 'black', (0, -.004, NECK-.030), seg=22, smooth=60)
        m.box((.010, .010, .38), (0, .160, z+.205), 'steel', .002, rot=(-3, 0, 0)); m.box((.034, .006, .39), (0, .157, z+.205), 'black', .002, rot=(-3, 0, 0)); m.box((.012, .010, .026), (0, .168, z+.375), 'chrome', .003)
        def f(s):
            m.tube([(.190, .060, z+.475), (.150, .118, z+.405), (.128, .146, z+.330), (.150, .150, z+.190), (.168, .142, z+.060)], .0085, 'hivis', 8)
            m.tube([(.200, -.070, z+.470), (.150, -.128, z+.390), (.135, -.140, z+.200), (.150, -.128, z+.050)], .0085, 'hivis', 8); m.box((.010, .012, .090), (.095, .161, z+.13), 'steel', .003, rot=(-2, 0, 12))
        m.pair(f)
        # name patch
        m.box((.092, .008, .040), (-.088, .152, z+.335), 'white', .006, rot=(-10, 0, 8), seg=2); m.text('Joe', .040, (-.088, .158, z+.335), 'red', 'Lobster-Regular.ttf', .005, rot=(82, 0, 188))
        m.text("JOE'S", .098, (0, -.158, z+.345), 'hivis', 'LilitaOne-Regular.ttf', .012, rot=(94, 0, 0)); m.text('TOWING', .062, (0, -.162, z+.262), 'reflect', 'LilitaOne-Regular.ttf', .012, rot=(90, 0, 0))
    S = Spec(headw=1.0, jaw=1.06, cheek=1.05, nose=1.12, blush=.55, brow=1.15, browt=1.15, browc='beardbrown', browa=2, lid=.30, iris='#5f6f63', smile=.75, mouthw=1.0, belly=1.20, chest=1.13, arms=1.12, tucked=False, top='jacket', pants='denim', shoes='boot', head=head, torso=torso, hs=1.03)
    m = build('joe', S)
    for s, n in ((-1, 'L'), (1, 'R')):
        m.cur = 'armU_'+n; sx = s*.212*1.13; sz = SHO-.030
        m.lathe([(.0725, -.125), (.0745, -.130), (.0725, -.178), (.070, -.182)], 'hivis', (sx, -.006, sz), seg=20); m.lathe([(.0750, -.142), (.0748, -.166)], 'reflect', (sx, -.006, sz), seg=20)
        m.box((.014, .085, .085), (sx+s*.072, -.004, sz-.055), 'reflect', .010, rot=(0, s*-6, 0), seg=2)
    # keys, gloves in the back pocket
    m.cur = 'pelvis'; m.tube([(.200, .03, WAIST-.02), (.215, .035, WAIST-.05), (.205, .04, WAIST-.07)], .005, 'chrome', 6); [m.box((.006, .018, .045), (.212+.004*i, .03+.012*i, WAIST-.095), ('gold', 'steel', 'chrome')[i], .003, rot=(8*i-8, 0, 0)) for i in range(3)]; m.fuse([ell(m, (-.10, -.155, HIP+.02), .035, (1, .45, 1.1), mt='hivis'), m.pair(lambda s: 0)]+[m.tube([(-.125+.017*i, -.158, HIP+.03), (-.130+.020*i, -.165, HIP+.09)], .010, 'hivis', 7) for i in range(4)], 'hivis', .008, 2, 300)
    return m

def darlene():
    def head(m, hz, S):
        # a beehive with structural integrity
        q = [((0, -.030, .070), .186, (1.0, 1.0, .92)), ((0, -.100, -.02), .10, (1.35, .8, 1.3))]
        o = [ell(m, (p[0], p[1], hz+p[2]), r, sc, mt='rust') for p, r, sc in q]
        o += [m.tube([(math.cos(a)*(.168-.0085*a), -.040+math.sin(a)*(.160-.0085*a), hz+.115+.0165*a) for a in [i*.42 for i in range(42)]], .040, 'rust', 8, r1=.022)]; m.pair(lambda s: o.append(m.tube([(.120, .110, hz+.135), (.165, .060, hz+.075), (.176, .015, hz+.0)], .026, 'rust', 8, r1=.012)))
        h = m.fuse(o, 'rust', .012, 1, 3000, 60); a_, b_ = H2('#6d2413'), H2('#c4532a'); m.paint(h, lambda v, n: mixc(a_, b_, .5+.5*math.sin(v.z*150+math.atan2(v.x, v.y)*3)))
        glasses(m, hz, S, 'neonpink', .092, .054, .0075, tilt=.014); headset(m, hz, S); m.pair(lambda s: (m.sphere(.017, (.176, .006, hz-.062), 'gold'), m.sphere(.013, (.176, .006, hz-.088), 'gold')))
        m.sphere(.007, (.062, .150, hz-.070), 'mouth'); m.tube([(-.10, .115, hz+.235), (.02, .135, hz+.235)], .006, 'yellow', 6)          # beauty spot, forgotten pencil
        m.pair(lambda s: ell(m, (.068, .132, hz+.064), .030, (1.2, .55, .45), sub=2, mt='whale'))   # eyeshadow, 1983 to present
        m.tube([(.040, .166, hz-.096), (.075, .215, hz-.104)], .0052, 'white', 6); m.sphere(.0062, (.076, .217, hz-.104), 'neonred')   # unlit since the doctor
    def torso(m, z, S): [m.sphere(.0145, (math.sin(a)*.088, .052+math.cos(a)*.068, NECK-.060-.040*math.cos(a)), 'white') for a in [math.radians(-105+i*17.5) for i in range(13)]]; m.pair(lambda s: m.tube([(.050, .115, z+.46), (.030, .168, z+.26), (.034, .165, z+.02)], .012, 'white', 7)); [m.sphere(.010, (.012, .178, z+.30-.075*i), 'gold', (1, .5, 1)) for i in range(4)]
    return build('darlene', Spec(headw=.98, jaw=.98, cheek=1.12, chin=.85, nose=.85, blush=.8, lid=.58, eye=1.05, iris='#3b7d5c', browt=.55, browc='rust', browa=16, browh=.016, smile=-.15, lips='#d01f3c', teeth=False, mouthw=.82, top='neonpink', pants='khaki', shoes='white', belly=1.18, hips=1.22, chest=.90, bust=1.05, arms=.98, tucked=False, head=head, torso=torso))
def tater():
    def head(m, hz, S): cap(m, hz, S, 'orange', 'white', 'TOW'); hair(m, S, [((s*.158, y, z), .040, (.65, 1, 1.1)) for s in (-1, 1) for y, z in ((-.02, .045), (-.07, .02), (-.05, -.03))]+[((x, -.165, -.02), .048, (1, .7, 1.2)) for x in (-.09, -.03, .03, .09)], 'woodpale', dark='#8a5a28'); m.pair(lambda s: [m.sphere(.0048, (.052+.017*i, .163-.012*i, hz-.030+.012*(i % 2)), 'skin2', (1, .6, 1), 6, 5) for i in range(5)]); m.box((.026, .006, .014), (0, .172, hz-.090), 'mouth', .002)
    def torso(m, z, S):
        m.pair(lambda s: m.hexa([(.045, .118, z+.02), (.150, .110, z+.02), (.150, .122, z+.02), (.045, .150, z+.02), (.060, .070, z+.46), (.125, .060, z+.46), (.125, .085, z+.46), (.060, .098, z+.46)], 'hivis', .006)); m.pair(lambda s: m.hexa([(.010, -.142, z+.02), (.150, -.120, z+.02), (.150, -.100, z+.02), (.010, -.120, z+.02), (.010, -.125, z+.46), (.150, -.105, z+.46), (.150, -.08, z+.46), (.010, -.09, z+.46)], 'hivis', .006)); m.box((.31, .012, .034), (0, .140, z+.12), 'reflect', .003); m.text('TRAINEE', .055, (0, -.150, z+.30), 'black', 'BarlowCondensed-Bold.ttf', .008, rot=(90, 0, 0)); m.text('(PERMANENT)', .034, (0, -.150, z+.255), 'black', 'BarlowCondensed-Bold.ttf', .008, rot=(90, 0, 0))
    return build('tater', Spec(headw=.90, jaw=.82, chin=.75, cheek=.85, nose=1.05, nosel=1.8, ears=1.45, eye=1.18, lid=.08, iris='#4f86b8', browt=.7, browc='woodpale', browa=-10, browh=.002, smile=1.2, mouthw=1.15, blush=.75, top='white', belly=.84, chest=.86, arms=.80, thigh=.82, hips=.88, sleeve=.2, head=head, torso=torso))
def rhonda():
    def head(m, hz, S):
        d = m.lathe([(.192, -.01), (.193, .02), (.186, .065), (.150, .115), (.08, .145), (0, .152)], 'red', (0, -.020, hz+.084), seg=28, smooth=80); d.data.transform(m.xf @ Matrix.Diagonal((.98, 1.02, 1, 1)) @ m.xf.inverted()); rd, w = PAL['red'][0], (.95, .95, .92); m.paint(d, lambda v, n: w if (math.sin(math.atan2(v.x, v.y)*11)*math.sin(v.z*75)) > .72 else rd)
        m.fuse([ell(m, (0, -.215, hz+.045), .030, mt='red'), m.tube([(0, -.22, hz+.04), (.05, -.27, hz-.02), (.045, -.29, hz-.08)], .016, 'red', 8, r1=.022), m.tube([(0, -.22, hz+.04), (-.045, -.28, hz-.01), (-.055, -.28, hz-.06)], .016, 'red', 8, r1=.022)], 'red', .009, 2, 350)
        o = m.fuse([ell(m, (.012*(-1)**i, -.175-.010*min(i, 3), hz-.050-.046*i), .040-.0022*i, (1.05, .95, .85), mt='pupil') for i in range(8)]+[ell(m, (0, -.13, hz-.01), .10, (1.3, .75, .9), mt='pupil')], 'pupil', .009, 1, 900); m.cyl(.022, .02, (0, -.205, hz-.40), 'red', seg=12)
        m.pair(lambda s: (m.tube([(.180+.016*math.cos(a), -.006, hz-.062+.020*math.sin(a)) for a in [i*math.tau/12 for i in range(12)]], .004, 'gold', 6, True)))
        m.box((.030, .006, .012), (.118, .118, hz+.095), 'skin', .002, rot=(0, 20, -30))
    def torso(m, z, S): m.text('SHE LIFTS', .062, (0, .170, z+.345), 'white', 'LilitaOne-Regular.ttf', .014, rot=(83, 0, 180)); m.text('(TRUCKS)', .040, (0, .170, z+.285), 'yellow', 'LilitaOne-Regular.ttf', .014, rot=(88, 0, 180))
    m = build('rhonda', Spec(skin='skin2', headw=.98, jaw=1.10, chin=1.12, cheek=1.08, nose=.98, iris='#33200f', lid=.42, browt=1.1, browc='pupil', browa=-9, browh=-.012, smile=.5, lips='#8c3b34', blush=.35, top='black', belly=1.12, chest=1.32, bust=.95, arms=1.42, hips=1.12, thigh=1.18, sleeve=.2, head=head, torso=torso, hs=.99))
    m.cur = 'armU_R'; m.text('MOM', .040, (.212*1.32+.092, -.006, SHO-.19), 'blue', 'PermanentMarker-Regular.ttf', .012, rot=(90, 0, 90)); return m
def dub():
    def head(m, hz, S):
        cap(m, hz, S, 'green', 'white', 'FEED'); hair(m, S, [((s*.160, y, z), .040, (.6, 1, 1.15)) for s in (-1, 1) for y, z in ((-.01, .030), (-.06, .01), (-.06, -.045))]+[((x, -.165, -.02), .050, (1, .7, 1.2)) for x in (-.09, -.03, .03, .09)], 'white', dark='#b8b2a6')
        q = []; m.pair(lambda s: q.append(m.tube([(.002, .205, hz-.052), (.040, .200, hz-.058), (.078, .172, hz-.086), (.094, .150, hz-.130), (.090, .146, hz-.175)], .023, 'white', 10, r1=.010))); o = m.fuse(q, 'white', .0085, 2, 900, 70); a, b = H2('#cfc8bb'), H2('#fbf8f0'); m.paint(o, lambda v, n: mixc(a, b, .5+.5*math.sin(v.x*260+v.z*70)))
        m.tube([(.05, .166, hz-.098), (.10, .215, hz-.092)], .0035, 'hay', 5)      # emergency toothpick
    def torso(m, z, S):
        f = m.hexa([(-.130, .130, z+.13), (.130, .130, z+.13), (.130, .232, z+.13), (-.130, .232, z+.13), (-.092, .090, z+.41), (.092, .090, z+.41), (.092, .158, z+.41), (-.092, .158, z+.41)], 'denim', .010, 2); m.pair(lambda s: (m.tube([(.082, .140, z+.40), (.098, .085, z+.485), (.092, -.02, z+.520), (.060, -.115, z+.40), (.035, -.135, z+.15)], .016, 'denim', 8), m.cyl(.013, .012, (.080, .166, z+.390), 'gold', 'y', 12)))
        m.box((.095, .012, .070), (0, .200, z+.290), 'blue', .006, rot=(12, 0, 0)); m.tube([(-.02, .204, z+.31), (-.02, .192, z+.37)], .005, 'red', 6); m.tube([(.0, .204, z+.31), (.0, .192, z+.365)], .005, 'yellow', 6)
    return build('dub', Spec(skin='skinred', headw=1.04, jaw=1.12, cheek=1.22, chin=.9, nose=1.42, nosel=1.2, ears=1.22, brow=1.3, browt=1.8, browc='white', browa=0, browh=-.012, lid=.55, iris='#6d93ad', smile=.2, blush=.75, top='plaid', belly=1.55, chest=1.04, hips=1.12, arms=1.05, collar='plaid', belt=None, tucked=False, head=head, torso=torso))
def chad():
    def head(m, hz, S):
        hair(m, S, [((0, -.05, .075), .172, (1.0, .98, .86)), ((-.02, .085, .165), .075, (1.35, .9, .62)), ((.06, .100, .185), .060, (1.3, .9, .7)), ((-.09, .060, .160), .060, (1, 1, .8)), ((.02, .02, .205), .09, (1.3, 1.2, .5)), ((0, -.13, -.0), .095, (1.35, .75, 1.1))], 'yellow', dark='#a87420', streak='#fff0b0', k=95.); 
        m.box((.19, .030, .052), (0, .176, hz+.030), 'gloss', .018, seg=3); m.pair(lambda s: (m.box((.080, .016, .048), (.062, .188, hz+.028), 'neonblue', .014, seg=2), m.tube([(.10, .165, hz+.036), (.186, .03, hz+.036)], .006, 'gloss', 6)))
        m.box((.016, .050, .026), (.196, -.0, hz+.0), 'white', .007, seg=2); m.sphere(.005, (.205, .018, hz+.0), 'neonblue')
    def torso(m, z, S): m.text('P.E.T.S.', .036, (.090, .148, z+.360), 'white', 'BarlowCondensed-Bold.ttf', .012, rot=(80, 0, 176)); m.pair(lambda s: 0); [m.sphere(.007, (0, .135-.0*i, z+.44-.035*i), 'white', (1, .6, 1)) for i in range(2)]; m.tube([(-.075, .07, NECK-.055), (0, .118, NECK-.115), (.075, .07, NECK-.055)], .004, 'gold', 6)
    return build('chad', Spec(headw=.96, jaw=1.10, chin=1.55, cheek=.95, nose=.88, blush=.95, skin='skinred', browt=.8, browc='yellow', browa=9, smile=1.5, mouthw=1.35, lid=.3, top='neonblue', pants='white', shoes='white', belly=.92, chest=1.16, arms=1.08, sleeve=.2, collar='neonblue', belt='white', head=head, torso=torso))
def pickle():
    def head(m, hz, S):
        m.lathe([(.315, .012), (.322, .004), (.300, -.004), (.200, .002), (.188, .010), (.182, .095), (.150, .135), (.10, .120), (0, .112)], 'khaki', (0, -.016, hz+.085), seg=34, smooth=60); m.lathe([(.190, .012), (.1895, .042), (.184, .043)], 'black', (0, -.016, hz+.085), seg=34); m.sphere(.018, (0, .176, hz+.125), 'gold', (1, .5, 1.2), 8, 6)
        q = []; m.pair(lambda s: q.append(m.tube([(.0, .204, hz-.056), (.034, .196, hz-.062), (.056, .180, hz-.070)], .0175, 'beardbrown', 9, r1=.013))); m.paint(m.fuse(q, 'beardbrown', .007, 1, 400, 70), lambda v, n: mixc(H2('#3a2519'), H2('#74503a'), .5+.5*math.sin(v.x*300)))
        m.pair(lambda s: (m.sphere(.047, (.066, .150, hz+.024), 'gloss', (1.05, .75, .82), 16, 10), m.tube([(.108, .150, hz+.034), (.188, .02, hz+.036)], .004, 'gold', 6))); m.tube([(-.026, .186, hz+.036), (.026, .186, hz+.036)], .0042, 'gold', 6)
    def torso(m, z, S): m.fuse([m.sphere(.026, (-.090, .160, z+.345), 'gold', (1, .35, 1.15), 10, 8)], 'gold', .006, 1, 160); m.hexa([(-.030, .158, z+.02), (.030, .158, z+.02), (.030, .182, z+.02), (-.030, .182, z+.02), (-.014, .098, z+.47), (.014, .098, z+.47), (.014, .118, z+.47), (-.014, .118, z+.47)], 'black', .005); patchpocket(m, .090, .148, z+.330, 'khaki'); m.box((.075, .008, .018), (.090, .158, z+.385), 'gold', .003, rot=(-8, 0, -8)); m.text('PICKLE', .014, (.090, .164, z+.385), 'black', 'BarlowCondensed-Bold.ttf', .004, rot=(82, 0, 172)); m.pair(lambda s: m.box((.05, .10, .010), (.170, -.01, SHO+.052), 'black', .004, rot=(0, 22, 0)))
    return build('pickle', Spec(headw=1.0, jaw=1.16, chin=1.15, cheek=1.12, nose=1.15, blush=.6, stubble=.22, browt=1.3, browa=-6, smile=-.5, teeth=False, mouthw=.75, lid=.4, top='khaki', pants='khaki', shoes='black', belly=1.38, chest=1.08, collar='khaki', head=head, torso=torso))
def gary():
    def head(m, hz, S):
        hair(m, S, [((s*.158, y, z), .040, (.62, 1.05, 1.15)) for s in (-1, 1) for y, z in ((-.005, .040), (-.055, .035), (-.06, -.02))]+[((x, -.165, .0), .050, (1, .7, 1.2)) for x in (-.09, -.03, .03, .09)], 'beardgrey', dark='#6f665b'); [m.tube([(-.150, -.04+.02*i, hz+.120), (-.07, -.03+.024*i, hz+.224), (.03, -.02+.024*i, hz+.232), (.115, .0+.02*i, hz+.175)], .0042, 'beardbrown', 5) for i in range(6)]
        glasses(m, hz, S, 'gold', .078, .066, .0040, round_=True); m.box((.020, .010, .016), (0, .194, hz+.036), 'duct', .003); m.sphere(.012, (.09, .10, hz+.165), 'white', (1.8, .5, 1), 8, 6)       # tape on the glasses, bandage of unknown origin
    def torso(m, z, S): m.fuse([ell(m, (.02, .200, z+.025), .050, (1.7, .8, .85), mt='neongreen')], 'neongreen', .010, 2, 260); m.box((.12, .008, .006), (.02, .243, z+.040), 'black'); m.box((.010, .012, .40), (0, .166, z+.22), 'white', .002, rot=(-4, 0, 0)); m.pair(lambda s: m.hexa([(.015, .120, z+.25), (.19, .060, z+.25), (.19, .120, z+.25), (.015, .176, z+.25), (.015, .110, z+.30), (.19, .050, z+.30), (.19, .112, z+.30), (.015, .163, z+.30)], 'neonpink', .003)); m.tube([(-.06, .09, NECK-.06), (-.05, .15, z+.34), (.02, .185, z+.20)], .003, 'black', 5)
    return build('gary', Spec(headw=.98, jaw=.94, chin=.55, cheek=1.12, nose=1.22, ears=1.2, eye=1.15, eyegap=1.04, lid=.12, lidtilt=-8, iris='#6b8f5a', blush=.95, browt=.9, browc='beardgrey', browa=-18, browh=.018, smile=1.35, mouthw=1.12, top='copper', pants='khaki', shoes='white', belly=1.30, chest=.92, arms=.92, collar='copper', tucked=False, head=head, torso=torso))
def cowboy():
    def head(m, hz, S):
        secs = []
        for r, z, k_ in ((.300, .050, 1), (.290, .040, 1), (.200, .004, .25), (.186, .012, 0), (.178, .100, 0), (.150, .148, -.2), (.09, .150, -.6), (.02, .128, 0)): secs.append([(math.cos(a)*r*(1.0 if r > .19 else .95), -.016+math.sin(a)*r*(1.05), hz+.080+z*(1 if k_ <= 0 else abs(math.cos(a))**1.6*k_+.0)+(-.028*abs(math.sin(a)) if k_ < 0 else 0)) for a in [i*math.tau/34 for i in range(34)]])
        m.loft(secs, 'woodpale', cap=False, smooth=70); m.lathe([(.192, .010), (.188, .038)], 'leather', (0, -.016, hz+.080), seg=30); hair(m, S, [((s*.160, y, z), .036, (.6, 1, 1.2)) for s in (-1, 1) for y, z in ((-.01, .030), (-.06, .0))]+[((x, -.165, -.02), .048, (1, .7, 1.2)) for x in (-.09, -.03, .03, .09)], 'beardgrey')
        q = []; m.pair(lambda s: q.append(m.tube([(.0, .204, hz-.054), (.040, .196, hz-.066), (.070, .168, hz-.100), (.076, .155, hz-.150)], .020, 'beardgrey', 9, r1=.007))); m.fuse(q, 'beardgrey', .008, 2, 700, 70)
    def torso(m, z, S): m.pair(lambda s: patchpocket(m, .092, .146, z+.325, 'blue', .080, .070, (-10, 0, 0))); m.box((.012, .010, .40), (0, .157, z+.22), 'white', .002); m.sphere(.045, (0, .160, z-.012), 'gold', (1.3, .3, .95), 16, 10); m.fuse([m.tube([(-.05, .095, NECK-.075), (0, .125, NECK-.10), (.05, .095, NECK-.075)], .018, 'red', 8), ell(m, (0, .125, NECK-.12), .035, (1, .6, 1.2), mt='red')], 'red', .010, 2, 300)
    return build('cowboy', Spec(skin='skinred', headw=.95, jaw=1.02, chin=1.2, cheek=.92, nose=1.1, nosel=1.3, brow=1.25, lid=.6, iris='#5d86a5', browt=1.2, browc='beardgrey', browa=-4, smile=.2, blush=.6, stubble=.3, stubblec='#8d857a', top='blue', shoes='leather', belly=1.05, chest=1.02, belt='leather', collar='blue', head=head, torso=torso))
def lady():
    def head(m, hz, S):
        rnd = random.Random(2); hair(m, S, [((0, -.045, .070), .180, (1.02, .98, .92)), ((0, -.11, -.03), .11, (1.35, .8, 1.0))]+[((math.cos(a)*.150*c, -.035+math.sin(a)*.150*c, .07+.15*math.sqrt(max(0, 1-c*c))+.02), .050, (1, 1, 1)) for c in (1, .78, .45) for a in [i*.62+c for i in range(10)] if not (math.sin(a) > .55 and c > .9)], 'beardbrown', dark='#5a1f12', streak='#c8683a', tris=2400); glasses(m, hz, S, 'gold', .080, .066, .0042, round_=True); m.pair(lambda s: m.sphere(.012, (.182, .0, hz-.060), 'white')); m.tube([(.10, .15, hz+.0), (.150, .11, hz-.12), (.09, .10, hz-.21)], .0025, 'gold', 5)
    def torso(m, z, S): [m.fuse([ell(m, (x, .150-.12*abs(x), zz), .016, (1, .4, 1), sub=2, mt='neonpink')], 'neonpink', .006, 1, 60) for x, zz in ((-.09, z+.33), (.10, z+.28), (-.04, z+.20), (.05, z+.37), (.12, z+.12), (-.12, z+.14))]; m.fuse([ell(m, (.285, .03, z-.03), .075, (.6, 1.1, .95), mt='gold')], 'gold', .012, 3, 400); m.tube([(.285, -.03, z+.02), (.250, .0, z+.22), (.20, .0, z+.46), (.285, .08, z+.02)], .008, 'gold', 6)
    return build('lady', Spec(headw=.93, jaw=.92, chin=.8, cheek=1.1, nose=.95, nosel=1.2, ears=1.1, eye=1.02, lid=.34, iris='#6a86b5', browt=.6, browc='beardbrown', browa=8, smile=.9, lips='#c94a62', blush=1.0, top='copper', pants='neonpink', shoes='white', belly=1.16, chest=.82, bust=.95, hips=1.08, arms=.86, tucked=False, collar='white', head=head, torso=torso, hs=.97))
def suit():
    def head(m, hz, S): hair(m, S, [((0, -.048, .068), .180, (1.0, .98, .95)), ((.05, .070, .150), .072, (1.5, .8, .62)), ((-.10, .045, .115), .058, (.8, 1, 1.1)), ((.145, .0, .02), .040, (.6, 1, 1.9)), ((-.145, .0, .02), .040, (.6, 1, 1.9)), ((0, -.13, -.05), .105, (1.4, .72, 1.3))], 'pupil', dark='#0a0605', streak='#4a2c1c', k=90.); m.pair(lambda s: m.sphere(.010, (.176, .006, hz-.055), 'gold')); m.box((.014, .045, .022), (-.186, -.005, hz), 'black', .006, seg=2)
    def torso(m, z, S): m.hexa([(-.012, .140, z+.20), (.012, .140, z+.20), (.012, .160, z+.20), (-.012, .160, z+.20), (-.060, .085, z+.47), (.060, .085, z+.47), (.060, .112, z+.47), (-.060, .112, z+.47)], 'white', .004); m.pair(lambda s: m.hexa([(.002, .146, z+.18), (.030, .146, z+.18), (.030, .168, z+.18), (.002, .168, z+.18), (.055, .080, z+.48), (.105, .070, z+.48), (.110, .098, z+.46), (.050, .118, z+.47)], 'blue', .004)); m.sphere(.009, (0, .168, z+.13), 'gold', (1, .5, 1)); m.box((.05, .008, .012), (.095, .140, z+.36), 'white', .002)
    return build('suit', Spec(skin='skin3', headw=.94, jaw=.93, chin=.9, nose=.98, eye=1.05, lid=.40, iris='#2a170c', browt=.75, browc='pupil', browa=7, smile=.4, lips='#a83a3e', blush=.25, top='blue', pants='blue', shoes='black', belly=.92, chest=.92, bust=.95, arms=.88, hips=1.05, tucked=False, head=head, torso=torso))
def kid():
    def head(m, hz, S): hair(m, S, [((0, -.05, .075), .176, (1, .98, .9))]+[((math.sin(a)*.140*c, -.03+math.cos(a)*.140*c, .10+.13*math.sqrt(max(0, 1-c*c))+.03), .056, (1, 1, 1)) for c in (1, .72, .35) for a in [i*.72+c*2 for i in range(9)]], 'beardbrown', dark='#24150c', tris=2600, k=110.); m.pair(lambda s: m.lathe([(0, .026), (.044, .024), (.050, .008), (.046, -.012), (0, -.014)], 'neongreen', (.192, -.018, hz+.004), 'x', 20, smooth=50)); m.tube([(.196*math.cos(a), -.018, hz+.03+.225*math.sin(a)) for a in [i*math.pi/14 for i in range(15)]], .013, 'neongreen', 8)
    def torso(m, z, S): m.text('TOTALED', .058, (0, .150, z+.32), 'red', 'LilitaOne-Regular.ttf', .014, rot=(84, 0, 180)); m.text('MY 1ST CAR', .034, (0, .154, z+.265), 'black', 'LilitaOne-Regular.ttf', .014, rot=(88, 0, 180)); m.pair(lambda s: m.tube([(.10, -.09, z+.47), (.125, .05, z+.485), (.115, .125, z+.36), (.12, .10, z+.10), (.13, -.08, z+.06)], .014, 'black', 8)); m.fuse([ell(m, (0, -.185, z+.27), .13, (1, .62, 1.25), mt='blue')], 'blue', .016, 4, 500)
    return build('kid', Spec(skin='skin2', headw=.95, jaw=.90, chin=.8, nose=1.02, eye=1.12, lid=.46, iris='#3a2312', browt=1.0, browc='beardbrown', browa=2, smile=.9, blush=.4, freckles=True, stubble=.12, top='neonyellow', pants='black', shoes='red', belly=.88, chest=.88, arms=.84, thigh=.9, sleeve=.2, tucked=False, head=head, torso=torso))

def quad(name, bodyfn, legs, headp, headfn, tail, legm, legr, leglen):
    m = Model('a_'+name); m.part('torso', (0, 0, leglen)); bodyfn(m)
    m.part('head', headp, 'torso'); headfn(m)
    for i, (x, y) in enumerate(legs): m.part(f'leg{i}', (x, y, leglen), 'torso'); m.lathe([(legr*1.3, .06), (legr*1.1, -leglen*.4), (legr*.8, -leglen*.8), (legr*1.1, -leglen+.02), (0, -leglen)], legm, (x, y, leglen), seg=10, smooth=60)
    m.part('tail', tail[0], 'torso'); m.tube([tail[0]]+tail[1], tail[2], tail[3], 8, r1=tail[2]*.5); m.cur = 'torso'; return m
def dog():
    def b(m): m.blob(.16, (0, 0, .46), 'gold' if 0 else 'woodpale', (.85, 1.95, .95), 3, .03); m.blob(.15, (0, .22, .50), 'woodpale', (.9, 1, 1.1), 3, .03); m.lathe([(.115, -.02), (.12, 0), (.115, .02)], 'red', (0, .31, .60), seg=16, rot=(-40, 0, 0)); m.cyl(.025, .01, (0, .40, .52), 'gold', 'y', 10)
    def h(m): m.blob(.125, (0, .40, .74), 'woodpale', (.95, 1.0, .95), 3); m.blob(.068, (0, .53, .70), 'cream', (.9, 1.3, .8), 3); m.sphere(.026, (0, .625, .725), 'pupil'); m.pair(lambda s: (m.sphere(.020, (.048, .505, .775), 'pupil'), m.blob(.06, (.115, .37, .74), 'leather', (.45, .8, 1.5), 2))); m.box((.045, .09, .012), (.012, .59, .655), 'neonpink', .005, rot=(-20, 0, 0))
    return quad('dog', b, [(-.08, .22), (.08, .22), (-.08, -.22), (.08, -.22)], (0, .32, .62), h, ((0, -.30, .52), [(0, -.42, .62), (0, -.50, .76)], .035, 'woodpale'), 'woodpale', .034, .36)
def cow():
    def b(m):
        m.blob(.42, (0, 0, 1.0), 'white', (.85, 1.85, .88), 3, .02)
        for i, (x, y, z, r) in enumerate(((.30, .3, 1.1, .20), (-.32, -.1, 1.15, .22), (.28, -.45, 1.0, .2), (-.24, .5, 1.05, .16), (.05, -.2, 1.36, .22))): m.blob(r, (x, y, z), 'pupil', (.5 if abs(x) > .1 else 1, 1.2, .9 if abs(x) > .1 else .22), 2, .12, i)
        m.blob(.13, (0, -.30, .66), 'skin', (1, 1.1, .8), 2)
    def h(m): m.blob(.19, (0, .92, 1.22), 'white', (.85, 1.1, .95), 3); m.blob(.13, (0, 1.10, 1.13), 'skin', (1.05, .85, .8), 3); m.pair(lambda s: (m.sphere(.035, (.10, 1.06, 1.30), 'eye'), m.sphere(.022, (.105, 1.088, 1.30), 'pupil'), m.sphere(.018, (.05, 1.205, 1.15), 'mouth'), m.blob(.075, (.21, .88, 1.30), 'pupil', (1.4, .5, .7), 2), m.cyl(.025, .10, (.09, .87, 1.43), 'cream', seg=8, r2=.008, rot=(0, 18, 0)))); m.box((.07, .008, .07), (.27, .88, 1.27), 'yellow')
    return quad('cow', b, [(-.2, .48), (.2, .48), (-.2, -.5), (.2, -.5)], (0, .70, 1.15), h, ((0, -.75, 1.2), [(0, -.85, 1.0), (0, -.86, .70)], .03, 'white'), 'white', .065, .68)
def goose():
    def b(m): m.blob(.17, (0, -.05, .42), 'beardgrey', (.9, 1.6, .85), 3, .02); m.blob(.12, (0, .10, .38), 'cream', (.95, 1.1, .9), 3); m.pair(lambda s: m.blob(.12, (.12, -.08, .45), 'beardbrown', (.35, 1.8, .8), 2))
    def h(m): m.tube([(0, .14, .48), (0, .22, .62), (0, .20, .80)], .042, 'pupil', 10, r1=.035); m.blob(.058, (0, .22, .85), 'pupil', (.9, 1.2, .95), 3); m.pair(lambda s: (m.blob(.03, (.035, .215, .83), 'white', (.6, 1, 1), 2), m.sphere(.010, (.045, .255, .87), 'red'))); m.hexa([(-.022, .27, .83), (.022, .27, .83), (.012, .36, .825), (-.012, .36, .825), (-.02, .27, .86), (.02, .27, .86), (.010, .35, .840), (-.010, .35, .840)], 'pupil', .004)
    return quad('goose', b, [(-.06, 0), (.06, 0)], (0, .14, .48), h, ((0, -.28, .45), [(0, -.40, .48)], .05, 'beardgrey'), 'orange', .014, .28)

ALL = {f.__name__: f for f in (joe, darlene, tater, rhonda, dub, chad, pickle, gary, cowboy, lady, suit, kid, dog, cow, goose)}
BG = dict(joe=(.75, .10, .06), darlene=(.55, .12, .35), tater=(.85, .40, .05), rhonda=(.12, .12, .14), dub=(.12, .35, .12), chad=(.05, .45, .75), pickle=(.35, .28, .12), gary=(.10, .42, .38), cowboy=(.45, .25, .10), lady=(.45, .30, .55), suit=(.12, .18, .40), kid=(.7, .6, .05), dog=(.6, .1, .08), cow=(.25, .45, .2), goose=(.2, .3, .5))
if __name__ == '__main__':
    names = [a for a in sys.argv[sys.argv.index('--')+1:] if not a.startswith('--')]
    PD = os.path.join(HERE, '..', 'game', 'Assets', 'Resources', 'Portraits'); os.makedirs(PD, exist_ok=True)
    for k, f in ALL.items():
        if names and k not in names: continue
        reset(); m = f(); m.join(); m.export('People')
        if '--shot' in sys.argv:
            studio(f'{os.environ["SHOTS"]}/f_{k}.png', (0, 0, 1.58) if k not in ('dog', 'goose', 'cow') else (0, .2, .6), 2.4, 22, 5, (420, 420), 60)
            studio(f'{os.environ["SHOTS"]}/p_{k}.png', (0, 0, .92 if k not in ('dog', 'goose') else .4), 5.2 if k not in ('dog', 'goose') else 2.8, 28, 8, (320, 480), 55)
        # dialogue portrait
        for n in ('ground',):
            if bpy.data.objects.get(n): bpy.data.objects.remove(bpy.data.objects[n])
        h = {'dog': (0, .42, .72, 1.5), 'cow': (0, .95, 1.2, 2.6), 'goose': (0, .15, .75, 1.6)}.get(k, (0, .04, NECK+.17, 2.35))
        bpy.context.scene.render.film_transparent = True
        so = bpy.data.objects.get('sun')
        if so: bpy.data.objects.remove(so)
        c = bpy.data.objects.get('cam')
        if c: bpy.data.objects.remove(c)
        studio(f'{PD}/{k}.png', h[:3], h[3], 24, 4, (256, 256), 85, ground=False, sun=4.5, front=True)
