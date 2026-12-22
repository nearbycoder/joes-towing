import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
"""Everything in Tulsa that will eventually need a tow."""
from truckparts import *
import random

def interp(keys, y):
    """Smooth interpolation of (y, a, b, c...) keyframes."""
    if y <= keys[0][0]: return keys[0][1:]
    for a, b in zip(keys, keys[1:]):
        if y <= b[0]:
            t = (y-a[0])/(b[0]-a[0]); t = t*t*(3-2*t)
            return [p+(q-p)*t for p, q in zip(a[1:], b[1:])]
    return keys[-1][1:]

def shell(m, keys, material='paint', n=30, crown=.035, line=.985):
    """Car lower body. keys: (y, halfwidth, zbottom, ztop)."""
    y0, y1 = keys[0][0], keys[-1][0]
    ys = sorted(set([y0+(y1-y0)*i/n for i in range(n+1)]+[k[0] for k in keys]))
    secs = []
    for y in ys:
        w, zb, zt = interp(keys, y); h = zt-zb
        half = [(0, zb), (w*.80, zb), (w*.95, zb+.06*h), (w*.99, zb+.25*h), (w, zb+.50*h), (w*line, zb+.74*h), (w*.965, zt-.05), (w*.92, zt-.012), (w*.80, zt+crown*.35), (w*.45, zt+crown*.85), (0, zt+crown)]
        ring = [(x, y, z) for x, z in half]+[(-x, y, z) for x, z in half[-2:0:-1]]
        secs.append(ring)
    return m.loft(secs, material, smooth=42)

def side_x(keys, y, zfrac):
    w, zb, zt = interp(keys, y)
    return w*(1.0 if zfrac < .6 else .985)

def arches(m, body, ws, hw, r):
    cut = []
    for y, R in ws:
        for s in (-1, 1): cut.append(m.cyl(R+r, .62, (s*(hw-.10), y, R+.02), 'black', 'x', 28))
    m.cut(body, cut)
    for y, R in ws:
        for s in (-1, 1): m.cyl(R+r-.004, .02, (s*(hw-.40), y, R+.02), 'black', 'x', 24)
        m.pair(lambda s: fender(m, y, R+.02, R+r-.004, R+r+.022, hw-.012, .05, 'paintdark', 0, 180, .008))

def greenhouse(m, b0, b1, zb, t0, t1, zt, hb, ht, pillars, paint='paint', roof=None, glass='glass', rear_solid=False, rounding=.05):
    """b0/b1 rear/front of the base, t0/t1 rear/front of the roof. pillars: list of fractions 0..1 along the length."""
    m.frustum(b0, b1, zb-.02, hb, t0, t1, zt, ht, glass, .025, 2)
    m.frustum(t0-.03, t1+.03, zt-.03, ht+.02, t0+.10, t1-.12, zt+.055, ht-.10, roof or paint, .028, 2)
    def f(s):
        for p, w in pillars:
            yb = b0+(b1-b0)*p; yt = t0+(t1-t0)*p
            strip(m, (hb+.012, yb, zb-.02), (ht+.022, yt, zt), w, .05, paint)
        # belt chrome
        m.box((.014, (b1-b0)*.94, .02), (hb+.012, (b0+b1)/2, zb+.012), 'chrome', .004)
    m.pair(f)

def lamps(m, hw, yf, yr, zf, zr, style='wide'):
    def f(s):
        m.box((.36, .12, .14), (hw-.24, yf-.02, zf), 'gloss', .03, rot=(0, 0, -12), seg=2); m.box((.30, .10, .10), (hw-.24, yf+.005, zf), 'head', .03, rot=(0, 0, -12), seg=2)
        m.box((.07, .12, .08), (hw-.075, yf-.075, zf), 'blinkR' if s > 0 else 'blinkL', .02, rot=(0, 0, -35))
        m.box((.34, .10, .14), (hw-.24, yr+.02, zr), 'tail', .03, rot=(0, 0, 10), seg=2); m.box((.10, .105, .05), (hw-.30, yr+.012, zr-.02), 'reverse', .01, rot=(0, 0, 10))
        m.box((.10, .105, .05), (hw-.16, yr+.015, zr-.02), 'blinkR' if s > 0 else 'blinkL', .01, rot=(0, 0, 10))
    m.pair(f)

def seams(m, keys, ys, z0, z1, handles):
    def f(s):
        for y in ys:
            w, zb, zt = interp(keys, y)
            m.box((.012, .012, z1-z0), (w*1.0, y, (z0+z1)/2), 'black')
        for y, z in handles:
            w, zb, zt = interp(keys, y); m.box((.03, .17, .03), (w*.995+.008, y, z), 'chrome', .01)
    m.pair(f)

def anchors(m, yf, yr, hw, zt, z=.35):
    m.anchor('hook_F', (0, yf, z)); m.anchor('hook_R', (0, yr, z))
    m.anchor('hook_SL', (-hw, 0, zt)); m.anchor('hook_SR', (hw, 0, zt))
    m.anchor('door', (-hw-.7, 0, 0)); m.anchor('hood', (0, yf-.4, z+.6))

def fourwheels(m, fy, ry, x, R, w, style):
    for n, y, s in (('wheel_FL', fy, -1), ('wheel_FR', fy, 1), ('wheel_RL', ry, -1), ('wheel_RR', ry, 1)): wheel(m, n, (s*x, y, R), R, w, style, s)

PLATES = ['TULSA 1', 'OKC BYE', 'IM L8', 'NO TOW', 'B4CON', 'H0WDY', 'GAS PLZ', '2 FAST', 'MOMVAN', 'YEEHAW']

def car(name, L=4.6, hw=.90, R=.33, fy=1.40, ry=-1.36, hood=.86, belt=.93, tail=.98, roof=1.42, b=(-1.72, .92), t=(-1.05, .28), ht=.62, pill=((.06, .10), (.50, .08), (.965, .07)), style='alloy5',
        nose=.70, zb=.20, doors=(-.98, -.12, .88), grille_=True, plate=None, roofm=None, rail=False, extra=None, lampz=None, spoiler=False, paint='paint', hatch=False):
    m = Model('car_'+name); f, r = L/2, -L/2
    keys = [(r, hw-.13, zb+.18, tail-.10), (r+.07, hw-.05, zb+.06, tail-.02), (r+.35, hw-.015, zb, tail), (b[0]+.1, hw, zb, max(tail, belt-.01)), (0, hw, zb, belt), (b[1]-.05, hw, zb, belt-.02), (b[1]+.25, hw, zb, hood+.02), (f-.55, hw-.02, zb, hood-.03), (f-.12, hw-.09, zb+.02, nose+.02), (f, hw-.20, zb+.14, nose-.07)]
    body = shell(m, keys, paint)
    arches(m, body, [(fy, R), (ry, R)], hw, .07)
    greenhouse(m, b[0], b[1], belt, t[0], t[1], roof, hw-.085, ht, pill, paint, roofm)
    lz = lampz or nose-.06; lamps(m, hw-.05, f-.06, r+.06, lz, tail-.17)
    seams(m, keys, doors, zb+.12, belt-.08, [(doors[1]+.16, belt-.13)]+([(doors[0]+.16, belt-.13)] if len(doors) > 2 else []))
    if grille_:
        m.box((hw*1.0, .10, .15), (0, f-.035, nose-.10), 'gloss', .02)
        for i in range(3): m.box((hw*.95, .02, .012), (0, f+.018, nose-.14+i*.04), 'chrome')
    m.box((hw*1.5, .12, .10), (0, f-.05, zb+.13), 'black', .02); m.box((hw*1.3, .10, .10), (0, r+.045, zb+.14), 'black', .02)
    m.cyl(.03, .14, (hw*.55, r+.03, zb+.03), 'chrome', 'y', 10)
    license_plate(m, 0, r-.0, tail-.36, plate or random.Random(name).choice(PLATES), True)
    m.pair(lambda s: (m.box((.16, .09, .11), (hw+.05, b[1]-.22, belt+.06), paint, .03, seg=2), m.box((.13, .01, .08), (hw+.05, b[1]-.27, belt+.06), 'chrome', .005)))
    # hood shut line
    m.box((hw*1.7, .012, .012), (0, b[1]+.22, hood+.045), 'black'); m.box((hw*1.55, .012, .012), (0, b[0]-.14, tail+.028), 'black') if not hatch else None
    if rail: m.pair(lambda s: m.box((.035, (t[1]-t[0])*.85, .035), (ht-.03, (t[0]+t[1])/2, roof+.085), 'chrome', .012))
    if spoiler: m.box((hw*1.6, .22, .03), (0, r+.14, tail+.16), paint, .01); m.pair(lambda s: m.box((.04, .12, .15), (.5, r+.16, tail+.08), 'black', .01))
    fourwheels(m, fy, ry, hw-.11, R, .22, style)
    anchors(m, f-.1, r+.1, hw, roof*.72)
    m.anchor('top', (0, (t[0]+t[1])/2, roof+.05))
    if extra: extra(m)
    return m

