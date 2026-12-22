"""Reusable truck pieces."""
from lib import *

def arc(cy, cz, r, a0, a1, n=12):
    return [(cy+r*math.cos(math.radians(a0+(a1-a0)*i/n)), cz+r*math.sin(math.radians(a0+(a1-a0)*i/n))) for i in range(n+1)]

def fender(m, cy, cz, r_in, r_out, x, width, material, a0=-5, a1=185, bevel=.04):
    poly = arc(cy, cz, r_out, a0, a1, 14)+arc(cy, cz, r_in, a1, a0, 14)
    return m.prism(poly, width, (x, 0, 0), material, 'x', bevel, seg=2)

def strip(m, a, b, w, t, material, inward=0.):
    """Flat bar from a to b; w along y, t along x."""
    ax, ay, az = a; bx, by, bz = b
    return m.hexa([(ax-t, ay-w/2, az), (ax, ay-w/2, az), (ax, ay+w/2, az), (ax-t, ay+w/2, az),
                   (bx-t, by-w/2, bz), (bx, by-w/2, bz), (bx, by+w/2, bz), (bx-t, by+w/2, bz)], material, .012)

def cab(m, hw, hwt, yf, yft, yr, z0, zb, zr, paint='paint', open_=True, ext=0., visor=None, paint_low=None, rusty=False, doors=1, roofpaint=None, seat='leather'):
    """Hollow truck cab. yf/yft windshield base/top, yr back wall of the doors, ext = extra sleeper/extended length behind."""
    pl = paint_low or paint; rp = roofpaint or paint
    t = .06
    yb = yr-ext
    L = yf-yb
    def side(s):
        m.box((t, L, zb-z0), (hw-t/2, (yf+yb)/2, (z0+zb)/2), pl, .035, seg=2)
        # A pillar, B pillar
        strip(m, (hw, yf-.05, zb-.03), (hwt, yft-.05, zr), .11, .07, paint)
        strip(m, (hw, yr+.07, zb-.03), (hwt, yr+.07, zr), .15, .07, paint)
        if ext > 0:
            m.hexa([(hw-.07, yb, zb-.03), (hw, yb, zb-.03), (hw, yr+.05, zb-.03), (hw-.07, yr+.05, zb-.03),
                    (hwt-.07, yb, zr), (hwt, yb, zr), (hwt, yr+.05, zr), (hwt-.07, yr+.05, zr)], paint, .012)
        # belt trim, seams, handle
        m.box((.012, yf-yr-.12, .012), (hw+.004, (yf+yr)/2, zb-.05), 'black')
        for y in (yr+.10, yf-.10): m.box((.012, .012, zb-z0-.16), (hw+.004, y, (z0+zb)/2-.02), 'black')
        m.box((.012, yf-yr-.2, .012), (hw+.004, (yf+yr)/2, z0+.08), 'black')
        m.box((.035, .17, .035), (hw+.02, yr+.24, zb-.16), 'chrome', .012)
        g = 'clearglass' if open_ else 'glass'
        if open_: m.part('glass')
        m.hexa([(hw-.045, yr+.1, zb-.02), (hw-.03, yr+.1, zb-.02), (hw-.03, yf-.06, zb-.02), (hw-.045, yf-.06, zb-.02),
                (hwt-.045, yr+.1, zr-.02), (hwt-.03, yr+.1, zr-.02), (hwt-.03, yft-.06, zr-.02), (hwt-.045, yft-.06, zr-.02)], g)
        m.cur = 'body'
        if doors == 2:
            ym = (yr+yf)/2-.12
            strip(m, (hw+.002, ym, zb-.03), (hwt+.002, ym, zr), .12, .07, paint)
            m.box((.012, .012, zb-z0-.16), (hw+.004, ym, (z0+zb)/2-.02), 'black')
            m.box((.035, .17, .035), (hw+.02, ym+.2, zb-.16), 'chrome', .012)
    m.pair(side)
    # roof with a little crown
    m.frustum(yb-.02, yft+.02, zr-.03, hwt+.015, yb+.03, yft-.10, zr+.07, hwt-.10, rp, .03, 2)
    # windshield
    if open_: m.part('glass')
    m.hexa([(-hw+.05, yf-.06, zb-.02), (hw-.05, yf-.06, zb-.02), (hw-.05, yf-.045, zb-.02), (-hw+.05, yf-.045, zb-.02),
            (-hwt+.05, yft-.06, zr-.01), (hwt-.05, yft-.06, zr-.01), (hwt-.05, yft-.045, zr-.01), (-hwt+.05, yft-.045, zr-.01)], 'clearglass' if open_ else 'glass')
    m.cur = 'body'
    # cowl + wipers
    m.box((hw*2-.06, .12, .07), (0, yf-.02, zb-.03), 'black', .02)
    for x in (-.45*hw, .35*hw):
        dy = (yft-yf)
        m.tube([(x, yf-.02, zb+.01), (x+.34, yf-.02+dy*.30, zb+(zr-zb)*.32)], .009, 'black', 5)
    # firewall + floor + back wall
    m.box((hw*2-.08, .05, zb-z0), (0, yf-.08, (z0+zb)/2), pl if not open_ else 'dash')
    m.box((hw*2-.04, L, .05), (0, (yf+yb)/2, z0+.02), 'dash')
    m.box((hw*2-.02, .06, zb-z0+.06), (0, yb+.03, (z0+zb)/2+.03), pl, .03)
    if ext > 0:
        m.hexa([(-hw+.02, yb, zb-.03), (hw-.02, yb, zb-.03), (hw-.02, yb+.05, zb-.03), (-hw+.02, yb+.05, zb-.03),
                (-hwt+.02, yb, zr), (hwt-.02, yb, zr), (hwt-.02, yb+.05, zr), (-hwt+.02, yb+.05, zr)], paint)
        m.box((hw*1.1, .03, (zr-zb)*.45), (0, yb-.005, (zb+zr)/2), 'glass', .01)
    else:
        for s in (-1, 1): m.box((.16, .06, zr-zb+.02), (s*(hwt-.06), yb+.04, (zb+zr)/2), paint, .01)
        m.box((hwt*2, .06, .08), (0, yb+.04, zr-.04), paint, .01)
        if open_: m.part('glass')
        m.box((hwt*2-.2, .015, zr-zb-.02), (0, yb+.04, (zb+zr)/2), 'clearglass' if open_ else 'glass')
        m.cur = 'body'
    if open_:
        # interior
        m.box((hw*2-.14, .34, .26), (0, yf-.30, zb-.12), 'dash', .06, seg=2)
        m.box((.34, .06, .12), (-hw*.46, yf-.47, zb-.02), 'black', .03)
        zs = z0+(.38 if zr-z0 > 1.6 else .24)
        for x in ((-hw*.46, hw*.46) if hw > .85 else (-hw*.42, hw*.42)):
            m.box((.50, .50, .16), (x, yr+.42, zs), seat, .05, seg=2)
            m.box((.48, .14, .62), (x, yr+.17, zs+.34), seat, .05, rot=(-8, 0, 0), seg=2)
            m.box((.26, .10, .18), (x, yr+.12, zs+.74), seat, .04, seg=2)
        # steering wheel (own part so it turns)
        sw = (-hw*.46, min(yf-.58, yr+.80), zb+.02); m.tube([(sw[0], yf-.34, zb-.10), (sw[0], sw[1]+.02, sw[2]-.01)], .028, 'black', 8)
        m.part('steering', sw)
        ring = [(sw[0]+.19*math.cos(a), sw[1]+.19*math.sin(a)*.42, sw[2]+.19*math.sin(a)*.9) for a in [i*math.tau/18 for i in range(18)]]
        m.tube(ring, .016, 'black', 6, closed=True)
        m.box((.34, .03, .04), sw, 'black', .01, rot=(-25, 0, 0)); m.box((.035, .03, .17), (sw[0], sw[1]-.035, sw[2]-.078), 'black', .01, rot=(-25, 0, 0))
        m.cyl(.05, .04, sw, 'chrome', 'y', 10, rot=(-25, 0, 0))
        m.cur = 'body'
        # the sacred dash clutter: coffee, air freshener, hula girl
        m.cyl(.035, .10, (hw*.15, yf-.40, zb+.06), 'white', seg=10, r2=.042)
        m.cyl(.043, .012, (hw*.15, yf-.40, zb+.115), 'red', seg=10)
        m.tube([(0, yft-.12, zr-.03), (0, yft-.12, zr-.16)], .003, 'black', 4)
        m.prism([(-.045, 0), (.045, 0), (.018, .05), (.032, .05), (0, .12), (-.032, .05), (-.018, .05)], .006, (0, yft-.12, zr-.28), 'green', 'y')
        m.anchor('seat', (-hw*.46, yr+.42, zs+.08))
        m.anchor('seat_R', (hw*.46, yr+.42, zs+.08))
    m.anchor('door', (-hw-.75, (yf+yr)/2, 0))
    m.anchor('door_R', (hw+.75, (yf+yr)/2, 0))

