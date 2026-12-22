import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
"""Tulsa: buildings, landmarks, street furniture. Single 'body' mesh each, origin on the ground, front faces +y."""
from truckparts import *
import random, json
LIL, BAR, LOB, MRK, LIM = 'LilitaOne-Regular.ttf', 'BarlowCondensed-Bold.ttf', 'Lobster-Regular.ttf', 'PermanentMarker-Regular.ttf', 'Limelight-Regular.ttf'
F = (90, 0, 180); B = (90, 0, 0)

def block(m, w, d, z0, z1, mt, loc=(0, 0), bevel=.0): return m.box((w, d, z1-z0), (loc[0], loc[1], (z0+z1)/2), mt, bevel)
def win(m, x, y, z, w, h, side='f', mt='window', fr='trim', sill=True):
    """Framed window on a wall. side: f(+y) b(-y) l(-x) r(+x)"""
    sx, sy = {'f': (0, 1), 'b': (0, -1), 'l': (-1, 0), 'r': (1, 0)}[side]
    def bx(a, h2, d, dz, mt2, off):
        m.box((a if sy else d, d if sy else a, h2), (x+sx*off, y+sy*off, z+dz), mt2)
    bx(w+.16, h+.16, .08, 0, fr, .02); bx(w, h, .08, 0, mt, .045); bx(.05, h, .03, 0, fr, .09); bx(w, .05, .03, 0, fr, .09)
    if sill: bx(w+.3, .07, .16, -h/2-.1, fr, .06)
def door(m, x, y, side='f', w=1.0, h=2.1, mt='shinglered', z=0):
    sx, sy = {'f': (0, 1), 'b': (0, -1), 'l': (-1, 0), 'r': (1, 0)}[side]
    m.box((w+.2 if sy else .1, .1 if sy else w+.2, h+.12), (x+sx*.02, y+sy*.02, z+h/2+.05), 'trim'); m.box((w if sy else .1, .1 if sy else w, h), (x+sx*.05, y+sy*.05, z+h/2), mt); m.sphere(.04, (x+sx*.13+(w*.38 if sy else 0), y+sy*.13+(w*.38 if sx else 0), z+1.0), 'gold')
def gable(m, w, d, z, h, mt, loc=(0, 0), over=.45, axis='x', wall=None):
    """Pitched roof, ridge along axis."""
    x, y = loc
    if axis == 'x':
        for s in (-1, 1): m.hexa([(x-w/2-over, y+s*(d/2+over), z-.18*1), (x+w/2+over, y+s*(d/2+over), z-.18), (x+w/2+over, y, z+h), (x-w/2-over, y, z+h), (x-w/2-over, y+s*(d/2+over), z-.02), (x+w/2+over, y+s*(d/2+over), z-.02), (x+w/2+over, y, z+h+.18), (x-w/2-over, y, z+h+.18)], mt)
        if wall: m.prism([(y-d/2, z), (y+d/2, z), (y, z+h)], w-.02, (x, 0, 0), wall, 'x')
    else:
        for s in (-1, 1): m.hexa([(x+s*(w/2+over), y-d/2-over, z-.18), (x+s*(w/2+over), y+d/2+over, z-.18), (x, y+d/2+over, z+h), (x, y-d/2-over, z+h), (x+s*(w/2+over), y-d/2-over, z-.02), (x+s*(w/2+over), y+d/2+over, z-.02), (x, y+d/2+over, z+h+.18), (x, y-d/2-over, z+h+.18)], mt)
        if wall: m.prism([(x-w/2, z), (x+w/2, z), (x, z+h)], d-.02, (0, y, 0), wall, 'y')
def parapet(m, w, d, z, mt='concrete', h=.6, loc=(0, 0)):
    x, y = loc
    for s in (-1, 1): m.box((w+.1, .25, h), (x, y+s*(d/2-.08), z+h/2), mt); m.box((.25, d+.1, h), (x+s*(w/2-.08), y, z+h/2), mt)
def ac(m, x, y, z, s=1.): m.box((1.6*s, 1.2*s, 1.0*s), (x, y, z+.5*s), 'corrsilver', .03); m.cyl(.42*s, .08, (x, y, z+1.02*s), 'black', seg=14)
def bush(m, x, y, r=.5, seed=0, mt='leafdark'): m.blob(r, (x, y, r*.6), mt, (1.1, 1.1, .85), 2, .13, seed, smooth=50)

# ---- houses
def house1():
    m = Model('house1'); block(m, 11, 8, 0, 3.1, 'siding'); block(m, 11.2, 8.2, 0, .45, 'brickdark'); gable(m, 11, 8, 3.1, 2.4, 'shingle', wall='siding')
    door(m, 0, 4); [win(m, x, 4, 1.7, 1.5, 1.3) for x in (-3.4, 3.4)]; [win(m, x, -4, 1.7, 1.3, 1.1, 'b') for x in (-3, 0, 3)]; win(m, 5.5, 0, 1.7, 1.3, 1.1, 'r'); win(m, -5.5, 0, 1.7, 1.3, 1.1, 'l')
    block(m, 5, 2.2, 0, .35, 'concrete', (0, 5.0)); [m.box((.18, .18, 2.7), (x, 5.9, 1.7), 'trim', .02) for x in (-2.3, 2.3)]; m.hexa([(-2.9, 3.8, 3.0), (2.9, 3.8, 3.0), (2.9, 6.3, 2.95), (-2.9, 6.3, 2.95), (-2.9, 3.8, 3.6), (2.9, 3.8, 3.6), (2.9, 6.3, 3.1), (-2.9, 6.3, 3.1)], 'shingle')
    m.box((.9, .9, 2.4), (3.6, -1.2, 5.2), 'brick', .02); [bush(m, x, 4.7, .5, i) for i, x in enumerate((-4.6, -3.4, 3.4, 4.6))]; m.box((.9, .5, .45), (1.6, 5.2, .6), 'plaid', .08, seg=2); m.col((0, 0, 2), (11, 8, 4)); return m
def house2():
    m = Model('house2'); block(m, 13, 7.5, 0, 3.0, 'brick'); gable(m, 13, 7.5, 3.0, 1.7, 'shinglered', wall='sidingwhite'); block(m, 5.5, 3.6, 0, 3.0, 'brick', (-3.4, 4.6)); gable(m, 5.5, 5, 3.0, 1.5, 'shinglered', (-3.4, 4.0), axis='y', wall='sidingwhite')
    m.box((4.2, .1, 2.3), (-3.4, 6.42, 1.2), 'trim'); [m.box((4.0, .03, .03), (-3.4, 6.48, .55+i*.5), 'concretedark') for i in range(4)]; door(m, 1.0, 3.75, mt='blue'); win(m, 4.0, 3.75, 1.6, 2.4, 1.4); [win(m, x, -3.75, 1.7, 1.4, 1.1, 'b') for x in (-4, 0, 4)]; [bush(m, 2.5+i*.95, 4.4, .45, i) for i in range(4)]; m.col((0, 0, 2), (13, 7.5, 4)); m.col((-3.4, 4.6, 1.8), (5.5, 3.6, 3.6)); return m
def house3():
    m = Model('house3'); block(m, 9, 9, 0, 6.0, 'sidingwhite'); block(m, 9.1, 9.1, 0, .5, 'stone'); gable(m, 9, 9, 6.0, 2.8, 'shingle', axis='y', wall='sidingwhite'); door(m, 0, 4.5, mt='green'); [win(m, x, 4.5, z, 1.2, 1.4) for x in (-3, 3) for z in (1.8, 4.6)]; win(m, 0, 4.5, 4.6, 1.2, 1.4)
    [win(m, 4.5, y, z, 1.2, 1.3, 'r') for y in (-2.4, 2.2) for z in (1.8, 4.6)]; [win(m, -4.5, y, z, 1.2, 1.3, 'l') for y in (-2.4, 2.2) for z in (1.8, 4.6)]; [win(m, x, -4.5, 4.6, 1.2, 1.3, 'b') for x in (-3, 0, 3)]
    block(m, 9.4, 2.2, 0, .4, 'woodpale', (0, 5.6)); [m.cyl(.14, 2.6, (x, 6.5, 1.7), 'trim', seg=12) for x in (-4.4, -1.6, 1.6, 4.4)]; m.box((9.8, 2.6, .18), (0, 5.7, 3.1), 'shingle'); [bush(m, x, 7.3, .5, int(x)) for x in (-3.6, -2.6, 2.6, 3.6)]; m.cyl(.03, 1.6, (2.4, 6.7, 2.6), 'steel', 'y', rot=(-35, 0, 0)); m.box((.9, .02, .6), (2.4, 7.4, 2.75), 'red'); m.col((0, 0, 3.5), (9, 9, 7)); return m