def sedan(): return car('sedan')
def police():
    def x(m):
        m.box((1.0, .26, .10), (0, -.35, 1.53), 'black', .02)
        for i in range(6): m.box((.15, .23, .09), (-.40+i*.16, -.35, 1.59), 'strobeR' if i < 3 else 'strobeU', .02)
        m.pair(lambda s: m.box((.015, 1.75, .44), (.895, -.02, .64), 'white', .004))
        for s in (1, -1): m.text('TROOPER', .21, (s*.906, -.02, .66), 'blue', 'BarlowCondensed-Bold.ttf', .006, rot=(90, 0, 90*s))
        m.tube([(-.34, 2.42, .42), (-.34, 2.42, .72), (.34, 2.42, .72), (.34, 2.42, .42)], .03, 'black', 8)
    return car('police', L=4.8, hw=.92, R=.34, style='steel', extra=x, plate='TICKET')
def hatch(): return car('hatch', L=3.85, hw=.84, R=.30, fy=1.18, ry=-1.16, hood=.86, belt=.94, tail=1.0, roof=1.47, b=(-1.72, .82), t=(-1.42, .22), ht=.60, pill=((.05, .16), (.46, .08), (.965, .07)), doors=(-.05, .80), hatch=True, plate='SMOL')
def minivan():
    def x(m):   # Gary's legendary minivan: dents, tape, stick family, mystery stain
        m.box((.02, .5, .3), (.93, -1.5, .72), 'primer', .01, rot=(0, 0, 0)); m.box((.6, .02, .05), (.2, 2.40, .50), 'duct', rot=(0, 12, 0)); m.box((.6, .02, .05), (.3, 2.40, .47), 'duct', rot=(0, -9, 0))
        for i, h in enumerate((.17, .15, .11, .09, .07, .06)):
            q = -.55+i*.10
            m.cyl(.018, .008, (q, -2.165-.035, 1.13+h), 'white', 'y', 8); m.box((.012, .008, h*.7), (q, -2.17-.04, 1.13+h*.5), 'white')
        m.lathe([(.05, 0), (.03, .05), (.03, .10), (.055, .11), (.0, .115)], 'white', (.45, -.9, 1.83), seg=10)  # forgotten coffee on the roof
    return car('minivan', L=4.9, hw=.96, R=.33, fy=1.55, ry=-1.45, hood=.98, belt=1.05, tail=1.10, roof=1.76, b=(-2.28, 1.45), t=(-2.12, .55), ht=.74, pill=((.03, .12), (.36, .09), (.66, .09), (.972, .07)), doors=(-.85, .22, 1.25), style='steel', nose=.76, hatch=True, plate='GARY', rail=True, extra=x)
def suv(): return car('suv', L=4.85, hw=.98, R=.39, fy=1.45, ry=-1.42, hood=1.12, belt=1.18, tail=1.18, roof=1.78, b=(-2.22, .92), t=(-2.05, .42), ht=.76, pill=((.03, .13), (.33, .09), (.64, .09), (.97, .08)), style='alloy6', nose=.98, zb=.32, doors=(-1.0, -.12, .85), hatch=True, rail=True)
def sports(): return car('sports', L=4.45, hw=.96, R=.32, fy=1.36, ry=-1.32, hood=.82, belt=.86, tail=.94, roof=1.21, b=(-1.75, .72), t=(-.78, -.05), ht=.58, pill=((.10, .22), (.96, .06)), doors=(-.72, .62), nose=.62, zb=.14, style='alloy10', spoiler=True, plate='ZOOMER')
def limo(): return car('limo', L=8.2, hw=.92, R=.34, fy=3.10, ry=-3.0, b=(-3.40, 2.62), t=(-2.75, 1.98), pill=((.03, .10), (.2, .10), (.38, .08), (.60, .08), (.80, .10), (.983, .06)), doors=(-2.75, -1.75, 1.6, 2.55), plate='PROM 98')
def cadillac(): 
    def x(m):
        m.pair(lambda s: (m.hexa([(.80, -2.75, .95), (.86, -2.75, .95), (.90, -1.6, .95), (.84, -1.6, .95), (.82, -2.85, 1.28), (.85, -2.85, 1.28), (.89, -1.7, 1.0), (.86, -1.7, 1.0)], 'paint', .01), m.lathe([(.05, 0), (.045, .12), (0, .2)], 'tail', (.835, -2.80, 1.13), 'y', 10, rot=(180, 0, 0))))
    return car('classic', L=5.6, hw=.98, R=.36, fy=1.75, ry=-1.6, b=(-1.6, 1.0), t=(-.95, .45), roofm='white', style='steel', doors=(-.55, .9), hood=.92, plate='ELVIS', extra=x)

