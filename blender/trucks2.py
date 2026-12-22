"""The rest of Joe's fleet, from shameful to glorious."""
from truckparts import *
SIGN = ['Lobster-Regular.ttf', 'BarlowCondensed-Bold.ttf', 'BarlowCondensed-Bold.ttf']

def pickup_front(m, hw, yf, yn, zh, fy, R, paint='paint', style='square', fmat=None, hood=None):
    """Light truck nose from firewall yf to nose yn, hood height zh."""
    fmat = fmat or paint; L = yn-yf; hood = hood or paint
    def side(s):
        prof = [(yf-.02, zh-.03), (yn-.02, zh-.07), (yn, zh-.12), (yn, .62), (fy+R+.09, .62)]+arc(fy, R, R+.09, 5, 175, 12)+[(yf-.02, .56)]
        f = fmat if s > 0 else paint
        m.prism(prof, .30, (hw-.15, 0, 0), f, 'x', .035, seg=2)
        fender(m, fy, R, R+.085, R+.13, hw+.005, .06, f, 5, 175, .015)
    m.pair(side)
    m.frustum(yf, yn-.03, zh-.12, hw-.06, yf, yn-.08, zh+.015, hw-.10, hood, .05, 2)
    m.frustum(yf, yn-.25, zh, hw*.55, yf, yn-.45, zh+.05, hw*.46, hood, .03, 2)
    m.box((hw*1.3, L-.2, .4), (0, (yf+yn)/2, .72), 'black')
    if style == 'square':
        m.box((hw*2-.08, .06, .42), (0, yn+.0, zh-.32), 'steel', .02)
        for i in range(4): m.box((hw*1.05, .03, .045), (0, yn+.03, zh-.18-i*.085), 'black', .005)
        for i in range(7): m.box((.02, .035, .32), (-hw*.5+i*hw/6, yn+.032, zh-.31), 'steel')
    else:
        grille(m, yn+.05, zh-.52, zh-.10, hw*.60, 3, vertical=False, slope=.03)
    m.anchor('exhaust_R', (hw-.1, -2.2, .38))