def mirror_big(m, hw, y, z, h=.52, material='chrome', hi=(0, 0), lo=(0, 0)):
    """hi and lo: how far (in, back) the pillar has leaned away from the door where each arm is bolted on."""
    def f(s):
        m.tube([(hw-hi[0], y-.04-hi[1], z+h*.45), (hw+.26, y+.06, z+h*.42)], .014, 'steel', 6)
        m.tube([(hw-lo[0], y-.04-lo[1], z-h*.45), (hw+.26, y+.06, z-h*.42)], .014, 'steel', 6)
        m.box((.20, .10, h), (hw+.30, y+.07, z), material, .035, seg=2)
        m.box((.165, .012, h-.07), (hw+.30, y+.015, z), 'gloss', .01)
        m.sphere(.085, (hw+.30, y+.07, z-h*.5-.10), material, (1, .6, 1), 12, 8)
    m.pair(f)

def stack(m, x, y, z0, z1, r=.085, turn=True):
    """Chrome exhaust stack with a perforated heat shield and a curved tip."""
    m.cyl(r, z1-z0, (x, y, (z0+z1)/2), 'chrome', seg=18)
    m.cyl(r*1.28, (z1-z0)*.42, (x, y, z0+(z1-z0)*.36), 'chrome', seg=18, bevel=.015)
    for i in range(9):
        for a in range(-60, 61, 30):
            an = math.radians(a) if x > 0 else math.radians(180+a)
            m.box((.012, .022, .05), (x+math.cos(an)*r*1.285, y+math.sin(an)*r*1.285, z0+(z1-z0)*(.18+.04*i)), 'black', rot=(0, 0, math.degrees(an)))
    pts = [(x, y, z1-.02)]
    for i in range(1, 7):
        a = math.radians(i*11)
        pts.append((x, y-.42*(1-math.cos(a)), z1+.42*math.sin(a)))
    m.tube(pts, r, 'chrome', 16, r1=r*1.12)
    m.anchor('exhaust_R' if x > 0 else 'exhaust_L', pts[-1])