def trailerhome():
    m = Model('trailerhome'); m.box((12, 3.6, 2.7), (0, 0, 1.95), 'corr', .06); m.box((11.8, 3.3, .6), (0, 0, .35), 'woodpale'); m.box((12.2, 3.8, .12), (0, 0, 3.35), 'corrsilver', .02); m.pair(lambda s: m.box((12, .02, .3), (0, 0, 0), 'paint2')) if 0 else None
    door(m, 1.2, 1.8, z=.6, mt='white'); [win(m, x, 1.8, 2.1, 1.3, .9, sill=False) for x in (-4, -1.4, 4)]; block(m, 2.2, 1.6, 0, .55, 'wood', (1.2, 2.6)); m.lathe([(.36, -.1), (.4, 0), (.36, .1), (.2, .1)], 'rubber', (3, 0, 3.5), seg=16); m.tube([(-4.5, 0, 3.4), (-4.5, 0, 4.6)], .02, 'steel'); [m.box((.9-.2*i, .02, .02), (-4.5, 0, 4.1+i*.18), 'steel') for i in range(3)]
    [m.tube([(5.0+.5*i, 2.8, 0), (5.0+.5*i, 2.8, .5)], .015, 'steel', 5) or m.blob(.14, (5.0+.5*i, 2.85, .6), 'neonpink', (.6, 1.3, .8), 2) or m.tube([(5.0+.5*i, 2.98, .65), (5.0+.5*i, 3.05, .9), (5.0+.5*i, 3.14, .86)], .025, 'neonpink', 6) for i in range(3)]; m.col((0, 0, 1.8), (12, 3.6, 3.6)); return m
# ---- commerce
def gas():
    m = Model('gas'); block(m, 18, 10, 0, 4.2, 'brickdark', (0, -11)); block(m, 18.2, 10.2, 3.1, 4.6, 'corrsilver', (0, -11)); m.box((6.5, .6, 2.6), (3.5, -6.0, 3.9), 'red', .05); m.box((2.2, .2, 2.0), (3.5, -5.65, 3.9), 'red', .12); m.text('KwikTrek', 1.05, (3.5, -5.62, 3.95), 'neonwhite', LIL, .12)
    [m.box((2.7, .12, 2.1), (x, -5.98, 1.35), 'window') for x in (-7.2, -4.2, 6.9)]; m.box((2.4, .12, 2.5), (-1.0, -5.98, 1.3), 'window'); m.box((.08, .16, 2.5), (-1.0, -5.95, 1.3), 'steel'); m.box((1.7, .9, 1.0), (-7, -5.2, .5), 'white', .04); m.text('ICE', .5, (-7, -4.72, .6), 'blue', LIL, .02); m.box((1.0, .7, 1.7), (-5.2, -5.2, .85), 'red', .05); m.text('NOT COKE', .2, (-5.2, -4.83, 1.3), 'white', LIL, .02)
    m.box((19, 9, .9), (0, 5, 5.6), 'red', .08); m.box((19.05, 9.05, .22), (0, 5, 5.5), 'neonwhite'); m.text('KwikTrek', .85, (0, 9.55, 5.68), 'white', LIL, .06); m.text('KwikTrek', .85, (0, .45, 5.68), 'white', LIL, .06, rot=B)
    for x in (-6, 0, 6): block(m, 1.2, 4.6, 0, .18, 'concrete', (x, 5), .04); [m.box((.45, .45, 5.2), (x, y, 2.6), 'white', .04) for y in (3, 7)]; m.box((.75, .55, 1.75), (x, 5, 1.05), 'red', .06, seg=2); m.pair(lambda s: 0); [m.box((.05, .4, .35), (x+s*.39, 5, 1.5), 'neonwhite') for s in (-1, 1)]; [m.tube([(x+s*.38, 4.85, 1.2), (x+s*.55, 4.7, .6), (x+s*.42, 5.1, .9)], .025, 'black', 6) for s in (-1, 1)]
    m.box((.42, .42, 9), (14, 11, 4.5), 'steel', .03); m.box((4.4, .5, 3.4), (14, 11, 9.2), 'red', .15, seg=2); m.text('KT', 2.4, (14, 11.27, 9.4), 'neonwhite', LIL, .06); m.text('KT', 2.4, (14, 10.73, 9.4), 'neonwhite', LIL, .06, rot=B); m.box((3.6, .4, 1.5), (14, 11, 6.5), 'black', .04); m.text('2.18 9/10', .85, (14, 11.22, 6.5), 'neonred', BAR, .04); m.text('2.18 9/10', .85, (14, 10.78, 6.5), 'neonred', BAR, .04, rot=B)
    m.col((0, -11, 2.3), (18, 10, 4.6)); [m.col((x, 5, 1), (1.2, 4.6, 2)) for x in (-6, 0, 6)]; m.col((14, 11, 3), (.6, .6, 6)); m.col((0, 5, 5.6), (19, 9, .9)); return m
def burger():
    m = Model('burger'); block(m, 13, 15, 0, 4.0, 'sidingwhite'); block(m, 13.2, 15.2, 0, 1.0, 'stone'); [m.box((13.3, .02, .02), (0, 0, 0), 'white')]
    for i in range(12): m.box((1.12, 15.8, .16), (-6.2+i*1.13, 0, 4.1), 'orange' if i % 2 else 'white')
    # A-frame entrance with the giant W (legally distinct)
    m.hexa([(-3.4, 7.2, 0), (3.4, 7.2, 0), (3.4, 9.6, 0), (-3.4, 9.6, 0), (-.2, 7.2, 7.4), (.2, 7.2, 7.4), (.2, 9.6, 7.4), (-.2, 9.6, 7.4)], 'stone'); [m.hexa([(s*3.9, 6.8, 0), (s*3.4, 6.8, 0), (s*3.4, 10.1, 0), (s*3.9, 10.1, 0), (s*.45, 6.8, 7.8), (-s*.05, 6.8, 7.8), (-s*.05, 10.1, 7.8), (s*.45, 10.1, 7.8)], 'orange') for s in (-1, 1)]
    m.box((2.4, .2, 2.4), (0, 9.62, 1.3), 'window'); m.text('WD', 1.7, (0, 9.68, 4.0), 'neonwhite', LIL, .15); [m.box((.12, 3.2, 1.7), (s*6.56, y, 2.0), 'window') for s in (-1, 1) for y in (-4, 0, 4)]
    m.box((.5, .5, 8), (9.5, 10, 4), 'orange', .03); m.box((6.0, .5, 2.0), (9.5, 10, 8.6), 'orange', .12, seg=2); m.text('WHADDABURGER', .78, (9.5, 10.28, 8.62), 'neonwhite', LIL, .05); m.text('WHADDABURGER', .78, (9.5, 9.72, 8.62), 'neonwhite', LIL, .05, rot=B); m.box((4.6, .3, 1.0), (9.5, 10, 6.9), 'white', .04); m.text('JUST LIKE YOU ASKED... ISH', .34, (9.5, 10.17, 6.9), 'red', BAR, .03); ac(m, 2, -3, 4.1)
    m.col((0, 0, 2), (13, 15, 4)); m.col((0, 8.4, 2), (6, 2.6, 4)); m.col((9.5, 10, 3), (.6, .6, 6)); return m
def diner():
    m = Model('diner'); m.box((14, 6, 3.4), (0, 0, 1.9), 'corrsilver', .5, seg=3); block(m, 14.2, 6.2, 0, .5, 'red'); [m.box((14.05, 6.05, .14), (0, 0, z), 'red', .02) for z in (1.05, 3.15)]; [m.box((1.7, .1, 1.1), (-5.6+i*1.9, 3.02, 2.1), 'window', .06) for i in range(7) if i != 3]; door(m, .1, 3.0, mt='red', h=2.3)
    m.box((9, .3, 1.6), (0, 1.4, 4.7), 'black', .1); m.text("ROUTE 66 DINER", 1.0, (0, 1.6, 4.72), 'neonpink', LIM, .06, sx=.85); m.tube([(-4.7, 1.62, 3.8), (4.7, 1.62, 3.8), (4.7, 1.62, 5.65), (-4.7, 1.62, 5.65)], .05, 'neonblue', 6, True); m.cyl(.9, .5, (5.6, 1.4, 5.0), 'cream', seg=18, r2=.7); m.lathe([(.6, 0), (.75, .9), (.8, 1.0)], 'neonwhite', (5.6, 1.4, 5.2), seg=14); m.sphere(.12, (5.6, 1.4, 6.4), 'neonred'); m.col((0, 0, 1.9), (14, 6, 3.8)); return m