def regret():
    """1987-ish pickup with a homemade boom. Runs on prayer and WD-40."""
    m = Model('truck_regret'); hw = .98; R = .39; fy, ry = 1.95, -1.55
    frame_rails(m, -2.7, 2.6, .52, .38, .14); axle(m, fy, R, .8); axle(m, ry, R, .8)
    cab(m, hw, .84, 1.05, .52, -.52, .52, 1.17, 1.90, 'oldpaint', seat='plaid', roofpaint='oldpaint')
    pickup_front(m, hw, 1.03, 2.62, 1.17, fy, R, 'oldpaint', 'square', 'oldpaint2', 'primer')
    # one door from a different truck
    m.box((.02, 1.42, .50), (hw+.002, .24, .87), 'oldpaint2', .01); m.box((.035, .17, .035), (hw+.025, -.28, 1.02), 'chrome', .012)
    # headlights: one good, one taped
    for s in (-1, 1):
        m.box((.26, .05, .22), (s*.72, 2.635, .94), 'chrome', .02)
        m.cyl(.085, .05, (s*.72, 2.655, .94), 'head', 'y', 16, .01)
    m.box((.30, .012, .04), (.72, 2.69, .96), 'duct', rot=(0, 35, 0)); m.box((.30, .012, .04), (.72, 2.69, .93), 'duct', rot=(0, -28, 0))
    m.pair(lambda s: m.box((.05, .05, .14), (.90, 2.63, .94), 'blinkR' if s > 0 else 'blinkL', .01))
    bumper(m, 2.70, .56, hw+.02, .17, .07, 'rust', .22, False)
    m.box((.5, .02, .05), (-.55, 2.80, .60), 'duct', rot=(0, 8, 0))
    license_plate(m, 0, 2.785, .56, 'OOF 001')
    m.pair(lambda s: (m.box((.05, .10, .22), (hw+.16, .92, 1.30), 'chrome' if s < 0 else 'black', .02), m.tube([(hw, .92, 1.20), (hw+.16, .94, 1.26)], .012, 'black', 5)))
    # bed
    yb0, yb1 = -2.62, -.60
    def bed(s):
        prof = [(yb1, 1.13), (yb0, 1.13), (yb0, .56), (ry-R-.09, .56)]+arc(ry, R, R+.09, 175, 5, 12)+[(yb1, .56)]
        m.prism(prof, .09, (hw-.045, 0, 0), 'oldpaint' if s < 0 else 'rust', 'x', .02)
        fender(m, ry, R, R+.085, R+.13, hw+.005, .06, 'oldpaint', 5, 175, .015)
        m.box((.13, 1.98, .05), (hw-.05, -1.61, 1.15), 'black', .015)
        m.box((.05, .035, .24), (hw-.09, yb0-.01, .90), 'tail', .01); m.box((.05, .035, .08), (hw-.09, yb0-.01, .73), 'blinkR' if s > 0 else 'blinkL', .01)
        m.box((.06, .035, .07), (hw-.20, yb0-.01, .73), 'reverse', .01)
    m.pair(bed)
    m.box((hw*2-.1, 2.0, .05), (0, -1.61, .72), 'rust'); m.box((hw*2-.05, .06, .58), (0, yb1, .85), 'oldpaint', .02)
    bumper_y = yb0-.08
    m.box((hw*2-.1, .14, .16), (0, bumper_y, .55), 'rust', .02)
    m.text("JOE'S TOWING", .20, (0, yb0-.10, .99), 'white', 'PermanentMarker-Regular.ttf', .006, rot=(90, 4, 0)); m.box((1.55, .03, .24), (0, yb0-.07, .99), 'wood', .008, rot=(0, -4, 0))
    # treasures: spare tyre, cooler, lawn chair, toolbox
    m.lathe([(.22, -.10), (.36, -.12), (.40, -.06), (.40, .06), (.36, .12), (.22, .10)], 'rubber', (-.52, -1.05, 1.0), 'y', 20, rot=(18, 0, 0))
    m.box((.46, .30, .30), (.55, -.85, .90), 'red', .03, seg=2); m.box((.48, .32, .07), (.55, -.85, 1.07), 'white', .025, seg=2)
    m.box((.9, .26, .18), (.32, -1.25, .84), 'steel', .02)
    # homemade A-frame boom
    winch(m, (0, -1.0, 1.02), .13, .30); m.box((.5, .3, .22), (0, -1.0, .85), 'black', .02)
    m.part('boom', (0, -1.0, .80))
    m.pair(lambda s: (m.tube([(.62, -1.2, .75), (.06, -2.78, 1.98)], .045, 'rust', 10), m.tube([(.62, -.9, .75), (.08, -2.2, 1.55)], .032, 'yellow', 8)))
    m.tube([(-.36, -1.95, 1.33), (.36, -1.95, 1.33)], .03, 'rust', 8)
    m.box((.16, .16, .16), (0, -2.80, 1.98), 'darksteel', .02); m.cyl(.09, .05, (0, -2.86, 1.98), 'steel', 'x', 14)
    m.tube([(0, -1.0, 1.12), (0, -2.8, 2.08), (0, -2.95, 1.98)], .009, 'cable', 5)
    m.box((.20, .02, .10), (0, -1.94, 1.36), 'duct', rot=(0, 10, 0))
    m.anchor('winch_L', (0, -2.95, 1.96), 'boom'); m.cur = 'body'
    # sling bar as "stinger"
    m.part('stinger', (0, -2.55, .55)); m.box((.12, .8, .10), (0, -2.85, .52), 'rust', .02)
    m.part('crossbar', (0, -3.25, .52), 'stinger'); m.box((1.25, .10, .10), (0, -3.25, .52), 'wood', .015)
    m.pair(lambda s: (m.tube([(.50, -3.25, .50), (.50, -3.42, .46)], .02, 'cable', 6), m.box((.28, .07, .03), (.50, -3.45, .47), 'black', .01)))
    m.anchor('hitch', (0, -3.42, .55), 'crossbar'); m.cur = 'body'
    beacon(m, (.25, 0, 1.97), .07, 'strobeA')
    m.box((.04, .7, .03), (-.55, .1, 1.90), 'yellow', .01)      # forgotten level on the roof
    for n, y, s, st in (('wheel_FL', fy, -1, 'steel'), ('wheel_FR', fy, 1, 'rusty'), ('wheel_RL', ry, -1, 'rusty'), ('wheel_RR', ry, 1, 'steel')):
        wheel(m, n, (s*.82, y, R), R, .24, st, s)
    m.anchor('hood', (0, 2.0, 1.2))
    return m

