import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from truckparts import *

SIGN = ['Lobster-Regular.ttf', 'BarlowCondensed-Bold.ttf', 'BarlowCondensed-Bold.ttf']

def front_heavy(m, dy=0., open_=True, ext=.75, sign=True, visor='white', hood_long=0., stacks=True, plate='JOE 918', bar=True, tank=True):
    """Conventional heavy-duty front end: cab, sloping hood, chrome everything. Front axle lands at y = 3.95+dy+hood_long."""
    R = .53
    old = m.xf.copy(); m.xf = old @ Matrix.Translation((0, dy, 0))
    ch = 1.03; H = hood_long
    cab(m, ch, .93, 2.55, 2.12, 1.35, 1.10, 2.02, 2.86, ext=ext, open_=open_)
    secs = []
    for q in [0, .15, .35, .6, .8, .93, 1]:
        y = 2.52+q*(2.02+H)
        drop = .24 if H < .3 else .06
        w = .98-.30*q**1.3; zt = 2.02-drop*q**1.6-(.05 if q == 1 else 0); zb = 1.12
        if q == 1: w -= .03
        secs.append([(-w, y, zb), (-w, y, zt-.20), (-w+.05, y, zt-.08), (-w+.17, y, zt), (-w*.4, y, zt+.035), (0, y, zt+.045), (w*.4, y, zt+.035), (w-.17, y, zt), (w-.05, y, zt-.08), (w, y, zt-.20), (w, y, zb)])
    m.loft(secs, 'paint', smooth=50)
    fy = 3.95+H; n = 4.54+H; gt = 1.80 if H < .3 else 1.98
    m.tube([(0, 2.6, 2.07), (0, n-.24, gt+.06)], .012, 'chrome', 6)
    m.prism([(-.16, .05), (-.05, .02), (0, .0), (.05, .02), (.16, .05), (.17, .02), (.05, -.03), (0, -.04), (-.05, -.03), (-.17, .02)], .02, (0, n-.07, gt+.13), 'chrome', 'y')
    m.pair(lambda s: (m.box((.03, .42, .18), (.915, 3.05, 1.72), 'chrome', .02, rot=(0, 0, 5)), m.box((.035, .36, .12), (.918, 3.05, 1.72), 'gloss', .015, rot=(0, 0, 5))))
    m.pair(lambda s: (fender(m, fy, R+.02, R+.10, R+.24, .93, .56, 'paint', 12, 172, .05),
                      m.box((.50, .52+H, .34), (.92, 3.02+H/2-.02, .92), 'paint', .06, seg=2),
                      m.box((.46, .12, .30), (.90, n+.10, 1.0), 'paint', .05, seg=2)))
    grille(m, n+.08, .86, gt, .50, 3 if H < .3 else 9, slope=.10 if H < .3 else .02)
    m.box((.16, .02, .07), (0, n+.015, gt-.08), 'red', .02)
    bumper(m, n+.26, .58, 1.22, .40, .16, wrap=.34)
    m.box((1.5, .03, .05), (0, n+.38, .60), 'black', .01)
    def lamps(s):
        headlight(m, .80, n+.14, 1.24, .40, .20, yaw=-10)
        m.box((.10, .10, .18), (1.06, n+.06, 1.24), 'blinkR' if s > 0 else 'blinkL', .025, rot=(0, 0, -30))
        m.box((.15, .04, .10), (.78, n+.39, .60), 'head', .02)
        m.box((.14, .03, .05), (.34, n+.06, 1.66), 'strobeA' if s > 0 else 'strobeB', .01)
        m.box((.14, .03, .05), (.34, n+.105, 1.02), 'strobeB' if s > 0 else 'strobeA', .01)
    m.pair(lamps)
    license_plate(m, .0, n+.40, .56, plate)
    mirror_big(m, ch, 2.35, 2.42, .56)
    if stacks:
        yb = 1.35-ext-.10
        if ext > .5: yb = 1.02
        stack(m, 1.12, yb, 1.0, 3.25, .10); stack(m, -1.12, yb, 1.0, 3.25, .10)
    m.hexa([(-.96, 2.06, 2.84), (.96, 2.06, 2.84), (.90, 2.44, 2.74), (-.90, 2.44, 2.74), (-.93, 2.06, 2.90), (.93, 2.06, 2.90), (.88, 2.44, 2.79), (-.88, 2.44, 2.79)], visor, .015)
    for i in range(5): m.box((.13, .09, .07), (-.68+i*.34, 1.98, 2.955), 'marker', .025, seg=2)
    if bar:
        lightbar(m, 1.35, 2.93, 1.5, 10)
        beacon(m, (-.78, 1.82, 2.93)); beacon(m, (.78, 1.82, 2.93))
    m.pair(lambda s: m.lathe([(.02, 0), (.025, .35), (.07, .5)], 'chrome', (.35, 1.65, 3.0), 'y', 12))
    if tank: step_tank(m, 1.16, 1.95, .78, 1.15, .29)
    if sign:
        door_sign(m, ch, 1.92, 1.72, ["Joe's", 'TOWING', 'TULSA, OKLA.'], [.36, .15, .08], ['white', 'white', 'white'], SIGN)
        for s in (1, -1): m.text('918', .13, (s*(ch+.008), 2.33, 1.86), 'white', 'BarlowCondensed-Bold.ttf', .008, rot=(90, 0, 90*s))
    m.xf = old
    return fy+dy