def motel():
    m = Model('motel'); block(m, 34, 7, 0, 3.0, 'bricktan'); block(m, 34, 7, 3.1, 6.0, 'bricktan'); m.box((34.4, 9.6, .2), (0, 1.2, 3.05), 'concrete'); m.box((35, 10, .3), (0, 1.2, 6.1), 'copper', .03)
    for z in (0, 3.1):
        for i in range(8): door(m, -15+i*4.2, 3.5, z=z, mt='copper'); win(m, -13+i*4.2, 3.5, z+1.6, 1.4, 1.1)
    [m.tube([(x, 5.7, 0), (x, 5.7, 6.0)], .07, 'white') for x in range(-17, 18, 4)]; [m.box((34, .04, .05), (0, 5.8, 3.3+.3*i), 'white') for i in range(4)]
    m.box((.6, .6, 11), (20, 9, 5.5), 'copper', .03); m.box((.4, 6, 2.6), (20, 9, 9.6), 'red', .2, seg=2)
    for s in (1, -1): m.text('THE NAPPIN\' OKIE', .78, (20+s*.23, 9, 10.1), 'neonyellow', LOB, .05, rot=(90, 0, 90*s)); m.text('MOTEL', .75, (20+s*.23, 9, 9.1), 'neonwhite', LIM, .05, rot=(90, 0, 90*s)); m.text('NO VACANCY (HE LIED)', .34, (20+s*.18, 9, 7.6), 'neonred', BAR, .04, rot=(90, 0, 90*s))
    m.box((.3, 3.6, .7), (20, 9, 7.6), 'black'); m.col((0, 0, 3), (34, 7, 6)); m.col((20, 9, 4), (.7, .7, 8)); return m
def strip():
    m = Model('strip'); block(m, 40, 13, 0, 4.4, 'bricktan'); block(m, 40.2, .6, 3.0, 5.6, 'limestone', (0, 6.5)); m.box((40, 2.6, .2), (0, 7.6, 3.0), 'copper'); names = [('VAPE & BAIT', 'neongreen'), ('DR. TOOTH-ISH', 'neonblue'), ('TACO SITUATION', 'neonred'), ('HAIR FORCE ONE', 'neonpink'), ('CHECKS CASHED, FEELINGS HURT', 'neonyellow')]
    for i, (n, c) in enumerate(names): x = 16-i*8; m.text(n, .95 if len(n) < 16 else .5, (x, 6.84, 4.3), c, LIL, .06, sx=.8); m.box((6.4, .1, 2.5), (x, 6.52, 1.4), 'window'); m.box((1.1, .16, 2.4), (x+1.9, 6.54, 1.3), 'steel'); m.box((.95, .18, 2.2), (x+1.9, 6.55, 1.25), 'window'); m.box((.3, .3, 3.0), (x+4, 8.6, 1.5), 'limestone', .02); ac(m, x, -1, 4.4)
    m.col((0, 0, 2.5), (40, 13, 5)); return m
def warehouse():
    m = Model('warehouse'); block(m, 26, 18, 0, 6.5, 'corr'); gable(m, 26, 18, 6.5, 2.2, 'corrsilver', wall='corr', over=.3); [m.box((4.2, .12, 4.6), (x, 9.02, 2.3), 'corrsilver') for x in (-7.5, 0, 7.5)]; [m.box((4.6, .1, .3), (x, 9.03, 4.8), 'yellow') for x in (-7.5, 0, 7.5)]; door(m, 11.5, 9, mt='steel'); [m.box((.05, 2.2, 1.0), (13.02, y, 4.8), 'window') for y in (-6, -2, 2, 6)]; m.text('STUFF & THINGS, LLC', 1.1, (0, 9.08, 5.75), 'white', BAR, .04); m.col((0, 0, 3.5), (26, 18, 7)); return m
def church():
    m = Model('church'); block(m, 12, 20, 0, 6, 'brick', (0, -3)); gable(m, 12, 20, 6, 5, 'shingle', (0, -3), axis='y', wall='brick'); block(m, 4.6, 4.6, 0, 11, 'brick', (0, 8)); m.cyl(3.4, 9, (0, 8, 15.4), 'copper', seg=4, r2=.05, rot=(0, 0, 45)); m.box((.2, .2, 1.8), (0, 8, 20.5), 'gold'); m.box((1.0, .2, .2), (0, 8, 20.8), 'gold'); door(m, 0, 10.3, w=2.0, h=3.0, mt='wood'); m.cyl(.9, .2, (0, 10.3, 6.5), 'window', 'y', 20); [m.box((.1, 1.2, 3.2), (s*6.02, -9+i*4, 3.4), 'window') for s in (-1, 1) for i in range(4)]
    m.box((4, .5, 1.8), (9, 11, 1.4), 'white', .04); m.text('HONK IF YOU LOVE JESUS', .27, (9, 11.27, 1.85), 'black', BAR, .02); m.text('TEXT WHILE DRIVING IF', .27, (9, 11.27, 1.45), 'black', BAR, .02); m.text('YOU WANT TO MEET HIM', .27, (9, 11.27, 1.05), 'black', BAR, .02); m.col((0, -3, 4), (12, 20, 8)); m.col((0, 8, 5), (4.6, 4.6, 10)); return m
def apartments():
    m = Model('apartments'); block(m, 26, 11, 0, 10.5, 'brick'); block(m, 26.2, 11.2, 0, .8, 'concrete'); parapet(m, 26, 11, 10.5)
    for z in (2, 5.3, 8.6):
        for i in range(6): win(m, -11+i*4.4, 5.5, z, 1.5, 1.5, sill=False); win(m, -11+i*4.4, -5.5, z, 1.5, 1.5, 'b', sill=False)
        for x in (-6.6, 6.6): m.box((2.6, 1.3, .15), (x+2.2-2.2, 6.1, z-1.1), 'concrete'); m.box((2.6, .05, .9), (x, 6.7, z-.6), 'black')
    door(m, 0, 5.54, w=1.8, h=2.6, mt='glass'); ac(m, -6, 0, 10.5, 1.4); ac(m, 5, 1, 10.5, 1.4); m.col((0, 0, 5), (26, 11, 10)); return m
def brownstone():
    m = Model('brownstone'); block(m, 12, 12, 0, 8.5, 'brickpaint'); block(m, 12.4, .8, 7.6, 8.9, 'limestone', (0, 5.9)); m.box((12.3, .6, .4), (0, 6.1, 3.7), 'limestone'); [m.box((3.0, .1, 2.5), (x, 6.02, 1.6), 'window') for x in (-3.9, 3.9)]; door(m, 0, 6, w=1.3, h=2.6, mt='wood'); [win(m, x, 6, 5.6, 1.3, 2.0) for x in (-4.4, -1.5, 1.5, 4.4)]; [win(m, x, -6, 5.6, 1.3, 1.8, 'b') for x in (-3, 3)]
    for i in range(10): m.box((1.2, 1.5, .06), (-5.4+i*1.2, 6.8, 3.3), 'paint2' if i % 2 else 'white', rot=(-18, 0, 0))
    ac(m, 2, 0, 8.5); m.col((0, 0, 4.3), (12, 12, 8.6)); return m
# ---- downtown
def deco(name, w, d, h, tiers, mt, crown, spire=0, accent='copper'):
    m = Model(name); z = 0; cw, cd = w, d; block(m, w+.8, d+.8, 0, 6, 'stone', bevel=.1); m.box((w*.5, .4, 4.2), (0, d/2+.4, 2.4), 'window'); m.box((w*.6, 1.6, .4), (0, d/2+1.0, 4.9), accent, .05)
    for q, sc in tiers:
        z1 = h*q; cw, cd = w*sc, d*sc; block(m, cw, cd, z, z1, 'facade'); n = max(3, int(cw/3.2))
        for i in range(n+1):
            x = -cw/2+i*cw/n
            for s in (-1, 1): m.box((.9 if i in (0, n) else .55, .5, z1-z+.8), (x, s*cd/2, (z+z1)/2+.4), mt)
        n2 = max(3, int(cd/3.2))
        for i in range(n2+1):
            y = -cd/2+i*cd/n2
            for s in (-1, 1): m.box((.5, .9 if i in (0, n2) else .55, z1-z+.8), (s*cw/2, y, (z+z1)/2+.4), mt)
        m.box((cw+.6, cd+.6, .9), (0, 0, z1), mt); [m.box((cw/n*.4, .3, 1.8), (-cw/2+(i+.5)*cw/n, s*(cd/2+.2), z1+.5), accent) for i in range(n) for s in (-1, 1)]; z = z1
    if crown == 'pyramid': m.cyl(cw*.72, h*.16, (0, 0, z+h*.08), accent, seg=4, r2=.4, rot=(0, 0, 45)); z += h*.16
    elif crown == 'steps':
        for i in range(4): cw *= .72; cd *= .72; block(m, cw, cd, z, z+3, mt); m.box((cw+.3, cd+.3, .4), (0, 0, z+3), accent); z += 3
    elif crown == 'dome': m.sphere(cw*.42, (0, 0, z), accent, (1, 1, 1.1), 20, 12); z += cw*.44
    if spire: m.cyl(.35, spire, (0, 0, z+spire/2), 'steel', seg=8, r2=.05); m.sphere(.4, (0, 0, z+spire), 'neonred')
    m.col((0, 0, h*.25), (w+.8, d+.8, h*.5)); return m