def light():
    """Wheel-lift wrecker: 'Hook Norris'."""
    m = Model('truck_light'); hw = 1.02; bw = 1.13; R = .42; fy, ry = 2.35, -1.55
    frame_rails(m, -3.0, 3.0, .60, .40, .18); axle(m, fy, R, .85); axle(m, ry, R, .85)
    cab(m, hw, .86, 1.48, .88, -.12, .60, 1.32, 2.02)
    pickup_front(m, hw, 1.46, 3.05, 1.34, fy, R, 'paint', 'modern')
    def f(s):
        headlight(m, .80, 3.06, 1.02, .30, .24, 'gloss'); m.box((.08, .05, .24), (.99, 3.03, 1.02), 'blinkR' if s > 0 else 'blinkL', .015)
        m.box((.13, .04, .09), (.68, 3.24, .66), 'head', .015); m.box((.10, .03, .04), (.3, 3.12, 1.12), 'strobeA' if s > 0 else 'strobeB', .01)
        m.box((.16, 1.4, .05), (hw-.02, .68, .52), 'chrome', .015)
    m.pair(f)
    bumper(m, 3.14, .64, hw+.03, .24, .10, 'chrome', .22); license_plate(m, 0, 3.225, .62, 'HOOKD')
    mirror_big(m, hw, 1.30, 1.58, .34, 'gloss', (.06, .20), (.01, .02))
    locker_side(m, bw, -2.95, -.28, .58, 1.36, [(ry, R)], R+.11, 'paint', .50, 4)
    m.box((bw*2-.9, 2.66, .06), (0, -1.62, 1.08), 'alu'); m.box((bw*2, .06, .78), (0, -.28, .97), 'paint', .02)
    m.box((bw*2-.02, .05, .30), (0, -2.95, 1.0), 'paint', .015)
    m.pair(lambda s: m.box((.012, 2.6, .13), (bw+.004, -1.61, 1.23), 'paint2'))
    for s in (1, -1): m.text("Joe's Towing", .30, (s*(bw+.012), -.90, .98), 'white', 'Lobster-Regular.ttf', .01, rot=(90, 0, 90*s))
    door_sign(m, hw, .62, 1.10, ["Joe's", 'TOWING', '918-555-TOWS'], [.28, .12, .07], ['white']*3, SIGN)
    m.pair(lambda s: m.box((.09, .09, .85), (.80, -.36, 1.72), 'black', .015)); m.box((1.69, .09, .09), (0, -.36, 2.12), 'black', .015)
    lightbar(m, -.36, 2.17, 1.4, 8); rear_lights(m, bw, -2.97, 1.22); mudflap(m, bw, -2.25, .46, .46, .4)
    winch(m, (0, -.75, 1.34), .16, .5); m.box((.7, .5, .22), (0, -.75, 1.18), 'black', .02)
    m.part('boom', (0, -.95, 1.25))
    m.hexa([(-.10, -3.05, 1.98), (.10, -3.05, 1.98), (.16, -.9, 1.15), (-.16, -.9, 1.15), (-.10, -3.05, 2.18), (.10, -3.05, 2.18), (.16, -.9, 1.42), (-.16, -.9, 1.42)], 'black', .02)
    m.pair(lambda s: (m.cyl(.045, 1.1, (.22, -1.55, 1.38), 'chrome', 'y', 10, rot=(-20, 0, 0)), m.box((.04, .26, .26), (.10, -3.12, 2.08), 'darksteel', .02)))
    m.cyl(.11, .1, (0, -3.17, 2.08), 'steel', 'x', 16); m.tube([(0, -.75, 1.5), (0, -3.12, 2.21), (0, -3.29, 2.06)], .01, 'cable', 5)
    m.anchor('winch_L', (0, -3.29, 2.02), 'boom'); m.cur = 'body'
    stinger(m, -2.85, .46, .95, .78, .075)
    m.anchor('exhaust_L', (-.9, -2.3, .4)); m.anchor('hood', (0, 2.3, 1.35))
    for n, y, s, d in (('wheel_FL', fy, -1, 0), ('wheel_FR', fy, 1, 0), ('wheel_RL', ry, -1, 1), ('wheel_RR', ry, 1, 1)):
        wheel(m, n, (s*(.88 if not d else .99), y, R), R, .24, 'truck', s, bool(d))
    return m