def pickup():
    m = Model('car_pickup'); hw = .99; R = .41; fy, ry = 1.95, -1.65
    frame_rails(m, -2.7, 2.6, .55, .40, .16)
    cab(m, hw, .84, 1.12, .60, -1.02, .55, 1.25, 1.92, open_=False, doors=2)
    from trucks2 import pickup_front
    pickup_front(m, hw, 1.10, 2.75, 1.27, fy, R, 'paint', 'modern')
    m.pair(lambda s: (headlight(m, .78, 2.76, .98, .30, .20, 'gloss'), m.box((.07, .05, .20), (.965, 2.73, .98), 'blinkR' if s > 0 else 'blinkL', .015)))
    bumper(m, 2.84, .60, hw, .20, .09, 'chrome', .2, False)
    y0, y1 = -2.75, -1.10
    def bed(s):
        prof = [(y1, 1.22), (y0, 1.22), (y0, .56), (ry-R-.08, .56)]+arc(ry, R, R+.08, 175, 5, 12)+[(y1, .56)]
        m.prism(prof, .09, (hw-.045, 0, 0), 'paint', 'x', .02); fender(m, ry, R, R+.07, R+.115, hw+.005, .06, 'paintdark', 5, 175, .012)
        m.box((.11, 1.64, .04), (hw-.05, -1.92, 1.235), 'black', .01); m.box((.10, .05, .26), (hw-.06, y0-.005, .98), 'tail', .02); m.box((.08, .05, .06), (hw-.06, y0-.01, .98), 'reverse', .01); m.box((.10, .05, .06), (hw-.06, y0-.008, .80), 'blinkR' if s > 0 else 'blinkL', .01)
    m.pair(bed)
    m.box((hw*2-.1, 1.65, .05), (0, -1.92, .74), 'black'); m.box((hw*2-.24, .06, .58), (0, y0+.02, .93), 'paint', .02); m.text('PICKUP', .20, (0, y0-.015, .95), 'chrome', 'BarlowCondensed-Bold.ttf', .012, rot=(90, 0, 0))
    m.box((hw*2-.05, .12, .16), (0, y0-.04, .55), 'chrome', .02); license_plate(m, 0, y0-.11, .56, 'YEEHAW', True); mirror_big(m, hw, .98, 1.46, .26, 'gloss')
    fourwheels(m, fy, ry, .84, R, .26, 'alloy6'); anchors(m, 2.7, -2.7, hw, 1.3, .45); m.anchor('top', (0, 0, 1.95)); return m

def boxcab(m, hw, yf, zr, sl=.55, paint='paint', z0=.45, zb=1.15, nose=.75, R=.38, fy=1.9, grille_='gloss', yb=None):
    """Van / cutaway nose: yf = windshield base."""
    cab(m, hw, hw-.10, yf, yf-sl, yf-1.45, z0, zb, zr, paint, open_=False)
    from trucks2 import pickup_front
    pickup_front(m, hw, yf-.02, yf+nose, zb+.02, fy, R, paint, 'modern')
    yn = yf+nose
    m.pair(lambda s: (headlight(m, hw-.22, yn+.01, zb-.30, .28, .20, 'gloss'), m.box((.07, .05, .20), (hw-.035, yn-.02, zb-.30), 'blinkR' if s > 0 else 'blinkL', .015)))
    bumper(m, yn+.09, z0+.08, hw+.01, .20, .09, 'black', .2, False)

def van():
    m = Model('car_van'); hw = 1.0; R = .37
    boxcab(m, hw, 1.75, 2.12, .62, nose=.70, fy=1.95, R=R, zb=1.20)
    prof = [(.45, 2.16), (-2.75, 2.16), (-2.75, .42), (-1.75-R-.08, .42)]+arc(-1.75, R, R+.08, 175, 5, 12)+[(.45, .42)]
    m.prism(prof, hw*2, (0, 0, 0), 'paint', 'x', .05, seg=2)
    m.pair(lambda s: (m.box((.012, 1.2, .02), (hw+.003, -.4, 1.95), 'black'), m.box((.012, .012, 1.4), (hw+.003, .2, 1.25), 'black'), m.box((.012, .012, 1.4), (hw+.003, -1.0, 1.25), 'black'), m.box((.14, .05, .34), (hw-.09, -2.76, 1.25), 'tail', .02), m.box((.14, .05, .09), (hw-.09, -2.765, 1.0), 'reverse', .02), m.box((.6, .02, .42), (.42, -2.755, 1.70), 'glass', .02)))
    for s in (1, -1): m.text('DEFINITELY', .22, (s*(hw+.006), -1.3, 1.62), 'black', 'BarlowCondensed-Bold.ttf', .006, rot=(90, 0, 90*s)); m.text('A PLUMBER', .30, (s*(hw+.006), -1.3, 1.36), 'black', 'BarlowCondensed-Bold.ttf', .006, rot=(90, 0, 90*s))
    m.box((hw*1.9, .1, .16), (0, -2.8, .45), 'black', .02); license_plate(m, 0, -2.80, .75, 'PLMBR', True); mirror_big(m, hw, 1.6, 1.42, .30, 'gloss')
    fourwheels(m, 1.95, -1.75, .86, R, .24, 'steel'); anchors(m, 2.4, -2.75, hw, 1.5, .42); m.anchor('top', (0, -.8, 2.2)); return m

def chassis_box(m, hw, y0, y1, z0, z1, material, bevel=.03): return m.box((hw*2, y1-y0, z1-z0), (0, (y0+y1)/2, (z0+z1)/2), material, bevel, seg=2)

def boxtruck():
    m = Model('car_boxtruck'); R = .45; hw = 1.02; fy, ry = 2.75, -1.75
    boxcab(m, hw, 2.55, 2.30, .55, nose=.78, fy=fy, R=R, z0=.60, zb=1.36)
    frame_rails(m, -3.4, 3.0, .72, .42, .22); axle(m, ry, R, .9)
    chassis_box(m, 1.20, -3.45, 1.02, 1.02, 3.35, 'paint'); chassis_box(m, 1.02, .9, 2.0, 2.42, 3.32, 'paint', .10)
    m.pair(lambda s: (m.box((.05, 4.5, .06), (1.19, -1.2, 3.34), 'aluflat', .01), m.box((.05, 4.5, .08), (1.19, -1.2, 1.03), 'aluflat', .01), m.box((.06, .06, 2.3), (1.18, 1.0, 2.18), 'aluflat', .01), m.box((.015, 3.6, .55), (1.203, -1.2, 1.55), 'blue'), m.box((.017, 3.6, .08), (1.204, -1.2, 1.90), 'white')))
    for s in (1, -1): m.text('PENSIVE', .74, (s*1.207, -1.2, 2.62), 'black', 'BarlowCondensed-Bold.ttf', .01, rot=(90, 0, 90*s), sx=1.15); m.text('Truck Rental', .30, (s*1.207, -1.2, 2.16), 'black', 'BarlowCondensed-Bold.ttf', .01, rot=(90, 0, 90*s)); m.text("think about it.", .26, (s*1.212, -1.2, 1.53), 'white', 'Lobster-Regular.ttf', .01, rot=(90, 0, 90*s))
    m.box((2.2, .04, 2.1), (0, -3.46, 2.15), 'aluflat', .01); [m.box((2.2, .02, .02), (0, -3.485, 1.35+i*.35), 'black') for i in range(6)]
    m.box((2.3, .2, .12), (0, -3.5, .72), 'black', .02); rear_lights(m, 1.18, -3.52, .92, strobes=False); license_plate(m, 0, -3.62, .72, 'HMMMM', True); mudflap(m, 1.15, -2.4, .5, .5, .4); mirror_big(m, hw, 2.4, 1.68, .40, 'gloss')
    m.anchor('exhaust_R', (.9, -2, .5))
    for n, y, s, d in (('wheel_FL', fy, -1, 0), ('wheel_FR', fy, 1, 0), ('wheel_RL', ry, -1, 1), ('wheel_RR', ry, 1, 1)): wheel(m, n, (s*(.88 if not d else .99), y, R), R, .24, 'steel', s, bool(d))
    anchors(m, 3.3, -3.4, 1.2, 2.0, .6); m.anchor('top', (0, -1.2, 3.4)); return m