def deco1(): return deco('deco1', 24, 24, 82, [(.35, 1), (.75, .8), (1, .58)], 'terracotta', 'pyramid', 12)
def deco2(): return deco('deco2', 28, 20, 60, [(.55, 1), (.85, .82), (1, .6)], 'limestone', 'steps', 8, 'gold')
def deco3(): return deco('deco3', 20, 20, 96, [(.2, 1.15), (.8, .9), (1, .66)], 'bricktan', 'pyramid', 9, 'copper')
def deco4(): return deco('deco4', 30, 22, 38, [(.6, 1), (1, .8)], 'brick', 'steps', 0, 'limestone')
def tower_glass():
    m = Model('tower_glass'); block(m, 34, 34, 0, 8, 'concrete', bevel=.2); block(m, 30, 30, 8, 128, 'facade'); [m.box((.7, .5, 122), (-15+i*2.5, s*15, 68), 'white') for i in range(13) for s in (-1, 1)]; [m.box((.5, .7, 122), (s*15, -15+i*2.5, 68), 'white') for i in range(13) for s in (-1, 1)]; block(m, 31, 31, 126, 130, 'white'); m.text('B.O.K.-ISH', 3.6, (0, 15.7, 128), 'neonwhite', BAR, .2); m.cyl(.4, 14, (6, 0, 137), 'steel', r2=.05); m.sphere(.5, (6, 0, 144), 'neonred'); m.col((0, 0, 30), (34, 34, 60)); return m
def office1():
    m = Model('office1'); block(m, 26, 18, 0, 34, 'facade'); [block(m, 26.6, 18.6, z, z+1.1, 'concrete') for z in [i*3.4 for i in range(11)]]; ac(m, -5, 0, 35, 2.4); ac(m, 6, 2, 35, 2); m.box((8, 3, .4), (0, 10.4, 3.6), 'steel'); m.col((0, 0, 15), (26.6, 18.6, 30)); return m
def office2():
    m = Model('office2'); m.cyl(13, 46, (0, 0, 23), 'facade', seg=40); [m.cyl(13.4, .9, (0, 0, z), 'limestone', seg=40) for z in [i*3.8 for i in range(13)]]; m.cyl(8, 3, (0, 0, 47.5), 'concrete', seg=30); m.col((0, 0, 15), (20, 20, 30)); m.col((0, 0, 15), (26, 9, 30)); return m
def garage():
    m = Model('garage'); [block(m, 32, 24, z, z+1.3, 'concrete') for z in (3.2, 6.6, 10)]; block(m, 31, 23, 0, 11, 'black'); [m.box((.9, .9, 11), (x, y, 5.5), 'concrete') for x in (-15.6, -5, 5, 15.6) for y in (-11.6, 11.6)]; m.text('PARK HERE, WE DARE YOU', 1.0, (0, 12.06, 10.65), 'neonyellow', BAR, .06); m.col((0, 0, 5.6), (32, 24, 11.3)); return m
def arena():
    m = Model('arena'); n = 48
    for k, (z, r, h) in enumerate(((0, 40, 7), (6, 42, 8), (13, 43, 8), (20, 41, 5))):
        m.lathe([(r-1.5+(k == 0)*-3, 0), (r+1.0, h*.5), (r-.5, h+1)], ('window', 'aluflat', 'facade', 'aluflat')[k], (0, 0, z), seg=n, smooth=20)
    m.lathe([(41, 25), (36, 28), (20, 30.5), (0, 31)], 'aluflat', seg=n)
    pts = [((43.5+.8*math.sin(a*2))*math.cos(a), (43.5+.8*math.sin(a*2))*math.sin(a), 3+a*3.4) for a in [i*.16 for i in range(40)]]
    for a, b in zip(pts, pts[1:]): m.hexa([(a[0], a[1], a[2]), (a[0]*1.02, a[1]*1.02, a[2]), (b[0]*1.02, b[1]*1.02, b[2]), (b[0], b[1], b[2]), (a[0], a[1], a[2]+4.5), (a[0]*1.03, a[1]*1.03, a[2]+4.5), (b[0]*1.03, b[1]*1.03, b[2]+4.5), (b[0], b[1], b[2]+4.5)], 'chrome')
    m.text('OK CENTER', 4.2, (0, 45, 15), 'neonwhite', BAR, .4); m.text('(it is fine)', 1.6, (0, 45, 11.6), 'neonwhite', LOB, .3); m.box((22, 1, 1), (0, 44, 9.8), 'aluflat'); [m.col((0, 0, 14), (84*math.cos(a), 84*math.sin(a), 28)) for a in (math.radians(25), math.radians(45), math.radians(65))]; return m
# ---- Joe's yard + rival
def shop():
    """Joe's Towing HQ: two open-ish bays, office, hand painted sign."""
    m = Model('shop'); block(m, 24, .4, 0, 5.6, 'corr', (0, -6)); [block(m, .4, 12, 0, 5.6, 'corr', (x, 0)) for x in (-12, 4, 12)]; block(m, 16, .4, 4.3, 5.6, 'corr', (-4, 6)); block(m, .6, .5, 0, 4.4, 'corr', (-4, 6)); block(m, 8, .4, 0, 5.6, 'brick', (8, 6)); gable(m, 24, 12, 5.6, 1.8, 'corrsilver', wall='corr', over=.5); block(m, 24, 12, 0, .06, 'concrete')
    win(m, 6, 6.2, 1.8, 2.2, 1.5); door(m, 9.6, 6.2, mt='red'); m.box((2.5, .1, .5), (6, 6.32, 3.05), 'black'); m.text('OPEN-ISH', .42, (6, 6.4, 3.05), 'neonred', LIL, .03)
    [m.box((7.4, .25, .9), (x, 5.9, 4.55), 'corrsilver', .1) for x in (-8, 0)]
    m.box((11, .5, 3.2), (-2, 6.2, 7.6), 'white', .06); m.text("Joe's Towing", 2.0, (-2, 6.5, 7.95), 'red', LOB, .1); m.text("YOU BREAK IT. YOU PARK IT WRONG. WE GOT IT.", .46, (-2, 6.5, 6.55), 'black', BAR, .04); [m.tube([(x, 6.0, 9.2), (x, 7.4, 9.5), (x, 7.5, 9.3)], .04, 'black') for x in (-6, -2, 2)]; [m.cyl(.22, .16, (x, 7.5, 9.25), 'neonwhite', seg=12, r2=.1) for x in (-6, -2, 2)]
    # inside: lift, bench, tyres, calendar, fridge
    m.box((3.4, .8, .9), (-9.6, -5.2, .45), 'wood', .02); m.box((3.4, .1, 1.4), (-9.6, -5.75, 1.9), 'woodpale'); [m.box((.06, .05, .5+.1*(i % 3)), (-11+i*.35, -5.65, 1.9), 'steel') for i in range(9)]; [m.lathe([(.22, -.12), (.36, -.13), (.4, 0), (.36, .13), (.22, .12)], 'rubber', (-1.0, -5.2, .14+i*.26), seg=16) for i in range(5)]; [m.box((.3, .3, 3.4), (x, -.5, 1.7), 'blue', .03) for x in (-10, -5.6)]; m.box((.9, .8, 1.9), (2.6, -5.2, .95), 'white', .06, seg=2); m.text('BEER', .2, (2.6, -4.78, 1.5), 'red', MRK, .02); m.text("(Dub's. don't.)", .11, (2.6, -4.78, 1.25), 'black', MRK, .02)
    m.box((2, .8, .8), (-1.6, 7.3, .4), 'plaid', .12, seg=2); m.box((2, .3, 1.0), (-1.6, 6.9, .7), 'plaid', .1, seg=2); m.box((.6, .6, 1.8), (3.0, 6.9, .9), 'red', .05, seg=2); m.text('SODA', .26, (3.0, 7.22, 1.4), 'white', LIL, .02)
    m.col((0, -6, 2.8), (24, .4, 5.6)); [m.col((x, 0, 2.8), (.4, 12, 5.6)) for x in (-12, 4, 12)]; m.col((8, 6, 2.8), (8, .4, 5.6)); m.col((-4, 6, 2.2), (.6, .5, 4.4)); m.col((0, 6, 5), (24, .4, 1.2)); m.col((-1.6, 7.2, .5), (2, 1, 1)); m.col((-9.6, -5.2, .5), (3.4, .8, 1)); return m