def rollback():
    """Flatbed: 'Slidin' Dirty'. The 'deck' part slides and tilts."""
    m = Model('truck_rollback'); hw = 1.05; R = .45; fy, ry = 4.55, -1.75
    frame_rails(m, -3.6, 5.1, .74, .40, .22); axle(m, fy, R, .85); axle(m, ry, R, .85)
    m.xf = Matrix.Translation((0, 2.55, .12))
    cab(m, hw, .90, 1.30, .72, -.30, .58, 1.36, 2.12, ext=.45)
    pickup_front(m, hw, 1.28, 2.70, 1.40, 2.0, R-.12+.02, 'paint', 'modern')
    m.xf = Matrix.Identity(4)
    def f(s):
        headlight(m, .80, 5.27, 1.16, .34, .26, 'chrome'); m.box((.08, .05, .26), (1.02, 5.24, 1.16), 'blinkR' if s > 0 else 'blinkL', .015)
        m.box((.13, .04, .09), (.68, 5.48, .72), 'head', .015); m.box((.10, .03, .04), (.3, 5.32, 1.30), 'strobeA' if s > 0 else 'strobeB', .01)
    m.pair(f)
    bumper(m, 5.38, .70, hw+.06, .30, .10, 'chrome', .26); license_plate(m, 0, 5.465, .68, 'SLIDE')
    mirror_big(m, hw, 3.65, 1.98, .46, 'chrome', (.15, .32), (.07, .15)); step_tank(m, 1.10, 2.35, .62, 1.0, .24)
    stack(m, 1.0, 1.70, .8, 2.75, .07); lightbar(m, 2.75, 2.32, 1.5, 10)
    door_sign(m, hw, 3.22, 1.25, ["Joe's", 'TOWING', 'TULSA, OK'], [.30, .13, .08], ['paint2']*3, SIGN)
    # tool boxes under the deck
    def box_(s):
        m.box((.42, 1.15, .42), (.98, .60, .74), 'paint', .03, seg=2); m.cyl(.05, .02, (1.195, .60, .80), 'chrome', 'x', 12)
        m.box((.42, .75, .36), (.98, -3.05, .72), 'paint', .03, seg=2); m.cyl(.05, .02, (1.195, -3.05, .76), 'chrome', 'x', 12)
    m.pair(box_); mudflap(m, 1.2, -2.42, .52, .56, .44); rear_lights(m, 1.18, -3.62, .80)
    m.box((2.3, .08, .16), (0, -3.58, .82), 'black', .02)
    # deck
    D = 1.12
    m.part('deck', (0, -3.45, D-.12))
    m.box((2.44, 5.5, .07), (0, -.88, D), 'alu', .01); m.pair(lambda s: (m.box((.08, 5.5, .16), (1.21, -.88, D+.03), 'aluflat', .02), m.box((.10, 5.3, .16), (.42, -.90, D-.12), 'steel', .01)))
    for i in range(8): m.box((2.3, .07, .08), (0, -3.4+i*.70, D-.07), 'steel')
    for i in range(7):
        for s in (-1, 1): m.box((.02, .07, .03), (s*1.255, -3.4+i*.80, D+.02), 'marker', .006)
    m.hexa([(-1.2, -3.95, D-.09), (1.2, -3.95, D-.09), (1.2, -3.6, D-.05), (-1.2, -3.6, D-.05), (-1.2, -3.95, D-.05), (1.2, -3.95, D-.05), (1.2, -3.6, D+.035), (-1.2, -3.6, D+.035)], 'alu')
    m.pair(lambda s: m.box((.09, .10, 1.0), (1.15, 1.82, D+.5), 'aluflat', .02)); m.box((2.4, .10, .10), (0, 1.82, D+1.0), 'aluflat', .02)
    for x in (-.7, -.35, 0, .35, .7): m.box((.05, .06, .95), (x, 1.82, D+.5), 'aluflat', .01)
    winch(m, (0, 1.45, D+.22), .14, .5); m.box((.8, .4, .10), (0, 1.45, D+.07), 'black', .01)
    m.anchor('winch_L', (0, 1.25, D+.20), 'deck'); m.anchor('deck_tail', (0, -3.95, D), 'deck'); m.anchor('deck_load', (0, -1.3, D+.04), 'deck')
    m.cur = 'body'
    stinger(m, -3.3, .50, .95, .78, .075)
    m.anchor('hood', (0, 4.6, 1.6))
    for n, y, s, d in (('wheel_FL', fy, -1, 0), ('wheel_FR', fy, 1, 0), ('wheel_RL', ry, -1, 1), ('wheel_RR', ry, 1, 1)):
        wheel(m, n, (s*(.92 if not d else .98), y, R), R, .25, 'truck', s, bool(d))
    return m