def beacon(m, loc, r=.075, code='strobeA'):
    m.cyl(r*1.15, .03, (loc[0], loc[1], loc[2]+.015), 'black', seg=12)
    m.lathe([(r, 0), (r*.98, r*1.0), (r*.7, r*1.6), (0, r*1.8)], code, (loc[0], loc[1], loc[2]+.03), seg=14)

def lightbar(m, y, z, w=1.3, seg=8, a='strobeA', b='strobeB'):
    m.box((w, .30, .05), (0, y, z+.025), 'black', .015)
    for i in range(seg):
        x = -w/2+(i+.5)*w/seg
        m.box((w/seg-.02, .27, .11), (x, y, z+.105), a if i % 2 == 0 else b, .025, seg=2)
    m.box((w*.98, .28, .012), (0, y, z+.166), 'black', .005)

def headlight(m, x, y, z, w, h, material='chrome', yaw=0):
    m.box((w+.05, .09, h+.05), (x, y, z), material, .03, rot=(0, 0, yaw), seg=2)
    m.box((w, .05, h), (x, y+.035, z), 'head', .025, rot=(0, 0, yaw), seg=2)

def grille(m, y, z0, z1, hw, bars=5, mesh='gloss', frame='chrome', slope=0., vertical=True, crown=.03):
    yc = y
    m.hexa([(-hw, yc-.10, z0), (hw, yc-.10, z0), (hw, yc, z0), (-hw, yc, z0),
            (-hw, yc-.10-slope, z1), (hw, yc-.10-slope, z1), (hw, yc-slope, z1), (-hw, yc-slope, z1)], frame, .035, 2)
    i = .055
    f = slope*(i/(z1-z0))
    m.hexa([(-hw+i, yc-.06, z0+i), (hw-i, yc-.06, z0+i), (hw-i, yc+.008-f, z0+i), (-hw+i, yc+.008-f, z0+i),
            (-hw+i, yc-.06-slope, z1-i), (hw-i, yc-.06-slope, z1-i), (hw-i, yc+.008-slope+f, z1-i), (-hw+i, yc+.008-slope+f, z1-i)], mesh)
    if vertical:
        for k in range(bars):
            x = -hw+i+(k+1)*(2*hw-2*i)/(bars+1)
            m.hexa([(x-.013, yc-.02, z0+i), (x+.013, yc-.02, z0+i), (x+.013, yc+.022-f, z0+i), (x-.013, yc+.022-f, z0+i),
                    (x-.013, yc-.02-slope, z1-i), (x+.013, yc-.02-slope, z1-i), (x+.013, yc+.022-slope+f, z1-i), (x-.013, yc+.022-slope+f, z1-i)], frame)
    else:
        for k in range(bars):
            q = (k+1)/(bars+1); z = z0+i+q*(z1-z0-2*i)
            m.box((2*hw-2*i, .035, .022), (0, yc+.004-slope*q, z), frame, .006)