def rival():
    m = Model('rival'); block(m, 26, 16, 0, 9, 'facade'); [block(m, 26.6, 16.6, z, z+.8, 'white') for z in (0, 4.2, 8.6)]; m.box((14, 5, .5), (0, 10, 4.4), 'white', .1); [m.cyl(.2, 4.4, (x, 12, 2.2), 'chrome') for x in (-6, 6)]; m.text('PREMIUM ELITE', 1.3, (0, 8.45, 7.5), 'neonblue', BAR, .1); m.text('TOWING SOLUTIONS', .9, (0, 8.45, 6.3), 'neonwhite', BAR, .1); m.box((6, .4, 1.6), (0, 12.55, 5.5), 'white', .05); m.text('P.E.T.S.', 1.2, (0, 12.8, 5.5), 'neonblue', LIL, .08); m.text('WE DO NOT SELL PUPPIES. PLEASE STOP CALLING.', .28, (0, 12.55, 4.42), 'black', BAR, .02); [m.lathe([(.5, 0), (.6, .8), (.5, .8)], 'white', (x, 9.6, 0), seg=14) or bush(m, x, 9.6, .7, int(x)) for x in (-9, 9)]; m.col((0, 0, 4.5), (26.6, 16.6, 9)); return m
def repairshop():
    m = Model('repairshop'); block(m, 18, 11, 0, 4.6, 'brickpaint'); parapet(m, 18, 11, 4.6, 'white', .5); [m.box((3.8, .14, 3.4), (x, 5.52, 1.8), 'aluflat') for x in (-6, -1)]; [m.box((3.6, .16, .4), (x, 5.53, 2.3), 'window') for x in (-6, -1)]; door(m, 3.5, 5.5, mt='white'); win(m, 6.3, 5.5, 1.8, 2.4, 1.6); m.box((13, .2, 1.1), (0, 5.62, 4.2), 'black'); m.text("WRENCH CONNECTION", .85, (0, 5.75, 4.2), 'neonyellow', LIL, .05); [m.lathe([(.22, -.12), (.36, -.13), (.4, 0), (.36, .13), (.22, .12)], 'rubber', (8.0, 6.2, .14+i*.26), seg=14) for i in range(4)]; m.col((0, 0, 2.5), (18, 11, 5)); return m
# ---- landmarks
def driller():
    """The Golden Driller."""
    m = Model('driller'); g = 'gold'; block(m, 9, 7, 0, 1.4, 'concrete', bevel=.1); m.text('TULSA', 1.0, (0, 3.52, .7), 'black', BAR, .06)
    for s in (-1, 1):
        m.lathe([(1.15, 0), (1.05, 3), (1.1, 5.6), (1.35, 9.4)], g, (s*1.45, 0, 1.6), seg=18); m.blob(1.2, (s*1.45, .7, 2.0), g, (.95, 1.6, .65), 3, smooth=80)
    m.box((4.4, 2.2, .7), (0, 0, 11.2), g, .15, seg=2); m.text('TULSA', .62, (0, 1.16, 11.2), 'black', BAR, .1)
    m.loft([[(math.cos(a)*w, math.sin(a)*d, z) for a in [i*math.tau/20 for i in range(20)]] for z, w, d in ((11.4, 2.1, 1.35), (13, 2.2, 1.4), (15.6, 2.9, 1.6), (17, 3.0, 1.5), (17.8, 1.8, 1.1), (18.2, .8, .8))], g, smooth=70)
    m.cyl(.75, 1.2, (0, 0, 18.4), g); m.blob(1.35, (0, .05, 20.0), g, (.85, .95, 1.12), 4, smooth=80); m.blob(.28, (0, 1.32, 19.9), g, (.9, 1, 1.3), 2); m.pair(lambda s: (m.sphere(.13, (.42, 1.16, 20.2), 'black'), m.box((.5, .16, .14), (.43, 1.22, 20.5), g, .04))); m.box((.8, .12, .12), (0, 1.12, 19.25), 'black', .04)
    m.lathe([(1.75, .0), (1.72, .1), (1.34, .16), (1.30, .7), (.9, 1.15), (0, 1.3)], g, (0, 0, 20.6), seg=26); m.box((.2, 2.3, .16), (0, 0, 21.9), g, .05)
    # left hand on hip, right hand on the derrick
    m.tube([(-2.8, 0, 17), (-4.6, -.3, 14.3), (-2.6, .5, 12)], .62, g, 14); m.tube([(2.8, 0, 17), (4.5, .5, 15.6), (6.2, 1.0, 17.6)], .62, g, 14, r1=.5); m.blob(.75, (6.3, 1.0, 17.8), g, (.8, .9, 1.1), 3)
    d = 7.4; [m.tube([(d+x, 1+y, 0), (d+x*.32, 1+y*.32, 18.6)], .14, 'steel', 6) for x in (-1.7, 1.7) for y in (-1.7, 1.7)]
    for i in range(6):
        k = 1-.68*(i*3.1/18.6); z = i*3.1; k2 = 1-.68*((i+1)*3.1/18.6); a = 1.7*k; b = 1.7*k2; m.tube([(d-a, 1-a, z), (d+a, 1-a, z), (d+a, 1+a, z), (d-a, 1+a, z)], .08, 'steel', 5, True); [m.tube([(d-a, 1+s*a, z), (d+b, 1+s*b, z+3.1)], .06, 'steel', 5) for s in (-1, 1)]; [m.tube([(d+s*a, 1-a, z), (d+s*b, 1+b, z+3.1)], .06, 'steel', 5) for s in (-1, 1)]
    m.col((0, 0, .7), (9, 7, 1.4)); m.col((0, 0, 11), (5, 3, 22)); m.col((7.4, 1, 9), (3.4, 3.4, 18)); return m
def whale():
    m = Model('whale'); secs = []
    for q in [i/22 for i in range(23)]:
        y = 9-q*20; r = 3.2*math.sin(min(1, q*1.9+.12)*math.pi/2)*(1-max(0, q-.35)/.65*.90); zc = 1.2+max(0, q-.7)*9
        secs.append([(math.cos(a)*r, y, max(-1.5, zc+math.sin(a)*r*.86)) for a in [i*math.tau/20 for i in range(20)]])
    m.loft(secs, 'whale', smooth=80); m.pair(lambda s: (m.hexa([(.1, -10.2, 4.1), (.1, -11.5, 4.1), (3.4, -12.5, 5.6), (3.2, -11, 5.6), (.1, -10.2, 4.5), (.1, -11.5, 4.5), (3.4, -12.5, 5.8), (3.2, -11, 5.8)], 'whale', .1, 2), m.sphere(.42, (2.0, 6.7, 2.6), 'eye'), m.sphere(.22, (2.22, 6.98, 2.65), 'pupil'), m.hexa([(2.8, 2.6, .8), (2.8, .6, .8), (5.4, -.6, .4), (5.0, .8, .4), (2.8, 2.6, 1.3), (2.8, .6, 1.3), (5.4, -.6, .6), (5.0, .8, .6)], 'whale', .1, 2)))
    m.tube([(2.3*math.cos(a), 7.75-abs(math.cos(a))*.9, .9-.45*math.sin(a)*-1-1.0+.6) for a in [math.radians(i*18) for i in range(11)]], .16, 'whalebelly', 8); m.box((3.4, 1.4, .4), (0, 8.0, .3), 'whalebelly', .15); m.lathe([(1.5, .3), (1.55, .35), (1.05, .4), (1.0, 1.1), (0, 1.2)], 'red', (0, 4.6, 3.7), seg=20); m.box((3, 9, .2), (0, 12.6, .2), 'woodpale'); [m.cyl(.12, 1.8, (s*1.4, 9+i*2.4, -.2), 'wood') for s in (-1, 1) for i in range(4)]; m.col((0, 1, 1.6), (5.6, 14, 3.4)); return m
def hands():
    m = Model('hands'); m.cyl(5, .6, (0, 0, .3), 'concrete', seg=30)
    for s in (-1, 1):
        m.loft([[(s*(.12+.75*(1+math.cos(a))*t), math.sin(a)*d+o, z) for a in [i*math.tau/16 for i in range(16)]] for z, t, d, o in ((.5, 1.1, 1.7, 0), (5, 1.0, 1.7, 0), (8.5, .85, 2.0, 0), (11.5, .62, 2.0, 0), (12.2, .5, 1.9, 0))], 'bronze', smooth=70)
        for i, (y, L) in enumerate(((-1.35, 3.6), (-.45, 4.6), (.45, 4.9), (1.35, 4.3))): m.lathe([(.48, 0), (.46, L*.5), (.40, L*.85), (.2, L), (0, L+.05)], 'bronze', (s*.50, y, 11.9), seg=12, smooth=70)
        m.lathe([(.5, 0), (.45, 2.2), (.2, 3.0), (0, 3.1)], 'bronze', (s*.55, 2.0, 9.0), seg=12, rot=(-14, 0, 0), smooth=70); m.lathe([(1.7, 0), (1.75, .8), (1.65, 1.4)], 'gold', (s*.0, 0, .6), seg=20) if s > 0 else None
    m.col((0, 0, 6), (3.4, 4.4, 13)); return m