def medium():
    """'Medium Dwayne': box trucks, buses and bad decisions."""
    from trucks import front_heavy
    m = Model('truck_medium'); R = .49; hw = 1.18
    k = .90; m.xf = Matrix.Diagonal((.96, k, k, 1)); m.xf.translation = (0, -.25, .0)
    fy = front_heavy(m, 0, True, .0, True, 'paint2', plate='DWAYNE')*k-.25
    m.xf = Matrix.Identity(4); ry = -1.95
    frame_rails(m, -3.7, 3.7, .85, .40, .24); axle(m, fy, R, .9); axle(m, ry, R, .9)
    locker_side(m, hw, -3.6, .80, .68, 1.74, [(ry, R)], R+.12, 'paint', .56, 6)
    m.pair(lambda s: m.box((.012, 4.3, .16), (hw+.004, -1.4, 1.58), 'paint2'))
    m.box((hw*2-1, 4.4, .08), (0, -1.4, 1.38), 'alu'); m.box((hw*2, .08, 1.06), (0, .80, 1.21), 'paint', .02); m.box((hw*2-.04, .06, .4), (0, -3.6, 1.35), 'paint', .02)
    for s in (1, -1): m.text("Joe's Towing", .40, (s*(hw+.014), -.45, 1.22), 'white', 'Lobster-Regular.ttf', .01, rot=(90, 0, 90*s))
    m.pair(lambda s: m.box((.11, .11, .95), (.90, .64, 2.15), 'black', .02)); m.box((1.91, .11, .11), (0, .64, 2.62), 'black', .02); lightbar(m, .64, 2.68, 1.3, 8)
    rear_lights(m, hw, -3.62, 1.56); mudflap(m, hw, -2.72, .56, .54, .5)
    winch(m, (-.27, .15, 1.68), .18, .34); winch(m, (.27, .15, 1.68), .18, .34); m.pair(lambda s: m.box((.09, .9, .6), (.36, -.4, 1.66), 'black', .02))
    m.part('boom', (0, -.5, 1.85))
    m.hexa([(-.15, -3.65, 2.62), (.15, -3.65, 2.62), (.28, -.4, 1.68), (-.28, -.4, 1.68), (-.15, -3.65, 2.88), (.15, -3.65, 2.88), (.28, -.4, 2.06), (-.28, -.4, 2.06)], 'black', .02)
    m.pair(lambda s: (m.cyl(.055, 1.5, (.32, -1.4, 1.92), 'chrome', 'y', 12, rot=(-17, 0, 0)), m.box((.22, .3, .3), (.24, -3.72, 2.74), 'darksteel', .03), m.cyl(.13, .09, (.24, -3.86, 2.74), 'steel', 'x', 16, .015),
                      m.tube([(.27, .1, 1.86), (.24, -3.75, 2.9), (.24, -3.995, 2.74)], .012, 'cable', 5)))
    m.anchor('winch_L', (-.24, -4.0, 2.68), 'boom'); m.anchor('winch_R', (.24, -4.0, 2.68), 'boom'); m.cur = 'body'
    stinger(m, -3.5, .56, 1.2, .70, .10, True)
    m.anchor('hood', (0, 3.3, 1.7))
    for n, y, s, d in (('wheel_FL', fy, -1, 0), ('wheel_FR', fy, 1, 0), ('wheel_RL', ry, -1, 1), ('wheel_RR', ry, 1, 1)):
        wheel(m, n, (s*(.99 if not d else 1.02), y, R), R, .28, 'truck', s, bool(d))
    return m