def foodtruck():
    m = Model('car_foodtruck'); R = .42; fy, ry = 2.3, -1.9; hw = 1.12
    prof = [(2.9, 1.25), (2.55, 2.55), (2.2, 2.75), (-3.3, 2.75), (-3.3, .5), (ry-R-.09, .5)]+arc(ry, R, R+.09, 170, 10, 12)+[(fy-R-.09, .5)]+arc(fy, R, R+.09, 170, 10, 12)+[(2.9, .5)]
    m.prism(prof, hw*2, (0, 0, 0), 'paint', 'x', .06, seg=2)
    m.hexa([(-.95, 2.88, 1.32), (.95, 2.88, 1.32), (.95, 2.915, 1.32), (-.95, 2.915, 1.32), (-.95, 2.58, 2.42), (.95, 2.58, 2.42), (.95, 2.615, 2.42), (-.95, 2.615, 2.42)], 'glass', .01)
    m.pair(lambda s: (m.box((.02, .8, .7), (hw+.002, 2.0, 1.75), 'glass', .01), m.cyl(.12, .05, (.8, 2.92, .95), 'head', 'y', 16, .01), m.cyl(.05, .05, (.8, 2.92, 1.15), 'blinkR' if s > 0 else 'blinkL', 'y', 12), m.box((.012, 6.0, .12), (hw+.004, -.2, .95), 'paint2')))
    # serving window on the right
    m.box((.04, 2.3, .95), (hw+.01, -.6, 1.85), 'black', .01); m.box((.35, 2.4, .05), (hw+.18, -.6, 1.36), 'steel', .01)
    for i in range(8): m.box((.95, .30, .03), (hw+.44, -1.65+i*.30, 2.42), 'red' if i % 2 else 'white', .005, rot=(0, 18, 0))
    m.text("BRISKET", .42, (hw+.012, -2.35, 1.55), 'paint2', 'LilitaOne-Regular.ttf', .012, rot=(90, 0, 90), sx=.8); m.text("CASE", .42, (hw+.012, -2.35, 1.20), 'paint2', 'LilitaOne-Regular.ttf', .012, rot=(90, 0, 90))
    m.text("BRISKET CASE", .62, (-hw-.012, -.6, 1.85), 'paint2', 'LilitaOne-Regular.ttf', .012, rot=(90, 0, -90)); m.text("smoked by a guy named Smokey", .20, (-hw-.012, -.6, 1.38), 'paint2', 'PermanentMarker-Regular.ttf', .008, rot=(90, 0, -90))
    # giant brisket on roof + smoker stack
    m.blob(.55, (0, -.4, 3.08), 'leather', (1.0, 1.7, .5), 3, .05, 3); m.blob(.5, (0, -.4, 3.18), 'mouth', (.95, 1.62, .42), 3, .06, 8)
    m.cyl(.09, .9, (-.6, -2.8, 3.1), 'black', seg=12); m.cyl(.14, .05, (-.6, -2.8, 3.58), 'black', seg=12); m.anchor('exhaust_R', (-.6, -2.8, 3.7))
    bumper(m, 2.95, .52, hw, .2, .09, 'chrome', .2, False); rear_lights(m, hw, -3.31, .95, strobes=False); license_plate(m, 0, -3.32, .7, 'BBQ 4 U', True)
    fourwheels(m, fy, ry, .97, R, .25, 'steel'); anchors(m, 2.9, -3.3, hw, 1.9, .5); m.anchor('top', (0, 1.2, 2.8)); return m

def icecream():
    m = Model('car_icecream'); R = .38; fy, ry = 1.9, -1.7; hw = 1.02
    prof = [(2.6, 1.15), (2.15, 1.25), (1.75, 2.35), (1.5, 2.5), (-2.7, 2.5), (-2.7, .42), (ry-R-.09, .42)]+arc(ry, R, R+.09, 170, 10, 12)+[(fy-R-.09, .42)]+arc(fy, R, R+.09, 170, 10, 12)+[(2.6, .42)]
    m.prism(prof, hw*2, (0, 0, 0), 'white', 'x', .06, seg=2)
    m.hexa([(-.88, 2.13, 1.32), (.88, 2.13, 1.32), (.88, 2.17, 1.32), (-.88, 2.17, 1.32), (-.88, 1.80, 2.22), (.88, 1.80, 2.22), (.88, 1.84, 2.22), (-.88, 1.84, 2.22)], 'glass', .01)
    m.pair(lambda s: (m.box((.02, .75, .65), (hw+.002, 1.35, 1.7), 'glass', .01), m.cyl(.11, .05, (.75, 2.61, .85), 'head', 'y', 16, .01), m.cyl(.05, .05, (.75, 2.61, 1.05), 'blinkR' if s > 0 else 'blinkL', 'y', 12), m.box((.012, 5, .30), (hw+.004, -.1, .80), 'neonpink'), m.box((.03, 1.5, .8), (hw+.004, -.9, 1.7), 'black', .01)))
    for s in (1, -1): m.text('MISTER MELTY', .34, (s*(hw+.012), -.8, 1.12), 'red', 'LilitaOne-Regular.ttf', .01, rot=(90, 0, 90*s))
    m.cyl(.02, .75, (0, -.9, 2.85), 'woodpale', seg=16, r2=.36); [m.sphere(.38-.09*i, (0, -.9, 3.25+i*.26), c, (1, 1, .8), 16, 10) for i, c in enumerate(('cream', 'neonpink', 'leather'))]; m.sphere(.08, (0, -.9, 4.02), 'red')
    rear_lights(m, hw, -2.71, .9, strobes=False); bumper(m, 2.65, .46, hw, .18, .08, 'chrome', .2, False); license_plate(m, 0, -2.72, .65, 'SPRNKL', True)
    fourwheels(m, fy, ry, .88, R, .23, 'steel'); anchors(m, 2.6, -2.7, hw, 1.7, .45); m.anchor('top', (0, .6, 2.55)); return m

def bus():
    m = Model('car_bus'); R = .50; fy, ry = 4.3, -2.6; hw = 1.22
    prof = [(3.4, 3.05), (-5.4, 3.05), (-5.5, 2.9), (-5.5, .62), (ry-R-.10, .62)]+arc(ry, R, R+.10, 172, 8, 12)+[(3.4, .62)]
    m.prism(prof, hw*2, (0, 0, 0), 'yellow', 'x', .08, seg=2)
    m.box((2.2, 1.45, .75), (0, 4.25, 1.38), 'yellow', .12, seg=2); m.pair(lambda s: (fender(m, fy, R, R+.09, R+.17, .98, .5, 'black', 0, 180, .02), headlight(m, .85, 5.0, 1.35, .28, .24, 'black'), m.box((.10, .05, .10), (.85, 5.0, 1.62), 'blinkR' if s > 0 else 'blinkL', .02)))
    grille(m, 5.0, .95, 1.62, .55, 5, vertical=False); bumper(m, 5.08, .66, 1.18, .28, .12, 'black', .25)
    m.hexa([(-1.05, 3.38, 1.82), (1.05, 3.38, 1.82), (1.05, 3.43, 1.82), (-1.05, 3.43, 1.82), (-1.02, 3.38, 2.75), (1.02, 3.38, 2.75), (1.02, 3.43, 2.75), (-1.02, 3.43, 2.75)], 'glass', .01)
    def f(s):
        for i in range(9): m.box((.02, .74, .62), (hw+.004, 2.7-i*.92, 2.28), 'glass', .02)
        for z in (1.05, 1.42, 1.80): m.box((.02, 8.8, .05), (hw+.006, -1.0, z), 'black')
        for z, a in ((2.92, 'strobeR'),): m.cyl(.09, .04, (.85, 3.44, z), a, 'y', 14); m.cyl(.09, .04, (.85, -5.52, z), a, 'y', 14)
    m.pair(f)
    for s in (1, -1): m.text('TULSA AREA SCHOOL-ISH BUS', .24, (s*(hw+.012), -1.0, 1.61), 'black', 'BarlowCondensed-Bold.ttf', .01, rot=(90, 0, 90*s))
    m.text('SCHOOL-ISH', .22, (0, 3.44, 2.92), 'black', 'BarlowCondensed-Bold.ttf', .01); m.text('SCHOOL-ISH', .22, (0, -5.52, 2.92), 'black', 'BarlowCondensed-Bold.ttf', .01, rot=(90, 0, 0))
    m.box((.9, .02, 1.7), (0, -5.51, 1.75), 'glass', .02); rear_lights(m, 1.18, -5.51, 1.3, strobes=False); m.box((2.4, .14, .26), (0, -5.55, .72), 'black', .02); license_plate(m, 0, -5.63, .72, 'SIT DWN', True)
    # stop sign arm
    m.cyl(.24, .02, (-hw-.03, 2.9, 1.65), 'red', 'x', 8, rot=(22.5, 0, 0)); m.text('STOP', .15, (-hw-.045, 2.9, 1.65), 'white', 'BarlowCondensed-Bold.ttf', .006, rot=(90, 0, -90)); mirror_big(m, 1.0, 3.7, 2.1, .36, 'gloss')
    for n, y, s, d in (('wheel_FL', fy, -1, 0), ('wheel_FR', fy, 1, 0), ('wheel_RL', ry, -1, 1), ('wheel_RR', ry, 1, 1)): wheel(m, n, (s*1.03, y, R), R, .27, 'steel', s, bool(d))
    anchors(m, 5.0, -5.5, hw, 2.0, .62); m.anchor('top', (0, -1, 3.1)); return m