def prayertower():
    m = Model('prayertower'); m.cyl(3, 38, (0, 0, 19), 'white', seg=24, r2=2); m.lathe([(2, 0), (12, 3), (12.6, 5), (12, 7), (2, 10)], 'window', (0, 0, 26), seg=32); m.lathe([(12.7, 4.6), (12.9, 5), (12.7, 5.4)], 'gold', (0, 0, 26), seg=32); [m.tube([(12.4*math.cos(a), 12.4*math.sin(a), 31), (3*math.cos(a), 3*math.sin(a), 24)], .25, 'blue', 6) for a in [i*math.tau/12 for i in range(12)]]; m.cyl(.5, 16, (0, 0, 46), 'gold', r2=.05); m.sphere(.9, (0, 0, 54), 'neonyellow'); m.col((0, 0, 15), (6, 6, 30)); return m
def pumpjack():
    m = Model('pumpjack'); block(m, 2.2, 7, 0, .4, 'concrete'); m.pair(lambda s: (m.tube([(.9, -.9, .4), (.2, 0, 4.2)], .11, 'steel'), m.tube([(.9, .9, .4), (.2, 0, 4.2)], .11, 'steel'))); m.box((.9, 1.4, 1.2), (0, -2.6, 1.0), 'green', .08, seg=2); m.box((.4, .5, 1.6), (.65, -2.2, 1.5), 'black', .08); m.cyl(.06, 3.0, (0, 3.2, 1.6), 'steel')
    m.part('beam', (0, 0, 4.3)); m.box((.35, 6.2, .45), (0, .2, 4.35), 'yellow', .04); m.prism(arc(2.6, 4.35, 1.2, -50, 50, 8)+[(2.7, 4.35)], .4, (0, 0, 0), 'yellow', 'x', .02); m.box((.6, .9, .6), (0, -2.7, 4.35), 'black', .05); m.pair(lambda s: m.tube([(.25, -2.6, 4.3), (.45, -2.4, 1.8)], .06, 'steel')); m.col((0, 0, 1.5), (2.2, 6, 3)); return m
def oiltank():
    m = Model('oiltank'); m.cyl(9, 9, (0, 0, 4.5), 'white', seg=36); m.lathe([(9.1, 9), (0, 10.4)], 'white', seg=36); [m.cyl(9.08, .12, (0, 0, z), 'concrete', seg=36) for z in (3, 6)]; m.text('OIL (PROBABLY)', 1.7, (0, 9.12, 5.4), 'blue', BAR, .1); m.tube([(9.05*math.cos(a), 9.05*math.sin(a), .5+a*3.2) for a in [i*.22 for i in range(12)]], .12, 'yellow'); m.col((0, 0, 4.5), (15, 15, 9)); return m
def refinery():
    m = Model('refinery'); [m.cyl(r, h, (x, y, h/2), 'corrsilver', seg=16, bevel=.2) for x, y, r, h in ((-6, 0, 1.6, 24), (-1, 2, 1.1, 30), (4, -1, 2.0, 18), (8, 2, .9, 26))]; [m.box((18, 6, .2), (1, 0, z), 'steel') for z in (6, 12)]; [m.tube([(x, 3, 0), (x, 3, 12.5)], .15, 'steel') for x in (-8, -3, 2, 7, 10)]; [m.tube([(-9, y, 3+i*.8), (11, y, 3+i*.8)], .22, c, 8) for i, (y, c) in enumerate(((3.4, 'steel'), (3.8, 'yellow'), (3.4, 'corrsilver')))]; m.cyl(.5, 38, (13, -3, 19), 'steel', seg=10); m.cyl(.35, 2.6, (13, -3, 39.4), 'neonyellow', r2=.02, seg=8); m.cyl(.6, 1.4, (13, -3, 38.6), 'neonred', r2=.3, seg=8); m.col((1, 0, 6), (20, 7, 12)); m.col((13, -3, 6), (1.2, 1.2, 12)); return m
def watertower():
    m = Model('watertower'); [m.tube([(5*math.cos(a), 5*math.sin(a), 0), (4*math.cos(a), 4*math.sin(a), 24)], .3, 'white') for a in [i*math.tau/6+.3 for i in range(6)]]; m.cyl(.8, 24, (0, 0, 12), 'white'); m.lathe([(0, 21), (3, 21.6), (6.4, 24.5), (6.8, 27), (6.8, 30), (4.5, 33), (0, 34.2)], 'white', seg=32, smooth=60); m.text('TULSA', 2.6, (0, 6.75, 28.6), 'blue', BAR, .3); m.text('TULSA', 2.6, (0, -6.75, 28.6), 'blue', BAR, .3, rot=B); m.col((0, 0, 6), (2, 2, 12)); return m
def drivein():
    m = Model('drivein'); m.box((24, 1.0, 12), (0, 0, 9), 'white', .1); m.box((25, .6, 13), (0, -.3, 9), 'blue'); [m.tube([(x, -.6, 0), (x, -.6, 14)], .25, 'steel') for x in (-11, -4, 4, 11)]; [m.tube([(x, -6, 0), (x, -.8, 10)], .2, 'steel') for x in (-11, -4, 4, 11)]; m.text('ADMIRABLE TWIN DRIVE-IN', 1.5, (0, .3, 16.4), 'neonred', LIM, .1, sx=.8); m.box((24, .3, .3), (0, .1, 15.5), 'neonblue'); m.text('TONIGHT: TOW-NADO 2', 1.6, (0, .55, 11), 'black', BAR, .05); m.text('it blows', 1.0, (0, .55, 8.6), 'red', LOB, .05); m.col((0, -1, 6), (25, 3, 12)); return m
def spacecowboy():
    m = Model('spacecowboy'); block(m, 4, 4, 0, .8, 'concrete'); [m.lathe([(.5, 0), (.45, 1.8), (.55, 3.6)], 'blue', (s*.6, 0, .8), seg=14) for s in (-1, 1)]; [m.blob(.5, (s*.6, .3, 1.0), 'leather', (.8, 1.5, .6), 2) for s in (-1, 1)]; m.loft([[(math.cos(a)*w, math.sin(a)*d, z) for a in [i*math.tau/16 for i in range(16)]] for z, w, d in ((4.2, 1.0, .7), (5.4, 1.1, .75), (7, 1.45, .8), (7.6, .5, .5))], 'aluflat', smooth=70); m.blob(.75, (0, 0, 8.4), 'skin', (.9, .95, 1.1), 3); m.pair(lambda s: m.sphere(.09, (.25, .66, 8.55), 'black')); m.box((.5, .1, .1), (0, .68, 8.1), 'mouth', .03); m.lathe([(1.3, .1), (1.35, .05), (.8, 0), (.72, .8), (.4, 1.0), (0, .85)], 'white', (0, 0, 8.9), seg=22); m.tube([(-1.4, 0, 7), (-2.0, .6, 5.8), (-1.2, 1.6, 5.6)], .32, 'aluflat', 10); m.tube([(1.4, 0, 7), (2.0, .6, 5.8), (1.2, 1.6, 5.6)], .32, 'aluflat', 10)
    m.lathe([(0, -2.2), (.55, -2.0), (.6, .8), (.3, 1.9), (0, 2.4)], 'red', (0, 1.9, 5.6), 'x', 16); [m.cyl(.62, .2, (x, 1.9, 5.6), 'white', 'x', 16) for x in (-1.2, .2)]; m.text('BUCK ADAM', .55, (0, 2.03, .4), 'red', LIL, .04); m.col((0, 0, 4), (4, 4, 8)); return m
def centeruniverse():
    m = Model('centeruniverse'); [m.lathe([(r-.5, .04+.004*i), (r, .04+.004*i)], c, seg=36) for i, (r, c) in enumerate(((7, 'brick'), (6, 'bricktan'), (5, 'brick'), (4, 'bricktan'), (3, 'brick'), (2, 'bricktan'), (1, 'concrete')))]; m.cyl(7, .03, (0, 0, .01), 'brick', seg=36); m.loft([[(math.cos(a)*w+x, math.sin(a)*.25-10, z) for a in [i*math.tau/12 for i in range(12)]] for z, w, x in ((0, .9, 0), (6, .7, 0), (13, .5, 0), (15, .5, 0))], 'rust', smooth=60); [m.blob(r, (x, -10, z), 'rust', (1.3, .3, .8), 2) for r, x, z in ((1.6, 0, 16), (1.3, 1.6, 16.6), (1.4, -1.7, 16.4), (1.1, .4, 17.6))]; m.col((0, -10, 4), (2, .8, 8)); return m