def big_red():
    """Heavy wrecker. The dream truck."""
    m = Model('truck_heavy')
    R = .53; ry1, ry2 = -1.55, -2.95; hw = 1.24
    fy = front_heavy(m)
    frame_rails(m, -4.5, 4.4, .98)
    axle(m, fy, R, .95); axle(m, ry1, R, .95); axle(m, ry2, R, .95)
    locker_side(m, hw, -4.35, .78, .72, 1.98, [(ry1, R), (ry2, R)], R+.12, t=.62, ndoors=7)
    m.box((hw*2-1.1, 5.1, .10), (0, -1.78, 1.55), 'alu')
    m.box((hw*2, .10, 1.2), (0, .78, 1.40), 'paint', .02)
    m.box((hw*2-.04, .06, .5), (0, -4.35, 1.5), 'paint', .02)
    m.pair(lambda s: m.tube([(1.2, .7, 2.02), (1.2, -4.25, 2.02)], .025, 'chrome', 8))
    m.pair(lambda s: m.box((.12, .12, 1.0), (.95, .62, 2.4), 'black', .02))
    m.box((2.02, .12, .12), (0, .62, 2.88), 'black', .02); lightbar(m, .62, 2.94, 1.1, 6)
    m.pair(lambda s: m.box((.16, .12, .12), (.82, .54, 2.98), 'reverse', .02))
    rear_lights(m, hw, -4.38, 1.78); mudflap(m, hw, -3.72, .62, .60, .60)
    for s in (1, -1):
        m.text("Joe's Towing", .46, (s*(hw+.012), -.35, 1.42), 'white', 'Lobster-Regular.ttf', .01, rot=(90, 0, 90*s))
        m.text('HEAVY RECOVERY', .13, (s*(hw+.012), -2.25, 1.44), 'white', 'BarlowCondensed-Bold.ttf', .01, rot=(90, 0, 90*s))
    m.text('HOOKED ON TULSA', .15, (0, -4.39, 1.62), 'white', 'BarlowCondensed-Bold.ttf', .01, rot=(90, 0, 0))
    winch(m, (-.32, .15, 1.95), .22, .42); winch(m, (.32, .15, 1.95), .22, .42)
    m.pair(lambda s: m.box((.10, 1.1, .75), (.44, -.55, 1.95), 'black', .03))
    m.part('boom', (0, -.65, 2.18))
    def bm_(s):
        m.hexa([(.12, -4.35, 2.95), (.34, -4.35, 2.95), (.40, -.55, 2.0), (.12, -.55, 2.0), (.12, -4.35, 3.22), (.34, -4.35, 3.22), (.40, -.55, 2.42), (.12, -.55, 2.42)], 'black', .02)
        for x in (.13, .33): m.box((.05, .34, .34), (x, -4.42, 3.05), 'darksteel', .03)
        m.cyl(.15, .10, (.23, -4.50, 3.05), 'steel', 'x', 18, .02)
        m.tube([(.30, .1, 2.12), (.23, -4.45, 3.22), (.23, -4.655, 3.05)], .013, 'cable', 5)
        m.cyl(.06, 1.7, (.30, -1.75, 2.18), 'chrome', 'y', 12, rot=(-14, 0, 0))
        m.box((.05, .3, .05), (.23, -3.2, 3.02), 'strobeA' if s > 0 else 'strobeB', .01)
    m.pair(bm_)
    for y, z in ((-1.4, 2.4), (-2.6, 2.7), (-3.8, 2.98)): m.box((.5, .12, .14), (0, y, z), 'black', .02)
    m.anchor('winch_L', (-.23, -4.66, 3.0), 'boom'); m.anchor('winch_R', (.23, -4.66, 3.0), 'boom')
    m.cur = 'body'
    stinger(m, -4.2, .62, 1.35, .72, .12, True)
    for n, y, s, d in (('wheel_FL', fy, -1, 0), ('wheel_FR', fy, 1, 0), ('wheel_RL', ry1, -1, 1), ('wheel_RR', ry1, 1, 1), ('wheel_RL2', ry2, -1, 1), ('wheel_RR2', ry2, 1, 1)):
        wheel(m, n, (s*(1.04 if not d else 1.06), y, R), R, .30, 'truck', s, bool(d))
    return m

if __name__ == '__main__':
    shot = '--shot' in sys.argv
    names = [a for a in sys.argv[sys.argv.index('--')+1:] if not a.startswith('--')] if '--' in sys.argv else []
    import trucks2
    ALL = dict(heavy=big_red, **trucks2.ALL)
    for k, f in ALL.items():
        if names and k not in names: continue
        reset()
        PREVIEW[:] = getattr(trucks2, 'COL', {}).get(k, [(.55, .012, .015), (.9, .9, .9)])
        m = f(); m.join(); m.export('Trucks')
        if shot:
            d = os.environ.get('SHOTS', '/tmp')
            studio(f'{d}/{k}_a.png', (0, 0, 1.4), 16, 38, 10); studio(f'{d}/{k}_b.png', (0, 0, 1.4), 16, 215, 18)