def rv():
    m = Model('car_rv'); R = .44; fy, ry = 3.1, -2.3; hw = 1.2
    prof = [(4.1, 1.15), (3.75, 2.5), (3.35, 2.95), (-4.4, 2.95), (-4.4, .5), (ry-R-.1, .5)]+arc(ry, R, R+.1, 170, 10, 12)+[(fy-R-.1, .5)]+arc(fy, R, R+.1, 170, 10, 12)+[(4.1, .5)]
    m.prism(prof, hw*2, (0, 0, 0), 'cream', 'x', .08, seg=2)
    m.hexa([(-1.05, 4.08, 1.25), (1.05, 4.08, 1.25), (1.05, 4.12, 1.25), (-1.05, 4.12, 1.25), (-1.05, 3.76, 2.42), (1.05, 3.76, 2.42), (1.05, 3.80, 2.42), (-1.05, 3.80, 2.42)], 'glass', .01)
    def f(s):
        m.box((.02, 7.8, .16), (hw+.004, -.3, 1.10), 'paint'); m.box((.02, 7.8, .08), (hw+.004, -.3, .92), 'paint2'); m.hexa([(hw, -4.3, 1.2), (hw+.012, -4.3, 1.2), (hw+.012, -1.5, 1.2), (hw, -1.5, 1.2), (hw, -4.3, 2.5), (hw+.012, -4.3, 2.5), (hw+.012, -3.6, 1.7), (hw, -3.6, 1.7)], 'paint')
        for y, w in ((3.1, .8), (1.4, 1.1), (-.6, 1.0), (-2.9, .9)): m.box((.03, w, .55), (hw+.004, y, 2.0), 'glass', .02)
        m.cyl(.11, .05, (.95, 4.11, .92), 'head', 'y', 16, .01); m.box((.12, .05, .08), (.68, 4.11, .92), 'blinkR' if s > 0 else 'blinkL', .01)
    m.pair(f)
    m.box((.02, .75, 1.75), (hw+.008, .35, 1.45), 'white', .01); m.box((.03, 3.2, .16), (hw+.08, -2.3, 2.78), 'paint', .04)
    m.box((.8, .8, .28), (0, -1.0, 3.08), 'white', .06, seg=2); m.box((.6, .6, .2), (0, 1.5, 3.05), 'white', .05); m.cyl(.32, .06, (.4, -3, 3.15), 'white', seg=20, rot=(35, 0, 0)); m.tube([(.4, -3, 2.95), (.4, -3, 3.15)], .03, 'steel')
    m.text('THE MIDLIFE', .30, (-hw-.012, -2.2, 1.55), 'paint', 'Lobster-Regular.ttf', .01, rot=(90, 0, -90)); m.text('cruiser', .22, (-hw-.012, -2.2, 1.28), 'paint', 'Lobster-Regular.ttf', .01, rot=(90, 0, -90))
    m.lathe([(.18, -.09), (.34, -.11), (.38, 0), (.34, .11), (.18, .09)], 'rubber', (0, -4.52, 1.5), 'y', 20); m.box((2.2, .06, .2), (0, -4.42, .7), 'black', .02); rear_lights(m, hw, -4.41, 1.1, strobes=False); license_plate(m, .6, -4.45, .75, 'RETIRED', True); bumper(m, 4.15, .55, hw, .2, .09, 'chrome', .2, False)
    m.box((.35, .03, .8), (-.6, -4.42, 1.9), 'steel', .01)
    for n, y, s, d in (('wheel_FL', fy, -1, 0), ('wheel_FR', fy, 1, 0), ('wheel_RL', ry, -1, 1), ('wheel_RR', ry, 1, 1)): wheel(m, n, (s*1.02, y, R), R, .25, 'steel', s, bool(d))
    anchors(m, 4.0, -4.4, hw, 1.9, .55); m.anchor('top', (0, 0, 3.0)); return m

def semi():
    from trucks import front_heavy
    m = Model('car_semi'); R = .53
    fy = front_heavy(m, 0, False, .95, False, 'paint2', plate='BIG RIG', bar=False); ry1, ry2 = -1.15, -2.5
    frame_rails(m, -3.2, 4.4, .98); [axle(m, y, R, .95) for y in (fy, ry1, ry2)]
    m.pair(lambda s: [fender(m, y, R, R+.09, R+.13, .98, .60, 'black', 20, 160, .01) for y in (ry1, ry2)])
    m.cyl(.46, .10, (0, -1.8, 1.16), 'black', seg=18, bevel=.02); m.box((2.2, .1, .22), (0, -3.2, .95), 'black', .02); rear_lights(m, 1.15, -3.25, 1.0, strobes=False); m.anchor('fifth', (0, -1.8, 1.2))
    for n, y, s, d in (('wheel_FL', fy, -1, 0), ('wheel_FR', fy, 1, 0), ('wheel_RL', ry1, -1, 1), ('wheel_RR', ry1, 1, 1), ('wheel_RL2', ry2, -1, 1), ('wheel_RR2', ry2, 1, 1)): wheel(m, n, (s*(1.04 if not d else 1.06), y, R), R, .30, 'steel', s, bool(d))
    anchors(m, 5.3, -3.2, 1.1, 2.3, .65); m.anchor('top', (0, 1.5, 2.95)); return m

def trailer_base(name, paint='paint'):
    m = Model(name); R = .53
    frame_rails(m, -6.4, 6.0, 1.05, .5, .2)
    for y in (-4.6, -5.9): axle(m, y, R, .95)
    m.pair(lambda s: (m.box((.12, .12, .95), (.8, 3.2, .62), 'steel', .01), m.box((.3, .3, .05), (.8, 3.2, .14), 'steel', .01)))
    rear_lights(m, 1.25, -6.75, .98, strobes=False); mudflap(m, 1.25, -6.6, .6, .6, .6); m.box((2.4, .08, .12), (0, -6.75, .55), 'white', .01)
    m.anchor('kingpin', (0, 5.6, 1.20)); return m