# ---- greenery + street furniture
def tree(name, h, r, seed, lm=('leaf', 'leaf2'), kind='round'):
    m = Model(name); rnd = random.Random(seed)
    if kind == 'pine': m.lathe([(.22, 0), (.12, h*.6)], 'bark', seg=8); [m.lathe([(r*(1-i*.22), 0), (r*(.45-i*.10), h*.30), (0, h*.34)], lm[i % 2], (0, 0, h*(.18+i*.2)), seg=9, smooth=30, rot=(rnd.uniform(-3, 3), 0, i*20)) for i in range(4)]
    else:
        m.tube([(0, 0, 0), (rnd.uniform(-.1, .1), .05, h*.25), (rnd.uniform(-.2, .2), 0, h*.55)], .20, 'bark', 8, r1=.10); [m.tube([(0, 0, h*.35), (math.cos(a)*r*.5, math.sin(a)*r*.5, h*.62)], .09, 'bark', 6, r1=.04) for a in (.4, 2.5, 4.4)]
        for i in range(9): a = i*2.4; q = math.sqrt(i/9); m.blob(r*rnd.uniform(.44, .6), (math.cos(a)*r*.55*q, math.sin(a)*r*.55*q, h*(.86-.24*q+rnd.uniform(-.05, .05))), lm[i % 2], (1, 1, .82), 2, .12, seed*9+i, smooth=25)
    m.col((0, 0, 1.5), (.45, .45, 3)); return m
def tree1(): return tree('tree1', 7.5, 2.9, 1)
def tree2(): return tree('tree2', 5.5, 2.1, 2, ('leaf2', 'leaf'))
def tree3(): return tree('tree3', 9.5, 3.4, 3, ('leafdark', 'leaf'))
def tree4(): return tree('tree4', 9, 2.0, 4, ('leafdark', 'leafdark'), 'pine')
def shrub(): m = Model('shrub'); bush(m, 0, 0, .7, 1); bush(m, .7, .2, .5, 2, 'leaf'); return m
def streetlight(): m = Model('streetlight'); m.cyl(.16, .5, (0, 0, .25), 'concrete'); m.cyl(.09, 8, (0, 0, 4), 'darksteel', r2=.06, seg=10); m.tube([(0, 0, 7.9), (0, .8, 8.3), (0, 2.0, 8.3)], .05, 'darksteel'); m.box((.28, .8, .10), (0, 2.2, 8.28), 'darksteel', .03); m.box((.22, .6, .03), (0, 2.2, 8.22), 'neonwhite'); m.col((0, 0, 2), (.25, .25, 4)); return m
def trafficlight():
    m = Model('trafficlight'); m.cyl(.14, 6.4, (0, 0, 3.2), 'darksteel', seg=10); m.tube([(0, 0, 6.1), (7.5, 0, 6.4)], .08, 'darksteel')
    for i, x in enumerate((4.2, 7.2)): m.box((.42, .32, 1.15), (x, .1, 6.2), 'yellow', .03); m.box((.62, .04, 1.35), (x, -.08, 6.2), 'black', .02); [m.cyl(.13, .06, (x, .28, 6.55-j*.35), 'black', 'y', 12) for j in range(3)]
    m.box((.5, .3, .5), (0, .1, 3.0), 'black', .03); m.col((0, 0, 2), (.3, .3, 4)); return m
def stopsign(): m = Model('stopsign'); m.cyl(.035, 2.4, (0, 0, 1.2), 'steel', seg=8); m.cyl(.40, .03, (0, .04, 2.4), 'white', 'y', 8, rot=(0, 22.5, 0)); m.cyl(.37, .03, (0, .055, 2.4), 'red', 'y', 8, rot=(0, 22.5, 0)); m.text('STOP', .24, (0, .075, 2.4), 'white', BAR, .01); return m
def streetsign(): m = Model('streetsign'); m.cyl(.04, 3.2, (0, 0, 1.6), 'steel', seg=8); m.box((1.7, .03, .32), (0, 0, 3.0), 'green', .01); return m
def gantry(): m = Model('gantry'); [m.box((.5, .5, 8), (s*13.5, 0, 4), 'steel', .04) for s in (-1, 1)]; [m.box((27, .12, .12), (0, y, z), 'steel') for y in (-.4, .4) for z in (7.2, 8.2)]; [m.tube([(-13+i*1.3, .4*(-1)**i, 7.2), (-11.7+i*1.3, -.4*(-1)**i, 8.2)], .04, 'steel', 5) for i in range(20)]; [m.box((9.5, .12, 3.4), (s*6, .6, 7.9), 'white', .1) for s in (-1, 1)]; [m.box((9.3, .12, 3.2), (s*6, .62, 7.9), 'green', .1) for s in (-1, 1)]; [m.col((s*13.5, 0, 4), (.6, .6, 8)) for s in (-1, 1)]; return m
def billboard(name, bg, l1, l2, c1, c2, s1=1.8, s2=.9, f1=LIL, extra=None):
    m = Model(name); m.cyl(.45, 9, (0, 0, 4.5), 'steel', seg=14); m.box((13, .5, 5.4), (0, 0, 11.2), 'black', .05)
    for s, r in ((1, F), (-1, B)): m.box((12.6, .1, 5.0), (0, s*.27, 11.2), bg); m.text(l1, s1, (0, s*.34, 12.1), c1, f1, .05, rot=r); m.text(l2, s2, (0, s*.34, 10.1), c2, BAR, .05, rot=r)
    m.box((12.6, 1.4, .1), (0, .3, 8.4), 'steel'); [m.box((.3, .3, .15), (x, 1.3, 8.4), 'neonwhite') for x in (-4, 0, 4)]; m.col((0, 0, 4), (1, 1, 8)); return m