def hauler():
    """'The Long Weekend': long-nose tractor for the car-hauler trailer."""
    from trucks import front_heavy
    m = Model('truck_hauler'); R = .53
    fy = front_heavy(m, 0, True, 1.35, True, 'chrome', .55, plate='LONGWKD', bar=True)
    ry1, ry2 = -.95, -2.3
    frame_rails(m, -3.1, 4.9, .98); axle(m, fy, R, .95); axle(m, ry1, R, .95); axle(m, ry2, R, .95)
    def f(s):
        m.pair if False else None
        fender(m, ry1, R, R+.09, R+.13, .98, .62, 'chrome', 8, 172, .01); fender(m, ry2, R, R+.09, R+.13, .98, .62, 'chrome', 8, 172, .01)
        for i in range(4): m.box((.05, .05, .05), (.90, .2+i*.25, 2.87), 'marker', .015)
    m.pair(f)
    m.cyl(.46, .10, (0, -1.6, 1.16), 'black', seg=20, bevel=.02); m.box((.8, .9, .10), (0, -1.6, 1.10), 'darksteel', .02)
    m.box((1.7, .9, .03), (0, -.35, 1.12), 'alu'); m.box((2.2, .10, .24), (0, -3.1, .95), 'black', .02); rear_lights(m, 1.15, -3.15, 1.0); mudflap(m, 1.25, -3.0, .60, .6, .6)
    for s in (1, -1): m.text('THE LONG WEEKEND', .15, (s*1.042, .65, 1.75), 'paint2', 'BarlowCondensed-Bold.ttf', .008, rot=(90, 0, 90*s))
    m.anchor('fifth', (0, -1.6, 1.20)); m.anchor('hood', (0, 4, 1.9)); m.anchor('winch_L', (0, -3.1, 1.1))
    for n, y, s, d in (('wheel_FL', fy, -1, 0), ('wheel_FR', fy, 1, 0), ('wheel_RL', ry1, -1, 1), ('wheel_RR', ry1, 1, 1), ('wheel_RL2', ry2, -1, 1), ('wheel_RR2', ry2, 1, 1)):
        wheel(m, n, (s*(1.04 if not d else 1.06), y, R), R, .30, 'truck', s, bool(d))
    return m