def trailer_wheels(m):
    for i, y in enumerate((-4.6, -5.9)):
        for s, n in ((-1, 'L'), (1, 'R')): wheel(m, f'wheel_{n}{i}', (s*1.06, y, .53), .53, .30, 'steel', s, True)
    anchors(m, 6.4, -6.7, 1.28, 2.6, 1.0); m.anchor('top', (0, 0, 3.9))

def boxtrailer():
    m = trailer_base('car_boxtrailer'); chassis_box(m, 1.28, -6.8, 6.8, 1.18, 3.95, 'white', .04)
    m.pair(lambda s: ([m.box((.02, .05, 2.6), (1.285, -6.4+i*1.16, 2.56), 'aluflat') for i in range(12)], m.box((.05, 13.6, .12), (1.27, 0, 1.2), 'aluflat', .01), m.box((.02, 13.4, .06), (1.297, 0, 1.33), 'red')))
    for s in (1, -1): m.text('SOONER OR LATER', .95, (s*1.30, 0, 2.95), 'red', 'BarlowCondensed-Bold.ttf', .01, rot=(90, 0, 90*s)); m.text('FREIGHT  -  probably later', .5, (s*1.30, 0, 2.1), 'blue', 'BarlowCondensed-Bold.ttf', .01, rot=(90, 0, 90*s))
    m.box((2.4, .03, 2.6), (0, -6.81, 2.56), 'aluflat', .01); m.box((.03, .04, 2.6), (0, -6.83, 2.56), 'black'); [m.tube([(x, -6.86, 1.3), (x, -6.86, 3.8)], .02, 'steel') for x in (-.35, .35)]
    trailer_wheels(m); return m
def tanker():
    m = trailer_base('car_tanker'); m.lathe([(0, -6.7), (.8, -6.62), (1.12, -6.35), (1.18, -6.1), (1.18, 6.1), (1.12, 6.35), (.8, 6.62), (0, 6.7)], 'chrome', (0, 0, 2.3), 'y', 32)
    for y in (-5, -2.5, 0, 2.5, 5): m.cyl(1.195, .07, (0, y, 2.3), 'steel', 'y', 32)
    m.pair(lambda s: (m.box((.12, 13, .12), (.6, 0, 1.22), 'black', .01), m.tube([(.25, -4, 3.52), (.25, 4, 3.52)], .02, 'steel'))); m.box((.5, 8, .03), (0, 0, 3.49), 'alu'); [m.cyl(.28, .14, (0, y, 3.54), 'steel', seg=18, bevel=.02) for y in (-2, 2)]
    for s in (1, -1): m.text('OCEAN SPLAT', .72, (s*1.20, 0, 2.42), 'red', 'LilitaOne-Regular.ttf', .012, rot=(90, 0, 90*s)); m.text('liquid cranberries', .34, (s*1.17, 0, 1.92), 'red', 'Lobster-Regular.ttf', .012, rot=(90, 0, 90*s))
    trailer_wheels(m); return m
def cattle():
    m = trailer_base('car_cattle'); chassis_box(m, 1.25, -6.7, 6.7, 1.18, 1.5, 'aluflat'); chassis_box(m, 1.25, -6.7, 6.7, 3.6, 3.75, 'aluflat')
    m.box((2.2, 13, 2), (0, 0, 2.5), 'black')
    m.pair(lambda s: ([m.box((.06, 13.4, .22), (1.24, 0, 1.68+i*.36), 'aluflat', .01) for i in range(6)], [m.box((.08, .10, 2.3), (1.24, -6.6+i*1.65, 2.5), 'aluflat', .01) for i in range(9)]))
    for s in (1, -1): m.text('MOO-VERS & SHAKERS', .5, (s*1.285, 0, 1.36), 'red', 'BarlowCondensed-Bold.ttf', .01, rot=(90, 0, 90*s))
    for i, y in enumerate((-5, -2.6, .3, 2.2, 4.9)):
        s = 1 if i % 2 else -1
        m.blob(.24, (s*1.3, y, 2.42), 'white' if i % 2 else 'leather', (1.2, .8, .9), 2); m.blob(.14, (s*1.55, y, 2.34), 'skin', (1, .9, .8), 2); [m.sphere(.035, (s*1.48, y+q, 2.52), 'pupil') for q in (-.12, .12)]; [m.box((.05, .16, .08), (s*1.25, y+q, 2.55), 'leather', .02) for q in (-.24, .24)]
    m.box((2.4, .05, 2.4), (0, -6.72, 2.5), 'aluflat', .01); trailer_wheels(m); return m

def motorcycle():
    m = Model('car_motorcycle'); R = .33; fy, ry = .85, -.72
    m.tube([(0, .72, .95), (0, .35, .85), (0, -.35, .62), (0, -.72, .35)], .035, 'black'); m.tube([(0, .55, .80), (0, .30, .35), (0, -.3, .33), (0, -.72, .34)], .03, 'black')
    m.blob(.2, (0, .18, .92), 'paint', (.75, 1.7, .7), 3); m.box((.26, .55, .10), (0, -.32, .82), 'leather', .04, seg=2); m.box((.22, .3, .08), (0, -.68, .92), 'leather', .03, seg=2)
    m.box((.24, .3, .28), (0, .08, .45), 'steel', .04, seg=2); m.pair(lambda s: (m.cyl(.09, .26, (.08, .16, .64), 'chrome', rot=(18, 0, 0), seg=12), m.tube([(.10, .20, .50), (.17, .28, .28), (.17, -.9, .30)], .035, 'chrome', 10), m.tube([(.09, .62, 1.0), (.09, fy, R)], .025, 'chrome'), m.tube([(0, .60, 1.05), (.18, .60, 1.28), (.36, .42, 1.30)], .015, 'chrome'), m.box((.12, .03, .10), (.30, .55, 1.42), 'chrome', .02), m.box((.16, .4, .28), (.22, -.72, .62), 'leather', .05, seg=2)))
    m.cyl(.10, .10, (0, .80, 1.0), 'head', 'y', 16, .02); m.box((.12, .05, .06), (0, -1.0, .80), 'tail', .01); fender(m, fy, R, R+.03, R+.055, 0, .14, 'paint', 30, 160, .008); fender(m, ry, R, R+.03, R+.055, 0, .16, 'paint', 20, 170, .008)
    m.lathe([(.035, 0), (.05, .05), (.015, .11), (.02, .15), (0, .16)], 'yellow', (0, .48, 1.15), seg=8)
    wheel(m, 'wheel_F', (0, fy, R), R, .12, 'alloy10', 1); wheel(m, 'wheel_R', (0, ry, R), R, .16, 'alloy10', 1); anchors(m, 1.0, -1.0, .35, .9, .35); return m