def bb1(): return billboard('bb1', 'neonblue', 'P.E.T.S. TOWING', 'WE ARE NOT A PET STORE. PLEASE.', 'white', 'black')
def bb2(): return billboard('bb2', 'yellow', 'INJURED? BRAD.', 'JUST BRAD. NO LAST NAME. CALL BRAD.', 'black', 'red', 1.7)
def bb3(): return billboard('bb3', 'white', "Joe's Towing", "WE'VE SEEN WORSE. (BARELY.)", 'red', 'black', 2.2, 1.0, LOB)
def bb4(): return billboard('bb4', 'red', 'FIREWORKS', 'OPEN ALL YEAR. ALL 7 FINGERS OF US.', 'neonyellow', 'white', 2.3)
def bb5(): return billboard('bb5', 'green', 'ROAD WORK', 'NEXT 40 YEARS  -  THANK YOU FOR YOUR PATIENCE', 'white', 'white', 2.2, .72)
def bb6(): return billboard('bb6', 'black', 'GARY DROVE HERE', 'DO YOU HAVE COLLISION COVERAGE?', 'orange', 'white', 1.8)
def utilpole(): m = Model('utilpole'); m.cyl(.16, 10, (0, 0, 5), 'wood', seg=8, r2=.12); m.box((2.6, .12, .14), (0, 0, 9.2), 'wood'); m.box((1.8, .12, .14), (0, 0, 8.2), 'wood'); [m.cyl(.05, .18, (x, 0, 9.36), 'copper', seg=6) for x in (-1.2, -.5, .5, 1.2)]; m.cyl(.25, .8, (.38, 0, 7.4), 'steel', seg=12); m.col((0, 0, 2), (.35, .35, 4)); return m
def hydrant(): m = Model('hydrant'); m.lathe([(.18, 0), (.18, .05), (.12, .08), (.12, .5), (.15, .52), (.13, .62), (0, .70)], 'red', seg=14); m.cyl(.06, .4, (0, 0, .42), 'red', 'x', 10); m.cyl(.03, .06, (0, 0, .72), 'yellow'); return m
def mailbox(): m = Model('mailbox'); m.box((.1, .1, 1.0), (0, 0, .5), 'wood'); m.box((.22, .5, .16), (0, .05, 1.06), 'steel', .02); m.cyl(.11, .5, (0, .05, 1.14), 'steel', 'y', 14); m.box((.02, .05, .2), (.13, .0, 1.2), 'red'); return m
def dumpster(): m = Model('dumpster'); m.box((2.2, 1.4, 1.2), (0, 0, .75), 'green', .04, taper=(1, 1.12)); m.box((2.25, 1.65, .06), (0, 0, 1.42), 'black', .02, rot=(4, 0, 0)); m.text('NOT A PARKING SPOT', .18, (0, .76, .9), 'white', BAR, .02); m.col((0, 0, .75), (2.2, 1.5, 1.5)); return m
def cone(): m = Model('cone'); m.box((.40, .40, .035), (0, 0, .018), 'black', .01); m.lathe([(.15, .03), (.03, .70), (0, .70)], 'orange', seg=16); m.lathe([(.108, .25), (.076, .40)], 'reflect', seg=16).data.transform(Matrix.Diagonal((1.04, 1.04, 1, 1))); m.lathe([(.064, .46), (.046, .54)], 'reflect', seg=16).data.transform(Matrix.Diagonal((1.05, 1.05, 1, 1))); return m
def barrel(): m = Model('barrel'); m.cyl(.36, .06, (0, 0, .03), 'black'); [m.cyl(.29-.012*i, .2, (0, 0, .16+i*.2), 'orange' if i % 2 == 0 else 'reflect', seg=18) for i in range(5)]; m.box((.12, .05, .16), (0, 0, 1.12), 'strobeA', .02); return m
def barrier(): m = Model('barrier'); m.prism([(-.32, 0), (.32, 0), (.30, .12), (.12, .35), (.08, .85), (-.08, .85), (-.12, .35), (-.30, .12)], 4, (0, 0, 0), 'concrete', 'x').data.transform(Matrix.Identity(4)); m.col((0, 0, .42), (4, .5, .85)); return m
def guardrail(): m = Model('guardrail'); [m.box((.12, .15, .8), (x, 0, .4), 'steel') for x in (-3, -1, 1, 3)]; m.prism([(.05, .42), (.12, .48), (.12, .56), (.07, .60), (.12, .64), (.12, .72), (.05, .78)], 8, (0, .04, 0), 'corrsilver', 'x'); return m
def bench(): m = Model('bench'); [m.box((1.6, .10, .04), (0, -.15+i*.14, .45), 'wood', .01) for i in range(3)]; [m.box((1.6, .04, .10), (0, -.25, .62+i*.14), 'wood', .01) for i in range(2)]; [m.box((.06, .4, .45), (x, 0, .22), 'black') for x in (-.65, .65)]; m.col((0, 0, .4), (1.6, .5, .8)); return m
def fence(): m = Model('fence'); [m.cyl(.04, 2.2, (x, 0, 1.1), 'steel', seg=6) for x in (-2, 2)]; [m.cyl(.025, 4, (0, 0, z), 'steel', 'x', 6) for z in (.08, 2.15)]; [m.box((.012, .012, 2.9), (-1.9+i*.32, 0, 1.1), 'steel', rot=(0, s*45, 0)) for i in range(0, 0) for s in (-1, 1)]; [m.tube([(-2+i*.5, 0, .1), (-2+i*.5+(.5 if i % 2 else -.5)*0, 0, 2.15)], .008, 'steel', 4) for i in range(9)]; [m.tube([(-2, 0, .1+i*.34), (2, 0, .1+i*.34)], .008, 'steel', 4) for i in range(7)]; m.col((0, 0, 1.1), (4, .1, 2.2)); return m
def portapotty(): m = Model('portapotty'); m.box((1.1, 1.1, 2.1), (0, 0, 1.15), 'blue', .05); m.box((1.2, 1.2, .1), (0, 0, .06), 'black'); m.hexa([(-.6, -.6, 2.2), (.6, -.6, 2.2), (.6, .6, 2.2), (-.6, .6, 2.2), (-.45, -.45, 2.42), (.45, -.45, 2.42), (.45, .45, 2.42), (-.45, .45, 2.42)], 'white', .02); m.box((.82, .04, 1.85), (0, .56, 1.12), 'whale', .02); m.text('OCCUPIED', .13, (0, .60, 1.45), 'red', BAR, .01); m.text("#2'S COMPANY", .15, (0, .60, 1.85), 'white', LIL, .01); return m
def haybale(): m = Model('haybale'); m.cyl(.75, 1.3, (0, 0, .75), 'hay', 'x', 20, .06); m.col((0, 0, .7), (1.3, 1.3, 1.4)); return m
def hubcap(): m = Model('hubcap'); m.lathe([(.26, -.02), (.27, .02), (.22, .04), (.12, .03), (.10, .07), (0, .08)], 'gold', (0, 0, 1.0), 'y', 22); [m.box((.03, .02, .16), (.16*math.sin(a), .05, 1.0+.16*math.cos(a)), 'chrome', .005, rot=(0, math.degrees(a), 0)) for a in [i*math.tau/8 for i in range(8)]]; return m
def spill(): m = Model('spill'); rnd = random.Random(3); [m.blob(rnd.uniform(.08, .15), (rnd.gauss(0, 1.6), rnd.gauss(0, 1.6), .08+max(0, .5-rnd.random())*.5), 'red', (1, 1, 1), 1, 0, i) for i in range(70)]; return m
def cans(): m = Model('cans'); rnd = random.Random(5); [m.cyl(.06, .14, (rnd.gauss(0, 1.5), rnd.gauss(0, 1.5), .07), ('aluflat', 'red', 'neonblue')[i % 3], seg=8, rot=(90*(i % 2), 0, rnd.uniform(0, 180))) for i in range(60)]; return m
def crate(): m = Model('crate'); m.box((.8, .8, .8), (0, 0, .4), 'woodpale', .01); [m.box((.86, .1, .1), (0, s*.38, z), 'wood') for s in (-1, 1) for z in (.06, .74)]; [m.box((.1, .86, .1), (s*.38, 0, z), 'wood') for s in (-1, 1) for z in (.06, .74)]; return m
def pillar(): m = Model('pillar'); m.box((1.4, 1.4, 6.4), (0, 0, 3.2), 'concrete', .15); return m
def grave(): m = Model('sofa'); m.box((2.1, .9, .45), (0, 0, .3), 'plaid', .1, seg=2); m.box((2.1, .28, .9), (0, -.35, .55), 'plaid', .1, seg=2); [m.box((.28, .9, .65), (s*.95, 0, .4), 'plaid', .1, seg=2) for s in (-1, 1)]; m.col((0, 0, .4), (2.1, .9, .8)); return m
def xmastree():
    m = Model('xmastree'); m.cyl(.3, 1.2, (0, 0, .6), 'bark'); [m.lathe([(2.4-i*.42, 0), (.8-i*.14, 1.5), (0, 1.7)], 'leafdark', (0, 0, .9+i*1.05), seg=14, smooth=25) for i in range(5)]; cs = ['neonred', 'neonyellow', 'neonblue', 'neonpink', 'neongreen']
    for i in range(60): q = i/60; a = q*math.tau*7; r = 2.35*(1-q*.92); m.sphere(.09, (math.cos(a)*r, math.sin(a)*r, 1.05+q*5.3), cs[i % 5], seg=8, rings=6)
    m.cyl(.45, .1, (0, 0, 7.0), 'neonyellow', 'y', 5); [m.box((.6, .5, .4), (x, y, .2), c, .02) or m.box((.62, .1, .42), (x, y, .2), 'gold') for x, y, c in ((1.2, 1.4, 'red'), (-1.1, 1.6, 'blue'), (.1, 2.0, 'green'))]; m.col((0, 0, 1.5), (3, 3, 3)); return m

ALL = [house1, house2, house3, trailerhome, gas, burger, diner, motel, strip, warehouse, church, apartments, brownstone, deco1, deco2, deco3, deco4, tower_glass, office1, office2, garage, arena, shop, rival, repairshop,
       driller, whale, hands, prayertower, pumpjack, oiltank, refinery, watertower, drivein, spacecowboy, centeruniverse, shrub, streetlight, trafficlight, stopsign, streetsign, gantry, bb1, bb2, bb3, bb4, bb5, bb6,
       utilpole, hydrant, mailbox, dumpster, cone, barrel, barrier, guardrail, bench, fence, portapotty, haybale, hubcap, spill, cans, crate, pillar, grave, xmastree]
if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--')+1:]; shot = '--shot' in args; args = [a for a in args if a != '--shot']
    CD = os.path.join(HERE, '..', 'game', 'Assets', 'Resources', 'Colliders'); os.makedirs(CD, exist_ok=True)
    part = next((a for a in args if '/' in a), None); fs = ALL
    if part: i, n = map(int, part.split('/')); fs = ALL[i::n]
    elif args: fs = [f for f in ALL if f.__name__ in args]
    for f in fs:
        reset(); PREVIEW[:] = [(.45, .60, .70), (.7, .15, .1)]
        m = f(); m.join(); m.export('World'); json.dump({'boxes': [{'c': b[:3], 's': b[3:]} for b in m.cols]}, open(f'{CD}/{m.name}.json', 'w'))
        if shot:
            D = [o for o in m.out.values() if o.type == 'MESH']; s = max(max(o.dimensions) for o in D); h = max(o.dimensions.z for o in D); studio(f'{os.environ["SHOTS"]}/w_{f.__name__}.png', (0, 0, h*.45), max(2, s*2.0), 32, 14, (400, 300), 45)