def hauler_trailer():
    """Three-car gooseneck. Origin on the ground, deck from y=-7 to +6.5."""
    m = Model('trailer_hauler'); R = .36; D = .84; hw = 1.24
    m.box((2.40, 14.2, .07), (0, -.2, D), 'alu', .01)
    def f(s):
        m.box((.12, 14.2, .26), (hw-.03, -.2, D-.10), 'paint', .02); m.box((.10, 14, .22), (.45, -.2, D-.14), 'black', .01)
        for i in range(13): m.box((.02, .07, .03), (hw+.035, -7+i*1.12, D-.08), 'marker', .006)
        fender(m, -3.6, R, R+.07, R+.12, hw+.10, .30, 'paint', 0, 180, .01); fender(m, -4.6, R, R+.07, R+.12, hw+.10, .30, 'paint', 0, 180, .01); fender(m, -5.6, R, R+.07, R+.12, hw+.10, .30, 'paint', 0, 180, .01)
        # gooseneck
        m.tube([(.55, 6.6, D-.05), (.55, 7.1, 1.65), (.30, 8.4, 1.72)], .09, 'paint', 10)
        m.box((.12, .12, .5), (.95, 6.4, .55), 'steel', .015)
    m.pair(f)
    m.box((.9, 1.1, .14), (0, 8.35, 1.68), 'paint', .03); m.cyl(.05, .5, (0, 8.6, 1.45), 'steel', seg=12)
    m.box((2.2, .2, .5), (0, 7.05, 1.55), 'paint', .03); m.text("Joe's Towing", .34, (0, 7.16, 1.55), 'white', 'Lobster-Regular.ttf', .01)
    winch(m, (0, 6.6, D+.2), .13, .4)
    m.box((2.5, .10, .24), (0, -7.3, D-.12), 'paint', .02); rear_lights(m, hw, -7.36, D-.05, strobes=True)
    m.part('ramps', (0, -7.3, D)); m.pair(lambda s: (m.box((.62, 2.9, .06), (.72, -8.74, D), 'alu', .01), m.box((.05, 2.9, .10), (1.02, -8.74, D), 'steel', .01), m.box((.05, 2.9, .10), (.42, -8.74, D), 'steel', .01)))
    m.cur = 'body'
    for i, y in enumerate((-3.6, -4.6, -5.6)):
        axle(m, y, R, 1.05)
        for s, n in ((-1, 'L'), (1, 'R')): wheel(m, f'wheel_{n}{i}', (s*(hw+.10), y, R), R, .22, 'steel', s)
    m.anchor('kingpin', (0, 8.6, 1.20)); 
    for i, y in enumerate((4.4, -.2, -4.8)): m.anchor(f'slot{i}', (0, y, D+.04))
    m.anchor('ramp_foot', (0, -10.2, 0), 'ramps')
    return m