def golfcart():
    m = Model('car_golfcart'); R = .23; fy, ry = .85, -.75; hw = .60
    m.box((1.1, 2.2, .10), (0, 0, .36), 'black', .02); m.hexa([(-.55, .55, .36), (.55, .55, .36), (.50, 1.2, .36), (-.50, 1.2, .36), (-.52, .55, .92), (.52, .55, .92), (.42, 1.02, .72), (-.42, 1.02, .72)], 'paint', .06, 3); m.box((1.12, .75, .42), (0, -.55, .55), 'paint', .06, seg=2)
    m.box((1.0, .5, .14), (0, -.32, .82), 'cream', .05, seg=2); m.box((1.0, .12, .45), (0, -.62, 1.08), 'cream', .05, rot=(-8, 0, 0), seg=2)
    m.pair(lambda s: (m.tube([(.50, .62, .9), (.48, .42, 1.88)], .02, 'black'), m.tube([(.50, -.85, .6), (.48, -.80, 1.88)], .02, 'black'), m.cyl(.07, .04, (.32, 1.16, .60), 'head', 'y', 12), m.box((.10, .03, .06), (.42, -.93, .62), 'tail', .01), m.cyl(.13, .75, (.2, -.98, 1.0), 'plaid' if s > 0 else 'blue', seg=12, rot=(8, 0, 0)), [m.tube([(.14+.05*i, -1.0, 1.3), (.13+.05*i, -1.05, 1.62)], .008, 'steel', 5) for i in range(3)]))
    m.box((1.12, 1.45, .06), (0, -.2, 1.92), 'white', .03, seg=2); m.tube([(-.25, .6, .92), (-.25, .35, 1.05)], .015, 'black'); fourwheels(m, fy, ry, .50, R, .18, 'steel'); anchors(m, 1.1, -1.0, hw, 1.0, .33); m.anchor('seat', (-.25, -.30, .89)); m.anchor('seat_R', (.25, -.30, .89)); return m

def boat():
    m = Model('car_boat'); R = .32; ys = [-2.6, -1.5, 0, 1.2, 2.2, 2.8, 3.1]; secs = []
    for y in ys:
        q = max(0, (y-.2)/2.9); w = 1.02*(1-q**2.4); d = .62*(1-q**2)
        zt = 1.42+.28*q; secs.append([(0, y, zt-.35-d), (w*.55, y, zt-.35-d*.62), (max(w*.92, .01), y, zt-.30), (max(w, .015), y, zt), (0, y, zt+.02), (-max(w, .015), y, zt), (-max(w*.92, .01), y, zt-.30), (-w*.55, y, zt-.35-d*.62)])
    m.loft(secs, 'paint', smooth=30); m.box((1.5, 2.9, .06), (0, -1.0, 1.44), 'cream', .01); m.hexa([(-.8, .4, 1.44), (.8, .4, 1.44), (.6, .8, 1.44), (-.6, .8, 1.44), (-.7, .2, 1.95), (.7, .2, 1.95), (.55, .35, 1.95), (-.55, .35, 1.95)], 'glass', .02)
    m.pair(lambda s: (m.box((.5, .5, .4), (.45, -.4, 1.62), 'white', .06, seg=2), m.box((.05, 5, .10), (.40, .1, .58), 'steel', .01), fender(m, -.6, R, R+.05, R+.08, 1.12, .24, 'black', 0, 180, .01), m.tube([(.9, -2.4, 1.45), (.9, .3, 1.55)], .015, 'chrome')))
    m.box((1.7, .5, .3), (0, -2.1, 1.6), 'white', .06, seg=2); m.box((.42, .5, .6), (0, -2.85, 1.6), 'gloss', .10, seg=3); m.box((.14, .2, .9), (0, -2.85, .95), 'steel', .03); m.text('SHIP HAPPENS', .24, (0, -2.615, 1.22), 'white', 'LilitaOne-Regular.ttf', .01, rot=(90, 0, 0), sx=.8)
    for s in (1, -1): m.text('REEL TROUBLE', .24, (s*1.0, -.9, 1.28), 'white', 'LilitaOne-Regular.ttf', .02, rot=(90, 0, 90*s))
    m.tube([(0, 2.4, .58), (0, 4.2, .55)], .05, 'steel'); m.pair(lambda s: m.tube([(.4, 2.5, .58), (0, 3.6, .56)], .04, 'steel')); m.box((2.0, .1, .1), (0, -.6, .48), 'steel', .01); m.pair(lambda s: m.box((.1, .05, .12), (.95, -2.4, .60), 'tail', .01)); m.box((1.9, .06, .1), (0, -2.38, .58), 'steel', .01)
    wheel(m, 'wheel_L', (-1.12, -.6, R), R, .18, 'steel', -1); wheel(m, 'wheel_R', (1.12, -.6, R), R, .18, 'steel', 1); anchors(m, 4.1, -2.5, 1.05, 1.3, .55); m.anchor('top', (0, 0, 2)); return m

def farmtractor():
    m = Model('car_tractor'); RR, RF = .80, .42
    m.box((.62, 1.9, .62), (0, .85, 1.12), 'paint', .10, seg=3); m.box((.56, .06, .5), (0, 1.81, 1.10), 'black', .02); m.box((.5, 1.2, .4), (0, -.4, .85), 'black', .04); m.pair(lambda s: (m.cyl(.08, .05, (.18, 1.83, 1.25), 'head', 'y', 12), fender(m, -.75, RR, RR+.05, RR+.10, .72, .42, 'paint', 30, 170, .02), m.box((.03, 1.4, .12), (.32, .9, 1.2), 'yellow')))
    m.box((.5, .46, .12), (0, -.62, 1.28), 'yellow', .04, seg=2); m.box((.5, .10, .4), (0, -.86, 1.48), 'yellow', .04, seg=2); m.cyl(.05, .9, (.18, 1.1, 1.85), 'black', seg=10); m.anchor('exhaust_R', (.18, 1.1, 2.3)); m.tube([(0, .1, 1.4), (0, -.2, 1.62)], .02, 'black'); m.lathe([(.18, -.01), (.2, 0), (.18, .01)], 'black', (0, -.22, 1.63), seg=16, rot=(-30, 0, 0))
    m.box((1.3, .1, .1), (0, 1.35, RF), 'black'); m.box((1.4, .16, .16), (0, -.75, RR), 'black')
    for s, n in ((-1, 'L'), (1, 'R')): wheel(m, 'wheel_F'+n, (s*.62, 1.35, RF), RF, .20, 'steel', s); wheel(m, 'wheel_R'+n, (s*.74, -.75, RR), RR, .40, 'steel', s)
    anchors(m, 1.8, -1.2, .7, 1.4, .6); m.anchor('top', (0, -.6, 1.7)); return m

def monster():
    m = Model('car_monster'); R = .82; fy, ry = 1.65, -1.55; z = 1.05; m.xf = Matrix.Translation((0, 0, z)); hw = .98
    cab(m, hw, .84, .95, .45, -.62, .5, 1.17, 1.80, 'paint', open_=False)
    from trucks2 import pickup_front
    pickup_front(m, hw, .93, 2.45, 1.18, fy, .42, 'paint', 'modern', hood='paint2'); m.pair(lambda s: (headlight(m, .78, 2.46, .95, .28, .2, 'chrome'), m.box((.09, 1.75, .62), (.93, -1.55, .85), 'paint', .03), m.box((.08, .05, .2), (.9, -2.44, .9), 'tail', .01)))
    m.box((1.8, .08, .6), (0, -2.42, .85), 'paint', .02); m.box((1.8, 1.8, .06), (0, -1.55, .66), 'black'); m.box((.5, .5, .5), (0, 1.6, 1.45), 'chrome', .05); m.pair(lambda s: m.tube([(.8, -.75, 1.1), (.75, -.8, 2.0), (0, -.8, 2.0)], .04, 'chrome'))
    for i in range(4): m.cyl(.09, .10, (-.55+i*.37, -.72, 2.05), 'head', 'y', 12)
    for s in (1, -1): m.text('TAX EVADER', .30, (s*(hw+.012), -1.55, .85), 'paint2', 'LilitaOne-Regular.ttf', .01, rot=(90, 0, 90*s))
    m.xf = Matrix.Identity(4); frame_rails(m, -2.2, 2.3, 1.38, .4, .2, 'chrome'); [axle(m, y, R, .9) for y in (fy, ry)]; m.pair(lambda s: [m.cyl(.06, .75, (.5, y, 1.15), 'yellow', rot=(0, 18, 0)) for y in (fy, ry)])
    fourwheels(m, fy, ry, 1.08, R, .62, 'alloy6'); anchors(m, 2.4, -2.4, 1.1, 2.0, 1.0); m.anchor('top', (0, 0, 2.95)); return m