def bumper(m, y, z, hw, h=.30, d=.16, material='chrome', wrap=.35, tow=True):
    poly = [(-hw, y-wrap), (-hw+.03, y-d*.2), (-hw+.18, y+d*.7), (hw-.18, y+d*.7), (hw-.03, y-d*.2), (hw, y-wrap), (hw-.07, y-wrap), (hw-.2, y), (-hw+.2, y), (-hw+.07, y-wrap)]
    m.prism(poly, h, (0, 0, z), material, 'z', .025, seg=2)
    if tow:
        for s in (-1, 1): m.box((.07, .16, .10), (s*hw*.38, y+d*.7+.03, z-.02), 'black', .02)

def license_plate(m, x, y, z, txt='JOE 918', back=False):
    m.box((.32, .015, .16), (x, y, z), 'plate', .01)
    s = -1 if back else 1
    m.text(txt, .10, (x, y+s*.012, z-.005), 'blue', 'BarlowCondensed-Bold.ttf', .006, rot=(90, 0, 0) if back else (90, 0, 180), res=1)

def door_sign(m, hw, y, z, lines, sizes, mats, fonts=None):
    """Lettering on both doors."""
    for s in (1, -1):
        zz = z
        for i, (l, sz, mt) in enumerate(zip(lines, sizes, mats)):
            m.text(l, sz, (s*(hw+.008), y, zz), mt, (fonts or ['Lobster-Regular.ttf']*9)[i], .008, rot=(90, 0, 90*s))
            zz -= sz*.95

def frame_rails(m, y0, y1, z, x=.42, h=.22, material='black'):
    for s in (-1, 1): m.box((.08, y1-y0, h), (s*x, (y0+y1)/2, z), material, .01)
    n = max(2, int((y1-y0)/1.4))
    for i in range(n): m.box((x*2, .08, h*.7), (0, y0+(i+.5)*(y1-y0)/n, z), material)

def axle(m, y, z, hw):
    m.cyl(.07, hw*2, (0, y, z), 'black', 'x', 10)
    m.sphere(.17, (0, y, z), 'black', (1, 1, 1), 10, 8)

def step_tank(m, hw, y, z, l, r=.27):
    """Chrome fuel tank with steps."""
    def f(s):
        m.cyl(r, l, (hw-r, y, z), 'chrome', 'y', 20, .03)
        for k in (-.3, .3): m.cyl(r+.01, .05, (hw-r, y+k*l, z), 'black', 'y', 20)
        m.box((.22, l*.8, .03), (hw-.1, y, z+r+.02), 'steel', .008)
        m.box((.20, l*.7, .03), (hw-.05, y, z-.05), 'steel', .008)
    m.pair(f)

def locker_side(m, hw, y0, y1, z0, z1, arches, r, material='paint', t=.5, ndoors=4, latch=True, top='alu'):
    """Wrecker body: one side as an extruded profile with wheel arches cut into the bottom edge."""
    prof = [(y1, z1), (y0, z1), (y0, z0)]
    for cy, cz in sorted(arches):
        a = math.degrees(math.asin(max(-1, min(1, (z0-cz)/r))))
        prof += arc(cy, cz, r, 180-a, a, 12)
    prof += [(y1, z0)]
    def f(s):
        m.prism(prof, t, (hw-t/2, 0, 0), material, 'x', .02)
        blocked = [(cy-r-.03, cy+r+.03) for cy, cz in arches]
        # doors along the upper band, full height where there is no wheel
        n = ndoors
        for i in range(n):
            a = y0+.08+(y1-y0-.16)*i/n; b = y0+.08+(y1-y0-.16)*(i+1)/n
            over = any(b > q0 and a < q1 for q0, q1 in blocked)
            zb = z0+.07
            if over: zb = max(cz+r+.05 for cy, cz in arches)
            if z1-zb < .16: continue
            za = z1-.07
            for (sz, lo) in (((.008, b-a-.05, .012), (hw+.001, (a+b)/2, za)), ((.008, b-a-.05, .012), (hw+.001, (a+b)/2, zb)),
                             ((.008, .012, za-zb), (hw+.001, a+.025, (za+zb)/2)), ((.008, .012, za-zb), (hw+.001, b-.025, (za+zb)/2))):
                m.box(sz, lo, 'black')
            if latch:
                m.cyl(.055, .02, (hw+.008, (a+b)/2, za-min(.14, (za-zb)*.5)), 'chrome', 'x', 14)
                m.box((.03, .035, .07), (hw+.02, (a+b)/2, za-min(.14, (za-zb)*.5)), 'steel', .008)
        # marker lights + reflective stripe
        for i in range(5):
            m.box((.02, .07, .03), (hw+.006, y0+.15+(y1-y0-.3)*i/4, z0+.035 if not any(q0 < y0+.15+(y1-y0-.3)*i/4 < q1 for q0, q1 in blocked) else z1-.035), 'marker', .008)
    m.pair(f)