def rotator():
    """'The Golden Retriever': 75-ton rotator."""
    from trucks import front_heavy
    m = Model('truck_rotator'); R = .53; hw = 1.27
    fy = front_heavy(m, 1.75, True, .35, True, 'chrome', .55, plate='GOODBOY')
    f2 = fy-1.35; ry = [-.55, -1.9, -3.25]
    # second steer axle fender
    frame_rails(m, -5.0, 6.4, .98); [axle(m, y, R, .95) for y in [fy, 0]+ry[1:]]
    locker_side(m, hw, -4.95, 2.25, .72, 1.86, [(y, R) for y in ry], R+.12, 'paint', .62, 9)
    m.pair(lambda s: (m.box((.012, 7.1, .09), (hw+.004, -1.35, 1.78), 'black'), m.tube([(1.22, 2.2, 1.90), (1.22, -4.9, 1.90)], .025, 'chrome', 8)))
    m.box((hw*2-1, 7.1, .10), (0, -1.35, 1.52), 'alu'); m.box((hw*2, .10, 1.14), (0, 2.25, 1.29), 'paint', .02); m.box((hw*2-.04, .06, .5), (0, -4.95, 1.45), 'paint', .02)
    for s in (1, -1):
        m.text('The Golden Retriever', .40, (s*(hw+.014), .95, 1.32), 'black', 'Lobster-Regular.ttf', .01, rot=(90, 0, 90*s)); m.text('75 TON  ROTATOR', .15, (s*(hw+.014), -4.35, 1.40), 'black', 'BarlowCondensed-Bold.ttf', .01, rot=(90, 0, 90*s))
        # paw print
        px, pz = -1.22, 1.52
        m.cyl(.07, .01, (s*(hw+.012), px, pz-.02), 'black', 'x', 14)
        for a in (-50, -17, 17, 50): m.cyl(.028, .01, (s*(hw+.012), px+.115*math.sin(math.radians(a)), pz+.105*math.cos(math.radians(a))-.01), 'black', 'x', 10)
    rear_lights(m, hw, -4.97, 1.64); mudflap(m, hw, -4.05, .62, .60, .60)
    m.text('WHO\'S A GOOD TRUCK', .15, (0, -4.99, 1.55), 'black', 'BarlowCondensed-Bold.ttf', .01, rot=(90, 0, 0))
    # outriggers
    for s, n in ((-1, 'outrigger_L'), (1, 'outrigger_R')):
        m.part(n, (s*.9, 1.75, .85)); 
        for y in (1.75,): m.box((1.0, .24, .24), (s*.8, y, .85), 'black', .02); m.box((.18, .18, .60), (s*1.24, y, .70), 'steel', .02); m.box((.45, .45, .06), (s*1.24, y, .38), 'black', .015)
        m.cur = 'body'
    # turntable
    m.part('turntable', (0, -.6, 1.60))
    m.cyl(.72, .16, (0, -.6, 1.66), 'black', seg=28, bevel=.03); m.box((1.15, 1.5, .30), (0, -.45, 1.88), 'paint', .05, seg=2)
    m.pair(lambda s: (m.box((.14, 1.5, .95), (.42, -.35, 2.35), 'paint', .05, seg=2), m.box((.05, .5, .3), (.505, -.2, 2.35), 'black', .02)))
    winch(m, (0, .28, 2.18), .24, .62); winch(m, (0, .28, 2.72), .20, .62); m.box((.3, .3, .5), (.75, .1, 2.2), 'black', .03)
    m.part('boom', (0, .05, 2.62), 'turntable')
    m.box((.50, 4.9, .56), (0, -2.2, 2.62), 'paint', .06, seg=2); m.box((.52, .4, .60), (0, -4.5, 2.62), 'black', .03); m.pair(lambda s: m.box((.012, 3.6, .10), (.253, -2.3, 2.62), 'black'))
    m.pair(lambda s: m.cyl(.09, 2.0, (.18, -1.5, 2.15), 'chrome', 'y', 14, rot=(-9, 0, 0)))
    for s in (1, -1): m.text('RETRIEVER', .30, (s*.262, -2.4, 2.62), 'black', 'BarlowCondensed-Bold.ttf', .008, rot=(90, 0, 90*s))
    m.part('boom2', (0, -4.6, 2.62), 'boom')
    m.box((.38, 4.2, .42), (0, -2.75, 2.62), 'steel', .04, seg=2); m.pair(lambda s: (m.box((.12, .5, .5), (.20, -4.98, 2.62), 'black', .03), m.cyl(.17, .10, (.20, -5.18, 2.60), 'steel', 'x', 18, .02)))
    m.box((.3, .05, .10), (0, -5.02, 2.90), 'strobeA', .01)
    m.anchor('winch_L', (-.20, -5.36, 2.55), 'boom2'); m.anchor('winch_R', (.20, -5.36, 2.55), 'boom2'); m.cur = 'body'
    stinger(m, -4.8, .62, 1.35, .72, .12, True); m.anchor('hood', (0, 5.5, 1.9))
    ws = [('wheel_FL', fy, -1, 0), ('wheel_FR', fy, 1, 0)]
    for i, y in enumerate(ry): ws += [(f'wheel_RL{i or ""}', y, -1, 1), (f'wheel_RR{i or ""}', y, 1, 1)]
    for n, y, s, d in ws: wheel(m, n, (s*(1.04 if not d else 1.08), y, R), R, .30, 'truck', s, bool(d))
    return m

ALL = dict(regret=regret, light=light, rollback=rollback, medium=medium, hauler=hauler, trailer=hauler_trailer, rotator=rotator)
COL = dict(regret=[(.16, .36, .36), (.62, .42, .12)], light=[(.55, .012, .015), (.9, .9, .9)], rollback=[(.85, .85, .85), (.55, .012, .015)], medium=[(.75, .2, .02), (.9, .9, .9)],
           hauler=[(.16, .04, .35), (.9, .8, .2)], trailer=[(.16, .04, .35), (.9, .8, .2)], rotator=[(.75, .42, .04), (.05, .05, .05)])