def wiener():
    m = Model('car_wiener'); R = .38; fy, ry = 1.9, -1.7
    m.lathe([(0, -3.4), (.55, -3.3), (.86, -2.8), (.92, -1.5), (.92, 1.5), (.86, 2.8), (.55, 3.3), (0, 3.4)], 'woodpale', (0, 0, 1.0), 'y', 28); 
    m.lathe([(0, -3.95), (.30, -3.88), (.46, -3.6), (.48, -2), (.48, 2), (.46, 3.6), (.30, 3.88), (0, 3.95)], 'orange', (0, 0, 1.72), 'y', 28)
    m.tube([(.22*math.sin(i*1.05), -3.3+i*.33, 2.20) for i in range(21)], .06, 'yellow', 8); m.box((1.5, 5.4, .5), (0, 0, .58), 'woodpale', .12, seg=2)
    m.hexa([(-.6, 1.6, 1.5), (.6, 1.6, 1.5), (.5, 2.5, 1.35), (-.5, 2.5, 1.35), (-.5, 1.65, 2.2), (.5, 1.65, 2.2), (.42, 1.95, 2.2), (-.42, 1.95, 2.2)], 'glass', .08, 3)
    m.pair(lambda s: (m.cyl(.10, .06, (.5, 3.18, 1.0), 'head', 'y', 14), m.box((.12, .06, .1), (.5, -3.2, 1.0), 'tail', .02), fender(m, fy, R, R+.05, R+.12, .86, .3, 'woodpale', 0, 180, .02), fender(m, ry, R, R+.05, R+.12, .86, .3, 'woodpale', 0, 180, .02)))
    for s in (1, -1): m.text('OSCAR MIRE', .42, (s*.925, 0, 1.02), 'red', 'LilitaOne-Regular.ttf', .05, rot=(90, 0, 90*s))
    fourwheels(m, fy, ry, .88, R, .24, 'steel'); anchors(m, 3.3, -3.3, .95, 1.3, .45); m.anchor('top', (0, 0, 2.3)); return m

def sleigh():
    m = Model('car_sleigh'); hw = .72
    side = [(-1.55, .55), (1.1, .55), (1.75, .75), (2.05, 1.15), (1.85, 1.30), (1.55, 1.12), (.7, .98), (-.2, 1.0), (-.9, 1.30), (-1.35, 1.72), (-1.75, 1.75), (-1.72, 1.1)]
    for s in (1, -1):
        m.prism(side, .09, (s*hw, 0, 0), 'paint', 'x', .03); m.prism([(y*.86-.02, .62+(z-.55)*.72) for y, z in side], .03, (s*(hw+.06), 0, 0), 'paint2', 'x', .01)
        m.tube([(s*(hw+.02), y, z+.04) for y, z in side[3:]], .035, 'gold', 8); m.tube([(s*(hw+.05), y, z) for y, z in ((-1.9, .16), (-1.7, .09), (1.6, .09), (2.1, .2), (2.42, .5), (2.42, .82), (2.2, .95), (2.05, .82))], .045, 'gold', 8)
        for y in (-1.1, 0, 1.1): m.tube([(s*(hw+.05), y, .1), (s*(hw-.02), y+.05, .6)], .035, 'gold', 8)
        m.sphere(.09, (s*hw, 2.02, 1.22), 'head')
    m.box((hw*2, 2.7, .08), (0, -.25, .60), 'paint', .02); m.hexa([(-hw, 1.05, .56), (hw, 1.05, .56), (hw, 1.1, .64), (-hw, 1.1, .64), (-hw, 1.98, 1.1), (hw, 1.98, 1.1), (hw, 1.95, 1.2), (-hw, 1.95, 1.2)], 'paint'); m.box((hw*1.9, .5, .16), (0, -.35, .95), 'leather', .06, seg=2); m.box((hw*1.9, .16, .6), (0, -.66, 1.22), 'leather', .06, seg=2, rot=(-10, 0, 0)); m.box((hw*2, .08, 1.1), (0, -1.68, 1.1), 'paint', .02)
    m.blob(.72, (0, -1.2, 1.55), 'plaid', (1, .75, 1.05), 3, .10, 4); m.tube([(0, -1.2, 2.1), (.05, -1.2, 2.35), (.18, -1.25, 2.42)], .16, 'plaid', 8, r1=.10); [m.box((.34, .34, .3), p, c, .02, rot=(0, 0, a)) for p, c, a in (((-.42, -.95, 1.98), 'green', 20), ((.45, -1.0, 1.9), 'blue', -15), ((.32, -1.45, 1.96), 'yellow', 35))]
    m.sphere(.05, (0, -1.72, 1.35), 'tail'); [m.box((.1, .04, .08), (s*.5, -1.73, 1.35), 'tail', .01) for s in (1, -1)]
    fourwheels(m, 1.15, -1.15, .55, .16, .10, 'steel'); anchors(m, 1.95, -1.70, .72, 1.2, .35); m.anchor('top', (0, 0, 2.4)); return m

ALL = {f.__name__: f for f in (sedan, police, hatch, minivan, suv, sports, limo, cadillac, pickup, van, boxtruck, foodtruck, icecream, bus, rv, semi, boxtrailer, tanker, cattle, motorcycle, golfcart, boat, farmtractor, monster, wiener, sleigh)}
COL = dict(sedan=(.08, .16, .35), police=(.03, .03, .035), hatch=(.5, .6, .1), minivan=(.62, .52, .38), suv=(.05, .13, .08), sports=(.7, .05, .02), limo=(.02, .02, .02), cadillac=(.75, .32, .42), pickup=(.30, .04, .04), van=(.8, .8, .8), boxtruck=(.85, .52, .03), foodtruck=(.10, .35, .32), rv=(.45, .15, .05), semi=(.05, .15, .4), boat=(.05, .2, .5), farmtractor=(.05, .3, .06), monster=(.2, .6, .05), motorcycle=(.6, .03, .03), golfcart=(.05, .3, .1))
if __name__ == '__main__':
    shot = '--shot' in sys.argv; names = [a for a in sys.argv[sys.argv.index('--')+1:] if not a.startswith('--')]
    for k, f in ALL.items():
        if names and k not in names: continue
        reset(); PREVIEW[:] = [COL.get(k, (.6, .6, .6)), (.9, .75, .1)]
        m = f(); m.join(); m.export('Cars')
        if shot:
            L = max(o.dimensions.y for o in m.out.values() if o.type == 'MESH'); studio(f'{os.environ["SHOTS"]}/car_{k}.png', (0, 0, .9 if L < 6 else 1.6), max(5, L*1.75), 40, 14, (640, 400))