def rear_lights(m, hw, y, z, gap=.28, strobes=True):
    def f(s):
        x = hw-.16
        m.box((.13, .04, .13), (x, y-.02, z), 'tail', .02)
        m.box((.13, .04, .09), (x, y-.02, z-.14), 'blinkR' if s > 0 else 'blinkL', .02)
        m.box((.10, .04, .07), (x-.15, y-.02, z), 'reverse', .015)
        if strobes: m.box((.16, .04, .05), (x-.02, y-.02, z+.13), 'strobeA' if s > 0 else 'strobeB', .015)
    m.pair(f)

def mudflap(m, hw, y, z, w=.55, h=.55):
    def f(s):
        m.box((w, .02, h), (hw-w/2-.02, y, z), 'black', .005)
        m.box((w, .025, .06), (hw-w/2-.02, y, z-h/2+.05), 'chrome', .005)
    m.pair(f)

def winch(m, loc, r=.16, w=.42):
    x, y, z = loc
    m.cyl(r*.72, w, loc, 'cable', 'x', 18)
    for k in range(7): m.lathe([(r*.74, -.01), (r*.78, 0), (r*.74, .01)], 'steel', (x-w/2+.04+k*(w-.08)/6, y, z), 'x', 18)
    for s in (-1, 1): m.cyl(r, .035, (x+s*w/2, y, z), 'black', 'x', 18, .008)
    m.box((.12, .22, .2), (x+w/2+.09, y, z), 'darksteel', .02)

def hook(m, loc, s=1.):
    x, y, z = loc
    pts = [(x, y, z), (x, y, z-.10*s)]
    for i in range(9):
        a = math.radians(90-i*32)
        pts.append((x, y+.07*s*math.cos(a), z-.17*s+.07*s*math.sin(a)))
    m.tube(pts, .018*s, 'steel', 7)
    m.sphere(.04*s, (x, y, z), 'red', (1, 1, 1), 10, 8)

def stinger(m, y, z, reach, hw=.62, r=.09, heavy=False, pivot_y=None):
    """Under-lift / wheel lift. Part 'stinger' pivots at the frame, 'crossbar' slides out of it."""
    c = 'black'
    m.part('stinger', (0, y, z))
    m.box((r*2.2, reach, r*2), (0, y-reach/2+.1, z), c, .02)
    m.box((r*1.3, .3, r*3.2), (0, y+.05, z+r*1.4), c, .02)
    m.part('crossbar', (0, y-reach+.1, z), 'stinger')
    m.box((r*1.7, reach*.9, r*1.5), (0, y-reach*.55+.1, z), 'steel', .015)
    m.box((hw*2, r*1.7, r*1.7), (0, y-reach+.05, z), c, .02)
    if heavy:
        for s in (-1, 1):
            m.box((.14, .34, .10), (s*hw*.72, y-reach-.12, z+.05), 'darksteel', .02)
            m.box((.14, .10, .24), (s*hw*.72, y-reach-.26, z+.15), 'yellow', .02)
    else:
        for s in (-1, 1):
            m.box((.07, .62, .07), (s*hw*.98, y-reach-.22, z), c, .015)
            m.box((.36, .07, .07), (s*hw*.76, y-reach-.52, z), 'yellow', .015)
            m.box((.36, .07, .07), (s*hw*.76, y-reach+.02, z), 'yellow', .015)
    m.anchor('hitch', (0, y-reach-(.26 if heavy else .25), z+(.2 if heavy else .05)), 'crossbar')
    m.cur = 'body'
