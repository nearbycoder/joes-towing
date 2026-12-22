import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
"""Everything that makes Tulsa look lived in: main-street storefronts, roadside businesses, mid-rises, yards and junk.
usage: ./run.sh city.py [--shot] [i/n | names...]"""
import world as W
from world import *

def rowwin(m, xs, y, z, w, h, side='f', fr='trim', arch=False, lintel='limestone'):
    """Deep-set window with a reveal, sill and lintel (or arch)."""
    sy = 1 if side == 'f' else -1
    for x in xs:
        m.box((w, .05, h), (x, y-sy*.10, z), 'window'); [m.box((.07, .16, h+.1), (x+s*(w/2+.02), y-sy*.02, z), fr) for s in (-1, 1)]; m.box((w+.1, .16, .07), (x, y-sy*.02, z+h/2+.02), fr); m.box((w, .06, .05), (x, y-sy*.06, z), fr); m.box((.045, .06, h), (x, y-sy*.06, z), fr); m.box((w+.34, .26, .12), (x, y+sy*.04, z-h/2-.08), lintel, .02)
        if arch: m.prism([(x+math.cos(a)*(w/2+.22), z+h/2-.02+math.sin(a)*(w*.32+.14)) for a in [i*math.pi/8 for i in range(9)]], .14, (0, y+sy*.02, 0), lintel, 'y')
        else: m.box((w+.34, .14, .24), (x, y+sy*.03, z+h/2+.15), lintel, .015)

def awning(m, x, y, z, w, kind='stripe', a='red', b='white', d=1.5):
    if kind == 'stripe':
        n = max(4, round(w/.55)); q = w/n
        for i in range(n):
            c = a if i % 2 == 0 else b; x0 = x-w/2+i*q; m.hexa([(x0, y, z+.62), (x0+q, y, z+.62), (x0+q, y+d, z), (x0, y+d, z), (x0, y, z+.67), (x0+q, y, z+.67), (x0+q, y+d, z+.05), (x0, y+d, z+.05)], c); m.box((q, .03, .26), (x0+q/2, y+d, z-.10), c)
    elif kind == 'flat':
        m.box((w, d, .16), (x, y+d/2, z+.1), a, .03); m.box((w+.04, .06, .26), (x, y+d, z+.1), b, .02); [m.tube([(x+s*w*.42, y+d-.1, z+.2), (x+s*w*.42, y, z+1.1)], .025, 'darksteel', 6) for s in (-1, 1)]
    elif kind == 'dome':
        n = max(2, round(w/2.4)); q = w/n
        for i in range(n): m.sphere(1, (x-w/2+(i+.5)*q, y+.05, z), a if i % 2 == 0 else b, (q*.48, d*.8, .85), 14, 8)
    elif kind == 'canopy':   # Texaco-style porch on posts
        m.box((w, d*2, .28), (x, y+d, z+.35), 'trim', .04); m.box((w+.1, d*2+.1, .1), (x, y+d, z+.52), a, .02); [m.box((.26, .26, z+.2), (x+s*(w/2-.35), y+d*2-.35, (z+.2)/2), 'trim', .03) for s in (-1, 1)]

def rooftop(m, w, d, z, seed, big=False):
    r = random.Random(seed); n = 1+(w > 9)+(1 if big else 0)
    for i in range(n): ac(m, r.uniform(-w*.32, w*.32), r.uniform(-d*.34, d*.1), z, r.uniform(.85, 1.25))
    for i in range(3): x, y = r.uniform(-w*.4, w*.4), r.uniform(-d*.4, d*.3); m.cyl(.09, .7, (x, y, z+.35), 'steel', seg=8); m.cyl(.15, .10, (x, y, z+.74), 'steel', seg=10, r2=.04)
    x, y = r.uniform(-w*.3, w*.3), -d*.30; m.tube([(x, y, z), (x, y, z+.7), (x+1.6, y, z+.7), (x+1.6, y, z+.1)], .17, 'duct', 8); m.box((.9, .9, .3), (-x*.8, d*.18, z+.15), 'concretedark', .02)
    if r.random() < .5: m.cyl(.02, 2.6, (w*.38, -d*.38, z+1.3), 'steel', seg=5); [m.box((1.0-.2*i, .02, .02), (w*.38, -d*.38, z+1.6+i*.3), 'steel') for i in range(4)]
    else: m.sphere(.42, (w*.36, -d*.36, z+.7), 'sidingwhite', (1, .3, 1), 14, 8, rot=(-30, 0, 30)); m.cyl(.03, .6, (w*.36, -d*.36, z+.3), 'steel', seg=6)

def backside(m, w, d, h, seed):
    r = random.Random(seed+50); y = -d/2; m.box((1.0, .06, 2.1), (-w*.22, y-.02, 1.05), 'steel', .01); m.box((1.3, .8, .08), (-w*.22, y-.4, 2.45), 'corrsilver', rot=(12, 0, 0)); m.box((.32, .16, .5), (w*.14, y-.08, 1.5), 'steel', .02); m.tube([(w*.14, y-.06, 1.7), (w*.14, y-.06, h+.3)], .03, 'steel', 6)
    m.box((.7, .5, .6), (w*.30, y-.25, h*.62), 'corrsilver', .03); m.box((.5, .3, .35), (w*.02, y-.15, .35), 'steel', .03); m.tube([(w*.44, y-.07, h), (w*.44, y-.07, .2), (w*.44, y-.25, .1)], .055, 'trim', 6)
    if r.random() < .6: [m.box((.7, .55, .45), (-w*.36+i*.12, y-.4, .22+i*.45), 'woodpale', .01, rot=(0, 0, r.uniform(-9, 9))) for i in range(2)]
    if h > 6: rowwin(m, [-w*.28, w*.28], y, h*.72, 1.0, 1.3, 'b')

def store(name, w, d, h, wall, title, sub='', tc='neonred', bg='black', aw=('stripe', 'red', 'white'), top='cornice', trim_='limestone', font=LIL, size=.8, upper=None, sign='band', glass='shopwin', arch=False, seed=0, frame='darksteel', extra=None, kick=None):
    """One lot of an old main street. Front face at y = d/2."""
    if h < 6.2: h = max(h, 5.75)
    m = Model(name); y = d/2; g = 3.7; m.box((w, d, h), (0, 0, h/2), wall)
    # shopfront: recessed entry between two display windows
    ew = 1.9; sw = (w-ew-1.0)/2; m.box((w-.5, .08, g-.55), (0, y+.0, (g-.55)/2), 'black')
    for s in (-1, 1):
        cx = s*(ew/2+.12+sw/2); m.box((sw, .06, 2.25), (cx, y+.07, 1.72), glass); m.box((sw, .16, .56), (cx, y+.06, .28), kick or trim_, .02); m.box((sw, .14, .08), (cx, y+.08, 2.88), frame); m.box((sw, .06, .30), (cx, y+.06, 3.07), 'facade' if False else 'shopwin')
        [m.box((.08, .15, 2.7), (cx+q*sw/2, y+.08, 1.75), frame) for q in (-1, 1)]; sw > 3.4 and m.box((.06, .12, 2.3), (cx, y+.09, 1.72), frame)
        m.box((.42, .34, g), (s*(w/2-.20), y+.05, g/2), wall if top != 'deco' else trim_, .02)
    m.box((1.02, .06, 2.1), (0, y+.06, 1.12), 'shopwin'); [m.box((.09, .13, 2.3), (s*.55, y+.08, 1.15), frame) for s in (-1, 1)]; m.box((1.2, .13, .1), (0, y+.08, 2.25), frame); m.box((.9, .04, .05), (0, y+.15, 1.05), 'chrome'); m.box((ew, .06, .6), (0, y+.05, 2.72), 'shopwin'); m.box((1.3, .9, .05), (0, y+.5, .03), 'rubber', .01); m.box((.44, .02, .20), (.0, y+.115, 1.62), 'neonred' if seed % 3 else 'white'); m.text('OPEN' if seed % 3 else 'OPEN-ISH', .13 if seed % 3 else .09, (0, y+.13, 1.62), 'white' if seed % 3 else 'red', BAR, .008)
    if aw: awning(m, 0, y+.1, 2.95 if aw[0] != 'canopy' else 3.2, w-.7, *aw)
    m.box((w, .20, .22), (0, y+.06, 3.62), trim_, .02)
    # sign
    sz = g+.62 if h < 6.2 else g+.55
    if sign == 'band': m.box((w-1.0, .18, 1.05), (0, y+.10, sz), bg, .03); m.box((w-.86, .12, 1.19), (0, y+.06, sz), trim_, .03); m.text(title, size, (0, y+.20, sz+(.12 if sub else 0)), tc, font, .05); sub and m.text(sub, .24, (0, y+.20, sz-.36), 'white', BAR, .02)
    elif sign == 'letters': m.text(title, size*1.15, (0, y+.10, sz), tc, font, .10); sub and m.text(sub, .30, (0, y+.06, sz-.70), 'white', BAR, .02)
    elif sign == 'blade':
        m.box((w-1.0, .14, .9), (0, y+.08, sz), bg, .03); m.text(sub or title, .42, (0, y+.16, sz), 'white', font, .03)
        hh = max(3.6, len(title)*.62); zc = min(h+.4, 3.9+hh/2+.2); x = w/2-.9; m.box((.28, 1.25, hh), (x, y+.95, zc), bg, .08); [m.tube([(x+s*.17, y+.42, zc-hh/2+.1), (x+s*.17, y+.42, zc+hh/2-.1), (x+s*.17, y+1.48, zc+hh/2-.1), (x+s*.17, y+1.48, zc-hh/2+.1)], .03, tc, 5, closed=True) for s in (-1, 1)]
        for i, ch in enumerate(title): [m.text(ch, .56, (x+s*.16, y+.95, zc+hh/2-.45-i*.60), tc, LIL, .03, rot=(90, 0, 90*s)) for s in (1, -1)]
        [m.box((.08, .5, .08), (x, y+.2, zc+q*hh*.35), 'darksteel') for q in (-1, 1)]
    elif sign == 'roof':
        m.box((w*.82, .22, 1.7), (0, y-.5, h+1.35), bg, .06); m.text(title, size*1.2, (0, y-.37, h+1.35+(.2 if sub else 0)), tc, font, .05); sub and m.text(sub, .30, (0, y-.37, h+.80), 'white', BAR, .02); [m.box((.1, .1, 1.2), (s*w*.3, y-.65, h+.5), 'darksteel') for s in (-1, 1)]; [m.tube([(s*w*.3, y-.7, h+1.9), (s*w*.3, y-2.4, h+.1)], .04, 'darksteel', 5) for s in (-1, 1)]
    # upper floor
    if h > 6.2:
        n = upper or max(2, round(w/2.7)); xs = [-w/2+w*(i+.5)/n for i in range(n)]; rowwin(m, xs, y, h*.5+2.15, min(1.25, w/n*.55), 1.9, 'f', 'trim', arch, trim_)
    # top
    if top == 'cornice': m.box((w+.36, .55, .22), (0, y+.10, h-.10), trim_, .04); m.box((w+.18, .34, .5), (0, y+.06, h-.42), trim_, .03); [m.box((.16, .30, .30), (-w/2+.4+i*(w-.8)/max(1, int(w/1.0)), y+.26, h-.42), trim_, .02) for i in range(int(w/1.0)+1)]; m.box((w, .3, .7), (0, y-.15, h+.3), wall); parapet(m, w, d, h-.1, wall, .55)
    elif top == 'step': [m.box((w*q, .36, .55), (0, y-.05, h+.25+i*.5), wall) for i, q in enumerate((1, .62, .30))]; [m.box((w*q+.14, .46, .12), (0, y-.05, h+.55+i*.5), trim_, .02) for i, q in enumerate((1, .62, .30))]; parapet(m, w, d, h-.1, wall, .5)
    elif top == 'deco':
        m.box((w+.1, .4, .6), (0, y, h+.2), trim_, .03)
        for i in range(int(w/.9)+1): x = -w/2+.2+i*(w-.4)/int(w/.9); c = 1-abs(x)/(w/2); m.box((.34, .30, 1.0+c*1.5), (x, y+.08, h+.1+c*.6), trim_, .03); m.prism([(x-.24, h+.62+c*1.35), (x+.24, h+.62+c*1.35), (x, h+1.05+c*1.35)], .22, (0, y+.1, 0), 'teal' if i % 2 else 'gold', 'y')
        parapet(m, w, d, h-.1, wall, .5)
    elif top == 'tile': parapet(m, w, d, h-.1, wall, .6); [m.hexa([(-w/2-.2, y-.3, h+.55), (w/2+.2, y-.3, h+.55), (w/2+.2, y+.85, h-.15), (-w/2-.2, y+.85, h-.15), (-w/2-.2, y-.3, h+.72), (w/2+.2, y-.3, h+.72), (w/2+.2, y+.85, h+.0), (-w/2-.2, y+.85, h+.0)], 'tile')]; [m.box((w*.22, .5, 1.4), (s*w*.36, y-.1, h+.6), wall, .05) for s in (-1, 1)]
    elif top == 'arch': m.prism([(w/2*math.cos(a), h-.1+math.sin(a)*1.5) for a in [i*math.pi/12 for i in range(13)]], .40, (0, y-.12, 0), wall, 'y'); m.tube([(w/2*math.cos(a), y+.10, h-.1+math.sin(a)*1.5) for a in [i*math.pi/12 for i in range(13)]], .12, trim_, 6); parapet(m, w, d, h-.1, wall, .5)
    else: parapet(m, w, d, h-.1, trim_, .5)
    rooftop(m, w, d, h, seed); backside(m, w, d, h, seed)
    if extra: extra(m, w, d, h)
    m.col((0, 0, h/2), (w, d, h)); return m

def x_donut(m, w, d, h):
    z = h+2.2; m.tube([(math.cos(a)*1.1, d/2-.6, z+math.sin(a)*1.1) for a in [i*math.tau/22 for i in range(22)]], .52, 'woodpale', 14, closed=True); m.tube([(math.cos(a)*1.1, d/2-.40, z+math.sin(a)*1.1) for a in [i*math.tau/22 for i in range(22)]], .44, 'neonpink', 12, closed=True); r = random.Random(1)
    for i in range(34): a = r.uniform(0, math.tau); q = 1.1+r.uniform(-.3, .3); m.box((.05, .05, .17), (math.cos(a)*q, d/2+.02, z+math.sin(a)*q), ('neonyellow', 'white', 'neonblue', 'neongreen')[i % 4], .01, rot=(0, r.uniform(0, 180), 0))
def x_guitar(m, w, d, h): z = h+1.9; x = -w*.28; y = d/2-.2; [m.sphere(1, (x+a, y, z+b), 'orange', (r, .22, r), 18, 10) for a, b, r in ((0, -.6, .85), (0, .35, .66))]; m.box((.24, .16, 2.9), (x, y+.05, z+2.0), 'wood', .04); m.box((.46, .16, .7), (x, y+.05, z+3.6), 'black', .06); m.cyl(.26, .06, (x, y+.23, z+.0), 'black', 'y', 16); [m.box((.012, .02, 3.6), (x-.08+i*.05, y+.25, z+1.3), 'chrome') for i in range(4)]
def x_pig(m, w, d, h): z = h+1.15; y = d/2-1.2; m.sphere(1, (0, y, z), 'neonpink', (1.35, .8, .85), 18, 12); m.sphere(.55, (1.35, y, z+.25), 'neonpink'); m.cyl(.24, .2, (1.92, y, z+.2), 'red', 'x', 14); [m.cyl(.16, .7, (a, y+b, z-.85), 'neonpink', seg=8) for a in (-.7, .7) for b in (-.35, .35)]; [m.box((.24, .08, .3), (1.2, y+s*.3, z+.8), 'neonpink', .03, rot=(s*20, 0, 0)) for s in (-1, 1)]; m.box((1.0, .9, .9), (-.2, y, z+.25), 'white', .1); m.sphere(.06, (1.7, y+.3, z+.45), 'black')
def x_tooth(m, w, d, h): pass
def x_cafe(m, w, d, h):
    for x in (-w*.3, w*.3): m.cyl(.38, .04, (x, d/2+1.5, .74), 'chrome', seg=18); m.cyl(.035, .72, (x, d/2+1.5, .37), 'black', seg=8); [chair(m, x+s*.72, d/2+1.5, 90*s) for s in (-1, 1)]
def chair(m, x, y, a): c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); m.box((.4, .4, .04), (x, y, .45), 'red', .01); m.box((.04, .4, .42), (x+.19*s, y, .68), 'red', .01); [m.cyl(.014, .45, (x+i*.17, y+j*.17, .22), 'steel', seg=5) for i in (-1, 1) for j in (-1, 1)]

S = dict(
 st_pawn=lambda: store('st_pawn', 11, 16, 5.2, 'brick', 'PAWN & PRAYER', 'WE BUY GOLD, GUITARS & REGRETS', 'neonyellow', 'black', ('flat', 'darksteel', 'yellow'), 'cornice', seed=1),
 st_donut=lambda: store('st_donut', 9, 14, 4.8, 'stucco', 'DONUT DISTURB', '', 'neonpink', 'cream', ('stripe', 'neonpink', 'white'), 'flat', 'white', LOB, .95, seed=2, extra=x_donut),
 st_watch=lambda: store('st_watch', 8, 15, 8.8, 'brickdark', 'TULSA TIME', 'WATCH REPAIR  -  WE ARE NEVER ON IT', 'gold', 'green', ('stripe', 'green', 'cream'), 'cornice', 'limestone', LIM, .72, arch=True, seed=3),
 st_guitar=lambda: store('st_guitar', 10, 15, 5.6, 'brickpaint', 'FRET NOT', 'GUITARS  /  LESSONS  /  APOLOGIES', 'neonyellow', 'plum', ('flat', 'plum', 'gold'), 'step', 'trim', LIL, .9, seed=4, extra=x_guitar),
 st_bbq=lambda: store('st_bbq', 12, 15, 5.0, 'corr', 'OKIE DOKIE SMOKEY', 'BAR-B-Q SO GOOD THE PIG SAID FINE', 'neonred', 'wood', ('canopy', 'corrsilver', 'white'), 'flat', 'wood', MRK, .85, seed=5, extra=x_pig, kick='wood', frame='wood'),
 st_bail=lambda: store('st_bail', 8, 14, 5.0, 'bricktan', 'BAIL ME OUT', "BONDS  -  WE KNOW WHERE YOU'RE GOING", 'white', 'blue', ('dome', 'blue', 'white'), 'arch', 'limestone', BAR, .85, seed=6),
 st_laundry=lambda: store('st_laundry', 11, 14, 4.8, 'stuccotan', 'SPIN CITY', 'COIN LAUNDRY.  LOSE A SOCK, FIND YOURSELF.', 'neonblue', 'white', ('flat', 'neonblue', 'white'), 'deco', 'sidingwhite', LIL, .9, seed=7),
 st_barber=lambda: store('st_barber', 7.5, 14, 8.4, 'brick', 'SHEAR PANIC', 'HAIR BY LINDA.  LIABILITY BY NOBODY.', 'white', 'red', ('stripe', 'red', 'blue'), 'cornice', 'sidingwhite', LIL, .66, seed=8),
 st_theater=lambda: theater(),
 st_books=lambda: store('st_books', 9, 15, 9.2, 'brickpaint', 'READ OR ELSE', 'USED BOOKS.  SOME ABUSED.', 'gold', 'teal', ('stripe', 'teal', 'cream'), 'cornice', 'terracotta', LIM, .72, arch=True, seed=9, extra=x_cafe),
 st_liquor=lambda: store('st_liquor', 10, 14, 5.0, 'brickpaint', 'LIQUOR', 'LIQUOR? I HARDLY KNOW HER', 'neonred', 'black', ('flat', 'red', 'white'), 'step', 'limestone', LIL, .9, sign='blade', seed=10),
 st_vac=lambda: store('st_vac', 9, 15, 5.4, 'brickdark', 'VACUUMS THAT SUCK', '(IT IS A COMPLIMENT)', 'neongreen', 'black', ('dome', 'green', 'mustard'), 'cornice', 'terracotta', LIL, .62, seed=11),
 st_diner=lambda: store('st_diner', 13, 14, 5.0, 'stucco', 'EAT', 'GRANDMA RUTHLESS CAFE', 'neonyellow', 'red', ('flat', 'red', 'chrome'), 'deco', 'sidingwhite', LIL, .9, sign='blade', seed=12, extra=x_cafe),
 st_antique=lambda: store('st_antique', 12, 17, 9.4, 'brick', 'OLD JUNK $$$', 'NEW JUNK $', 'white', 'green', ('stripe', 'mustard', 'cream'), 'step', 'limestone', LOB, .9, upper=5, seed=13),
 st_taxi=lambda: store('st_taxi', 10, 15, 4.8, 'stuccotan', 'DIVORCE & TACOS', 'WALK-INS WELCOME.  WALK-OUTS TOO.', 'neonred', 'cream', ('stripe', 'orange', 'white'), 'tile', 'stuccotan', LIL, .72, seed=14),
 st_deco=lambda: store('st_deco', 12, 16, 9.8, 'limestone', 'FIRST SECOND BANK', 'OF THIRD STREET', 'gold', 'black', None, 'deco', 'terracotta', LIM, .72, upper=5, seed=15),
 st_empty=lambda: store('st_empty', 9, 14, 5.0, 'brickdark', 'FOR LEASE', 'WAS A BLOCKBUSTER.  THEN A VAPE SHOP.  THEN SAD.', 'white', 'primer', None, 'cornice', 'concretedark', BAR, .8, glass='wood', seed=16),
)
def theater():
    m = store('st_theater', 15, 22, 10.5, 'bricktan', '', '', bg='red', aw=None, top='deco', trim_='terracotta', sign='none', upper=0, seed=17) if False else Model('st_theater'); w, d, h = 15, 22, 10.5; y = d/2
    m.box((w, d, h), (0, 0, h/2), 'bricktan'); m.box((w*.72, .1, 3.0), (0, y+.04, 1.5), 'black'); [m.box((1.5, .08, 2.5), (x, y+.10, 1.3), 'shopwin') for x in (-3.4, -1.7, 1.7, 3.4)]; m.box((1.7, 1.3, 1.1), (0, y+.5, .55), 'red', .08); m.box((1.5, 1.1, 1.3), (0, y+.5, 1.75), 'shopwin'); m.box((1.9, 1.5, .2), (0, y+.5, 2.5), 'gold', .05)
    m.hexa([(-5.6, y, 3.6), (5.6, y, 3.6), (4.4, y+3.2, 3.6), (-4.4, y+3.2, 3.6), (-5.6, y, 5.2), (5.6, y, 5.2), (4.4, y+3.2, 5.2), (-4.4, y+3.2, 5.2)], 'red'); m.box((8.4, .08, 1.15), (0, y+3.24, 4.4), 'neonwhite'); [m.box((8.8, .16, .12), (0, y+3.24, z), 'neonyellow') for z in (3.68, 5.12)]; m.text('TOW DAWGS 2: OFF THE HOOK', .46, (0, y+3.29, 4.66), 'black', BAR, .02); m.text('SOLD OUT  (WE HAVE 9 SEATS)', .36, (0, y+3.29, 4.12), 'red', BAR, .02); r = 0
    for i in range(18): m.sphere(.07, (-4.3+i*.506, y+3.1-((i % 2)*.9), 3.56), 'neonwhite', seg=6, rings=4)
    m.box((1.5, 1.3, 9.0), (0, y+.7, 10.2), 'red', .15); [m.box((.12, .14, 9.2), (s*.72, y+1.38, 10.2), 'neonyellow') for s in (-1, 1)]; [m.text(c, 1.05, (0, y+1.38, 13.5-i*1.12), 'neonwhite', LIM, .06) for i, c in enumerate('CIRCLE*')]; [m.box((1.2-.3*i, 1.0-.25*i, .5), (0, y+.7, 14.9+i*.45), 'gold', .05) for i in range(3)]
    [m.box((.7, .5, h+1.2-abs(x)*.12), (x, y+.12, (h+1.2-abs(x)*.12)/2), 'terracotta', .05) for x in (-7.1, -5.2, 5.2, 7.1)]; [m.box((1.6, .1, 3.0), (x, y+.05, 7.4), 'window') for x in (-3.4, 3.4)]; parapet(m, w, d, h-.1, 'terracotta', .8); rooftop(m, w, d, h, 17, True); backside(m, w, d, h, 17); m.col((0, 0, h/2), (w, d, h)); m.col((0, y+.5, 1.2), (1.7, 1.3, 2.4)); return m

# ---- roadside businesses. Each has a matching pole sign, py_<name>
def lotbox(m, w, d, h, wall, trim_='trim', band=None, seed=0): m.box((w, d, h), (0, 0, h/2), wall); parapet(m, w, d, h, trim_, .7); band and m.box((w+.14, d+.14, .7), (0, 0, h-.55), band, .02); m.box((w+.1, d+.1, .5), (0, 0, .25), 'stone'); rooftop(m, w, d, h, seed, True); m.col((0, 0, h/2), (w, d, h))
def glassfront(m, x0, x1, y, z0, z1, n, fr='trim'):
    q = (x1-x0)/n; [m.box((q-.12, .08, z1-z0), (x0+q*(i+.5), y+.04, (z0+z1)/2), 'shopwin') for i in range(n)]; [m.box((.12, .16, z1-z0+.1), (x0+q*i, y+.05, (z0+z1)/2), fr) for i in range(n+1)]; [m.box((x1-x0+.1, .16, .12), ((x0+x1)/2, y+.05, z), fr) for z in (z0, z1)]
def bz_pharmacy(): m = Model('bz_pharmacy'); lotbox(m, 22, 18, 5.2, 'stuccotan', 'trim', 'red', 1); glassfront(m, -9.5, -2, 9, .5, 3.2, 4); glassfront(m, 2, 9.5, 9, .5, 3.2, 4); m.box((5, 2.2, 6.6), (0, 8.4, 3.3), 'stone'); m.box((2.8, .1, 2.6), (0, 9.52, 1.35), 'shopwin'); m.text('PILLGREENS', .92, (0, 9.54, 5.4), 'neonred', LOB, .08); m.text('ASK US ABOUT THE RASH', .34, (0, 9.52, 4.4), 'white', BAR, .02); m.box((3.0, 4.0, .3), (12.4, -2, 3.2), 'red', .04); [m.box((.3, .3, 3.1), (13.6, y, 1.55), 'stone') for y in (-3.6, -.4)]; m.text('DRIVE-THRU (SLOWLY)', .3, (12.4, .02, 3.2), 'white', BAR, .02); return m
def bz_carwash():
    m = Model('bz_carwash'); m.box((9, 24, 4.6), (0, 0, 2.3), 'sidingwhite'); [m.box((4.2, .3, 3.4), (0, s*11.95, 1.75), 'black') for s in (-1, 1)]; m.prism([(-4.7, 4.5), (4.7, 4.5), (4.7, 5.1), (0, 6.6), (-4.7, 5.1)], 24.6, (0, 0, 0), 'neonblue', 'y'); m.text('SUDS BUNNY', 1.0, (0, 12.35, 5.45), 'white', LIL, .08); [m.box((.5, .3, 3.0), (-1.7+i*.68, 11.7, 1.9), ('red', 'blue', 'yellow')[i % 3], .1) for i in range(6)]
    [m.box((.1, 3.4, 1.9), (s*4.52, -9+i*4.5, 2.2), 'shopwin') for s in (-1, 1) for i in range(5)]
    for i in range(4): x = 8.5; y = -8+i*5; m.box((.6, .6, 1.5), (x, y, .75), 'yellow', .08); m.tube([(x, y, 1.4), (x+.4, y+.3, 1.2), (x+.9, y+.4, .4), (x+.5, y+.8, .1)], .05, 'black', 6); m.cyl(.06, 3, (x+1.6, y+2.3, 1.5), 'steel'); m.box((4.4, 3.8, .12), (x+.3, y, 3.0), 'neonblue', .03)
    [m.sphere(r, (x, 12.6, z), 'white', seg=12, rings=8) for x, z, r in ((-3.4, 6.4, .5), (-2.8, 6.9, .35), (3.2, 6.5, .45), (3.7, 7.1, .28))]; m.col((0, 0, 2.3), (9, 24, 4.6)); return m
def bz_grocery():
    m = Model('bz_grocery'); lotbox(m, 46, 26, 7.0, 'bricktan', 'trim', 'green', 3); glassfront(m, -20, -5, 13, .4, 3.6, 7); glassfront(m, 5, 20, 13, .4, 3.6, 7); m.box((12, 3.4, 9.2), (0, 13, 4.6), 'stuccotan'); m.box((13, 4.0, .5), (0, 13, 9.3), 'green', .05); m.box((7.2, .1, 3.3), (0, 14.74, 1.7), 'shopwin'); m.text("REASONABLE'S", 1.35, (0, 14.72, 6.9), 'neonred', LIL, .10); m.text('PRICES SO REASONABLE WE ARE SCARED', .42, (0, 14.72, 5.4), 'black', BAR, .02); m.box((38, 2.6, .3), (0, 14.2, 4.2), 'green', .04)
    for i in range(6): cart(m, -9.5+i*.32, 14.6, 0)
    [m.box((1.5, .9, 1.9), (x, 13.7, .95), 'neonwhite' if x > 15 else 'red', .04) for x in (14, 16)]; m.text('ICE', .5, (16, 14.17, 1.2), 'blue', LIL, .02); m.text('SODA-ISH', .3, (14, 14.17, 1.3), 'white', LIL, .02); [m.box((.05, 3, 2.4), (s*23.03, -8, 1.2), 'corrsilver') for s in (-1, 1)]; [m.box((3.6, .1, 3.6), (x, -13.04, 1.8), 'corrsilver') for x in (-14, -8)]; m.col((0, 13.5, 4), (12, 3, 9)); return m
def cart(m, x, y, a): m.box((.5, .85, .42), (x, y, .72), 'steel', .02, taper=(.85, .9)); m.box((.5, .06, .05), (x, y-.5, 1.0), 'red', .02); [m.cyl(.05, .05, (x+i*.2, y+j*.35, .05), 'black', 'x', 8) for i in (-1, 1) for j in (-1, 1)]; [m.cyl(.015, .5, (x+i*.2, y+j*.35, .3), 'steel', seg=5) for i in (-1, 1) for j in (-1, 1)]
def bz_lube(): m = Model('bz_lube'); lotbox(m, 20, 12, 5.0, 'sidingwhite', 'mustard', 'red', 4); [m.box((4.2, .1, 3.6), (x, 6.02, 1.85), 'black') for x in (-7, -2.2, 2.6)]; [m.box((4.3, .12, .72), (x, 6.04, 3.31), 'corrsilver') for x in (-7, -2.2, 2.6)]; [m.box((.3, .14, 3.8), (x, 6.05, 1.9), 'yellow') for x in (-9.3, -4.6, .2, 5)]; glassfront(m, 5.6, 9.6, 6, .5, 3, 2); m.text('IFFY LUBE', 1.0, (-2, 6.1, 4.45), 'neonyellow', LIL, .08); m.text('"IT WAS LIKE THAT WHEN WE GOT IT"', .34, (-2, 6.1, 5.35), 'black', BAR, .02); [m.cyl(.34, .24, (9.2, 6.9, .12+i*.24), 'tread', seg=18, bevel=.05) for i in range(4)]; return m
def bz_bank(): m = Model('bz_bank'); lotbox(m, 18, 14, 5.6, 'brick', 'limestone', None, 5); [m.cyl(.36, 4.6, (x, 8.6, 2.3), 'limestone', seg=18) for x in (-5.4, -1.9, 1.9, 5.4)]; m.box((13, 3.2, .5), (0, 8.2, 4.8), 'limestone', .04); m.prism([(-6.8, 5.05), (6.8, 5.05), (0, 7.3)], 3.4, (0, 8.2, 0), 'limestone', 'y'); m.box((13, 3.4, .3), (0, 8.3, .15), 'concrete'); m.box((2.4, .1, 3.0), (0, 7.03, 1.8), 'shopwin'); rowwin(m, [-6.6, -3.8, 3.8, 6.6], 7, 2.2, 1.3, 2.2); m.text('BANK OF OKAY-HOMA', .56, (0, 9.93, 4.8), 'gold', LIM, .04); m.box((11, 7, .4), (15, -1, 4.0), 'limestone', .05); [m.box((.6, .6, 3.8), (x, y, 1.9), 'brick') for x in (11.8, 15, 18.2) for y in (-3, 1)]; [m.box((.7, 1.2, 1.4), (x, -1, .9), 'steel', .1) for x in (13.4, 16.6)]; m.col((15, -1, 4), (11, 7, .4)); return m
def bz_storage():
    m = Model('bz_storage'); 
    for r, y in enumerate((-9, 4)): m.box((36, 6, 3.0), (0, y, 1.5), 'stuccotan'); m.prism([(y-3.3, 3.0), (y+3.3, 3.0), (y, 3.9)], 36.4, (0, 0, 0), 'corrsilver', 'x'); [m.box((2.6, .06, 2.3), (-16+i*3.55, y+s*3.02, 1.15), 'orange') for i in range(10) for s in (-1, 1)]; [m.text(str(100*(r+1)+i), .3, (-16+i*3.55, y+3.05, 2.65), 'black', BAR, .01) for i in range(10)]; m.col((0, y, 1.7), (36, 6, 3.4))
    m.box((6, 5, 3.6), (-14, 11, 1.8), 'brickpaint'); m.box((6.4, 5.4, .3), (-14, 11, 3.7), 'orange', .04); glassfront(m, -16.4, -11.6, 13.5, .6, 2.7, 3); m.text('STORE-MORE JUNK', .42, (-14, 13.72, 3.2), 'black', LIL, .03); m.col((-14, 11, 1.8), (6, 5, 3.6)); return m
def bz_mattress(): m = Model('bz_mattress'); lotbox(m, 20, 16, 5.6, 'stucco', 'blue', 'blue', 6); glassfront(m, -9, 9, 8, .4, 3.4, 8); m.text('MATTRESS FIRMLY', 1.0, (0, 8.1, 4.55), 'white', LIL, .08); m.box((4.6, .1, .9), (-4, 8.12, 5.9), 'red', .02); m.text('GOING OUT OF BUSINESS SINCE 1994', .22, (-4, 8.18, 5.9), 'white', BAR, .02); [m.box((1.5, .28, 2.0), (6+i*.5, 9.2+i*.1, 1.0), 'white', .12, rot=(8, 0, 0)) for i in range(3)]; return m
def bz_urgent(): m = Model('bz_urgent'); lotbox(m, 18, 14, 4.8, 'sidingwhite', 'teal', 'teal', 7); glassfront(m, -8, 8, 7, .5, 3.0, 7); m.box((7, 3, .4), (0, 8.3, 3.7), 'teal', .06); [m.cyl(.16, 3.6, (s*3.1, 9.5, 1.8), 'trim', seg=12) for s in (-1, 1)]; m.text('URGENT-ISH CARE', .72, (0, 9.86, 4.35), 'neonred', LIL, .06); m.box((.4, .1, 1.3), (-7.5, 7.1, 5.4), 'neonred'); m.box((1.3, .1, .4), (-7.5, 7.1, 5.4), 'neonred'); return m
def bz_drivein():
    m = Model('bz_drivein'); m.box((9, 8, 3.8), (0, -2, 1.9), 'sidingwhite'); m.box((10, 9, .5), (0, -2, 4.0), 'red', .08); m.box((8.4, .1, 1.6), (0, 2.03, 2.2), 'shopwin'); m.box((11, 1.4, .4), (0, -2, 4.5), 'neonyellow', .1)
    for s in (-1, 1):
        m.box((16, 5.6, .32), (s*13.2, 1.5, 3.5), 'red', .06); m.box((16.1, 5.7, .1), (s*13.2, 1.5, 3.34), 'neonwhite', .02)
        for i in range(5): x = s*(6.4+i*3.4); m.cyl(.09, 3.4, (x, 3.6, 1.7), 'steel'); m.box((.7, .16, 1.0), (x, 3.75, 1.5), 'yellow', .05); m.box((.56, .06, .5), (x, 3.85, 1.65), 'neonwhite'); m.box((.12, 4.8, .1), (x, 1.5, .06), 'yellow')
    m.text('HYPERSONIC', 1.2, (0, 2.6, 5.4), 'neonblue', LIL, .1, rot=(80, 0, 180)); m.text('DRIVE-IN  -  CARHOPS ON ROCKET SKATES (SORRY)', .32, (0, 2.58, 4.05), 'white', BAR, .02); m.col((0, -2, 2), (9, 8, 4)); return m
def bz_cars():
    m = Model('bz_cars'); m.box((10, 7, 3.4), (0, 0, 1.7), 'sidingwhite'); m.box((11.4, 9.4, .3), (0, .6, 3.5), 'red', .05); glassfront(m, -4.6, 4.6, 3.5, .5, 2.8, 5); m.box((9.4, .3, 1.7), (0, 4.6, 4.6), 'yellow', .06); m.text("BIG EARL'S", .9, (0, 4.78, 4.85), 'red', LIL, .05); m.text('MEDIUM CARS', .5, (0, 4.78, 4.15), 'black', LIL, .03); ac(m, 2, -1.5, 3.6); m.col((0, 0, 1.8), (10, 7, 3.6)); return m
def bz_firework(): m = Model('bz_firework'); [m.hexa([(-7+i*3.5, -4, 3.0), (-3.5+i*3.5, -4, 3.0), (-3.5+i*3.5, 4, 3.0), (-7+i*3.5, 4, 3.0), (-6.2+i*3.5, -.2, 5.2), (-4.3+i*3.5, -.2, 5.2), (-4.3+i*3.5, .2, 5.2), (-6.2+i*3.5, .2, 5.2)], 'red' if i % 2 else 'white') for i in range(4)]; [m.cyl(.06, 3.0, (x, y, 1.5), 'steel', seg=6) for x in (-6.9, 0, 6.9) for y in (-3.9, 3.9)]; [m.box((3.0, 1.0, .9), (-4.6+i*4.6, y, .45), 'woodpale', .02) for i in range(3) for y in (-1.6, 1.8)]; r = random.Random(3); [m.box((.3, .3, r.uniform(.2, .6)), (r.uniform(-5.8, 5.8), (-1.6, 1.8)[i % 2]+r.uniform(-.4, .4), 1.1), ('red', 'neonyellow', 'blue', 'neongreen', 'neonpink')[i % 5], .02) for i in range(46)]; m.box((8, .1, 1.3), (0, 4.1, 3.4), 'neonyellow', .02); m.text('BOOM SHAKA LOTTA FIREWORKS', .42, (0, 4.17, 3.5), 'red', LIL, .03); m.text('NO SMOKING.  WE MEAN IT THIS TIME, RANDY.', .24, (0, 4.17, 3.02), 'black', BAR, .02); m.col((0, .1, .6), (12.4, 4.6, 1.2)); return m
def bz_school():
    m = Model('bz_school'); m.box((40, 12, 7.4), (0, 0, 3.7), 'brick'); m.box((12, 14.5, 8.8), (0, .5, 4.4), 'bricktan'); parapet(m, 40, 12, 7.4, 'limestone', .6); parapet(m, 12, 14.5, 8.8, 'limestone', .7, (0, .5)); [rowwin(m, [s*(7.8+i*2.9) for i in range(5)], 6, z, 1.9, 1.8) for z in (2.0, 5.5) for s in (-1, 1)]; [rowwin(m, [-17+i*3.8 for i in range(10)], -6, z, 1.9, 1.8, 'b') for z in (2.0, 5.5)]; m.box((5, .1, 3.0), (0, 7.78, 1.6), 'shopwin'); m.box((7, 3, .4), (0, 9, 3.6), 'limestone', .05); [m.box((.4, .4, 3.4), (s*3, 10.2, 1.7), 'limestone') for s in (-1, 1)]; m.text('WILL ROGERS-ISH ELEMENTARY', .62, (0, 7.80, 6.6), 'gold', LIM, .05); m.text('HOME OF THE FIGHTING POSSUMS', .4, (0, 7.80, 5.5), 'white', BAR, .03); rooftop(m, 34, 10, 7.4, 8, True); m.col((0, 0, 3.7), (40, 12, 7.4)); m.col((0, .5, 4.4), (12, 14.5, 8.8)); return m
def bz_hotel():
    m = Model('bz_hotel'); m.box((34, 14, 16.5), (0, 0, 8.25), 'stuccotan'); [m.box((4.6, 14.5, 18), (x, 0, 9), 'stucco') for x in (-9, 9)]; m.box((34.4, 14.4, .5), (0, 0, 16.7), 'teal', .05)
    for f in range(5): z = 1.9+f*3.2; [m.box((1.9, .06, 1.7), (-15.6+i*2.6, y, z), 'window') for i in range(13) for y in (7.02, -7.02) if f or y < 0 or abs(-15.6+i*2.6) > 4] if True else 0; [m.box((1.9, .26, .4), (-15.6+i*2.6, 7.1, z-1.15), 'steel', .02) for i in range(13)] if f else None
    [m.box((1.9, .10, 1.7), (x, 7.27, 1.9+f*3.2), 'window') for x in (-10.4, -7.8, 7.8, 10.4) for f in range(5)]; m.box((11, 6.5, .6), (0, 10, 4.2), 'teal', .06); [m.box((.8, .8, 4), (s*4.6, 12.4, 2), 'stone') for s in (-1, 1)]; m.box((7, .1, 2.9), (0, 7.05, 1.5), 'shopwin'); m.text('HOLIDAY OUT', 1.7, (0, 7.12, 14.4), 'neongreen', LOB, .1); m.text('EXPRESSLY', .7, (0, 7.12, 13.1), 'neonblue', BAR, .06); rooftop(m, 30, 12, 16.7, 9, True); m.col((0, 0, 8), (34, 14, 16.5)); return m
def bz_fire(): m = Model('bz_fire'); lotbox(m, 24, 14, 6.2, 'brick', 'limestone', None, 10); [m.box((4.6, .1, 4.4), (x, 7.03, 2.3), 'red') for x in (-7.5, -2)]; [m.box((3.8, .12, .6), (x, 7.05, 3.0), 'shopwin') for x in (-7.5, -2)]; [m.box((.5, .3, 4.9), (x, 7.1, 2.45), 'limestone') for x in (-10.3, -4.75, .8)]; rowwin(m, [4.6, 7.4, 10], 7, 2.2, 1.4, 1.8); m.text('TULSA FIRE  STATION 12-ISH', .72, (-4.7, 7.1, 5.4), 'gold', BAR, .06); m.box((4, 4, 10.5), (9.6, -4.6, 5.25), 'brick'); m.box((4.3, 4.3, .4), (9.6, -4.6, 10.6), 'limestone'); m.col((9.6, -4.6, 5), (4, 4, 10.5)); return m
def bz_laundr(): return S['st_laundry']()
SIGNS = dict(bz_pharmacy=('PILLGREENS', 'FLU SHOTS / RED BOX / REGRET', 'red', 'white', LOB), bz_carwash=('SUDS BUNNY', 'HOP ON IN.  $8-ISH', 'neonblue', 'white', LIL), bz_grocery=("REASONABLE'S", 'EGGS $3.  CHICKEN WHO MADE THEM $5.', 'green', 'white', LIL), bz_lube=('IFFY LUBE', 'OIL CHANGE OR SO', 'red', 'neonyellow', LIL), bz_bank=('BANK OF OKAY', '72 F    ALSO 104 F', 'blue', 'gold', LIM), bz_storage=('STORE-MORE JUNK', 'FIRST MONTH FREE.  THEN FOREVER.', 'orange', 'black', LIL), bz_mattress=('MATTRESS FIRMLY', 'YES WE ARE ON EVERY CORNER', 'blue', 'white', LIL), bz_urgent=('URGENT-ISH', 'WAIT TIME:  YES', 'teal', 'white', LIL), bz_drivein=('HYPERSONIC', 'TOTS.  JUST TOTS.', 'neonblue', 'neonyellow', LIL), bz_cars=("BIG EARL'S", 'NO CREDIT?  NO TEETH?  NO PROBLEM', 'yellow', 'red', LIL), bz_firework=('BOOM', 'BUY 1 GET 6 (PLEASE)', 'red', 'neonyellow', LIL), bz_hotel=('HOLIDAY OUT', 'FREE HBO.  JUST THE ONE EPISODE.', 'green', 'white', LOB), gas=('KWIKTREK', '2.89   2.99   A KIDNEY', 'red', 'white', LIL), burger=('WHADDABURGER', 'OPEN 24 HRS.  HELP.', 'orange', 'white', LIL), diner=('EAT HERE', 'OR WE BOTH STARVE', 'neonblue', 'neonpink', LOB), strip=('SHOPS AT WHATEVER', 'VAPE / TEETH / TACOS', 'sage', 'white', LIL), motel=('MOTEL 66', 'COLOR TV.  ONE COLOR.', 'teal', 'neonred', LOB))
def pylon(k):
    t, sub, bg, tc, f = SIGNS[k]; r = random.Random(k); h = r.choice((5.6, 6.6, 7.8)); m = Model('py_'+k); w = max(3.4, len(t)*.42)
    if r.random() < .5: [m.box((.24, .24, h), (s*w*.28, 0, h/2), 'darksteel', .02) for s in (-1, 1)]
    else: m.box((.5, .5, h), (0, 0, h/2), 'steel', .04)
    m.box((w+.3, .5, 1.9), (0, 0, h+.6), bg, .12, seg=2); [m.text(t, min(.80, (w-.4)/len(t)*1.55), (0, s*.27, h+.65), tc, f, .04, rot=(90, 0, 180 if s > 0 else 0)) for s in (-1, 1)]
    m.box((w, .4, .8), (0, 0, h-.95), 'neonwhite', .04); [m.text(sub, min(.34, w/len(sub)*1.9), (0, s*.22, h-.95), 'black', BAR, .02, rot=(90, 0, 180 if s > 0 else 0)) for s in (-1, 1)]; m.box((1.8, 1.2, .4), (0, 0, .2), 'brick', .03); [bush(m, x, y, .3, i) for i, (x, y) in enumerate(((-1.1, .3), (1.1, -.2), (.6, .7)))]; m.col((0, 0, h/2), (1.0, .6, h)); return m

# ---- downtown
def curtain(m, w, d, z0, z1, mt='facade', loc=(0, 0)): return block(m, w, d, z0, z1, mt, loc)
def retail(m, w, d, h, frame='stone', seed=0):
    r = random.Random(seed); names = ['COFFEE, ANGRY', 'LAWYERS & SONS & THEIR LAWYERS', 'SOUP?', 'TIES', 'OIL MONEY LOUNGE', 'A GYM (EMPTY)', 'FANCY SALAD', 'TULSA WORLD-ISH NEWS', 'THE DECO DECAF', 'SUITS YOU, SIR']; r.shuffle(names); i = 0
    for ax, L, D in (('y', w, d), ('x', d, w)):
        for s in (-1, 1):
            n = max(3, round(L/3.6)); q = L/n; rot = {('y', 1): 180, ('y', -1): 0, ('x', 1): 90, ('x', -1): -90}[(ax, s)]
            for k in range(n+1): p = -L/2+k*q; m.box((.7, .5, h), (p, s*(D/2+.05), h/2) if ax == 'y' else (0, 0, -99), frame, .03) if ax == 'y' else m.box((.5, .7, h), (s*(D/2+.05), p, h/2), frame, .03)
            for k in range(n):
                p = -L/2+(k+.5)*q; sz = (q-.7, .08, h-1.5) if ax == 'y' else (.08, q-.7, h-1.5); pos = (p, s*(D/2+.03), (h-1.5)/2+.35) if ax == 'y' else (s*(D/2+.03), p, (h-1.5)/2+.35); m.box(sz, pos, 'shopwin')
                if k % 3 == 1 and i < len(names): m.text(names[i], min(.5, (q*2.3)/len(names[i])*1.3), (p, s*(D/2+.32), h-.5) if ax == 'y' else (s*(D/2+.32), p, h-.5), 'neonwhite', BAR, .03, rot=(90, 0, rot)); i += 1
def mid(name, w, d, h, wall, style, seed):
    m = Model(name); g = 5.0; retail(m, w, d, g, 'limestone', seed); block(m, w-.1, d-.1, 0, g, 'black'); block(m, w+.5, d+.5, g-.3, g+.3, 'limestone', bevel=.04); fl = 3.5; n = int((h-g)/fl)
    if style == 'punch':
        block(m, w, d, g, h, wall)
        for f in range(n):
            z = g+fl*(f+.5)
            for s, L, ax in ((1, w, 'y'), (-1, w, 'y'), (1, d, 'x'), (-1, d, 'x')):
                k = max(3, round(L/2.7)); D = d if ax == 'y' else w
                for i in range(k): p = -L/2+L*(i+.5)/k; m.box((1.3, .08, 1.9) if ax == 'y' else (.08, 1.3, 1.9), (p, s*(D/2+.01), z) if ax == 'y' else (s*(D/2+.01), p, z), 'window'); m.box((1.6, .16, .14) if ax == 'y' else (.16, 1.6, .14), (p, s*(D/2+.04), z-1.05) if ax == 'y' else (s*(D/2+.04), p, z-1.05), 'limestone')
    elif style == 'band':
        block(m, w-.3, d-.3, g, h, 'facade'); [block(m, w+.1, d+.1, g+f*fl-.55, g+f*fl+.55, wall) for f in range(1, n+1)]
    elif style == 'fins':
        block(m, w-.8, d-.8, g, h, 'facade'); [m.box((.5, .7, h-g), (-w/2+i*w/round(w/2.2), s*(d/2-.2), (h+g)/2), wall) for i in range(round(w/2.2)+1) for s in (-1, 1)]; [m.box((.7, .5, h-g), (s*(w/2-.2), -d/2+i*d/round(d/2.2), (h+g)/2), wall) for i in range(round(d/2.2)+1) for s in (-1, 1)]; block(m, w+.2, d+.2, h-1.6, h+.2, wall)
    parapet(m, w, d, h, 'limestone', 1.0); rooftop(m, w*.8, d*.8, h, seed, True); block(m, w*.34, d*.3, h, h+3.2, 'concretedark', (-w*.1, -d*.12)); m.box((3, 2.2, 2.4), (w*.22, -d*.22, h+1.4), 'corrsilver', .05); [m.cyl(.8, .3, (w*.22+x, -d*.22, h+2.7), 'black', seg=16) for x in (-.7, .7)]
    m.col((0, 0, h/2), (w, d, h)); return m
def mid1(): return mid('mid1', 26, 22, 30, 'brick', 'punch', 21)
def mid2(): return mid('mid2', 24, 24, 44, 'limestone', 'fins', 22)
def mid3(): return mid('mid3', 30, 20, 24, 'stuccotan', 'band', 23)
def mid4(): return mid('mid4', 20, 20, 58, 'terracotta', 'fins', 24)
def mid5(): return mid('mid5', 24, 18, 20, 'brickdark', 'punch', 25)
def tower_bok():
    m = Model('tower_bok'); h = 150; w = 27; retail(m, w, w, 7, 'sidingwhite', 30); block(m, w-1, w-1, 0, h, 'facade'); n = 11; [m.box((.8, .9, h), (-w/2+i*w/n, s*w/2, h/2), 'sidingwhite') for i in range(n+1) for s in (-1, 1)]; [m.box((.9, .8, h), (s*w/2, -w/2+i*w/n, h/2), 'sidingwhite') for i in range(n+1) for s in (-1, 1)]; block(m, w+.9, w+.9, h-5, h+1, 'sidingwhite'); block(m, w+.9, w+.9, 7, 9, 'sidingwhite'); [m.text('B.O.O.K.', 3.0, (0, s*(w/2+.5), h-2.2), 'neonwhite', LIL, .1, rot=(90, 0, 180 if s > 0 else 0)) for s in (-1, 1)]; [m.cyl(.12, 14, (x, 3, h+8), 'steel', r2=.03, seg=6) for x in (-5, 6)]; [m.sphere(.4, (x, 3, h+15), 'neonred') for x in (-5, 6)]; rooftop(m, 20, 20, h+1, 31, True); m.col((0, 0, h/2), (w, w, h)); return m

# ---- trees worth parking under
def leafcards(m, balls, spread, lm, rnd, count, size=1.0):
    """Sprays of leaves on the outside of the canopy (TowWorld.shader cuts the leaf shapes)."""
    bms = {k: bmesh.new() for k in set(lm)}; done = tries = 0
    while done < count and tries < count*12:
        tries += 1; c, q = balls[tries % len(balls)]; d = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(.15, 1))).normalized(); p = c+Vector((d.x*q, d.y*q, d.z*q*spread))*rnd.uniform(.86, 1.12)
        if any((p-c2).length < q2*.72 for c2, q2 in balls if c2 is not c): continue
        done += 1; nn = (d*.8+Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-.4, 1)))*.7).normalized(); a = nn.orthogonal().normalized(); a.rotate(Matrix.Rotation(rnd.uniform(0, 6.28), 3, nn)); b = nn.cross(a); s = size*rnd.uniform(.42, .72); bm = bms[lm[0] if d.z > .1 else lm[2] if d.z < -.3 else lm[1]]
        pts = [p-a*s-b*s, p+a*s-b*s+nn*.18*s, p+a*s+b*s, p-a*s+b*s-nn*.14*s]; bm.faces.new([bm.verts.new(x) for x in pts]); bm.faces.new([bm.verts.new(x-nn*.01) for x in reversed(pts)])
    for k, bm in bms.items(): m.add_bm(bm, k+'c', 180)
def tree(name, h, r, seed, lm, spread=.8, n=13, trunk=.24, low=.42, kind='oak'):
    m = Model(name); rnd = random.Random(seed); top = h*low
    if kind == 'pine':
        m.tube([(0, 0, 0), (.05, 0, h*.5), (0, .05, h*.95)], trunk, 'bark', 7, r1=.05)
        balls = []
        for i in range(9): q = i/8; z = h*(.20+.74*q); rr = r*(1-q*.86); balls += [(Vector((math.cos(a)*rr*.62, math.sin(a)*rr*.62, z)), rr*.55) for a in [i*1.1+k*math.tau/4 for k in range(4 if q < .7 else 2)]]; [m.blob(rr*.52, (math.cos(a)*rr*.52, math.sin(a)*rr*.52, z), lm[(i+j) % 2], (1.15, 1.15, .42), 1, .22, seed*31+i*7+j, smooth=70) for j, a in enumerate([i*1.1+k*math.tau/4 for k in range(4 if q < .7 else 2)])]
        leafcards(m, balls, .45, lm, rnd, 170, 1.0)
    else:
        lean = rnd.uniform(-.3, .3); m.tube([(0, 0, -.1), (.03, .02, .3), (lean*.4, .05, top*.6), (lean, 0, top)], trunk*1.25, 'bark', 8, r1=trunk*.72); m.cyl(trunk*1.9, .4, (0, 0, .08), 'bark', seg=8, r2=trunk*1.1)
        for a in [rnd.uniform(0, 1)+i*math.tau/5 for i in range(5)]: q = rnd.uniform(.45, .75); m.tube([(lean, 0, top*.92), (lean+math.cos(a)*r*q*.5, math.sin(a)*r*q*.5, top+h*.16), (lean+math.cos(a)*r*q, math.sin(a)*r*q, top+h*.30)], trunk*.55, 'bark', 6, r1=.04)
        balls = []
        for i in range(n):
            u = (i+.5)/n; ph = i*2.39996; zz = 1-1.55*u; rad = math.sqrt(max(.05, 1-zz*zz)); q = r*rnd.uniform(.40, .56); c = Vector((lean+math.cos(ph)*rad*r*.66, math.sin(ph)*rad*r*.66, top+(h-top)*(.50+.40*zz))); balls.append((c, q)); m.blob(q*.80, c, lm[2] if zz < .2 else lm[1], (1.05, 1.05, spread), 1, .14, seed*17+i, smooth=80)
        leafcards(m, balls, spread, lm, rnd, int(17*r*r)+30, .62+.13*r)
    m.col((0, 0, 1.5), (trunk*2.2, trunk*2.2, 3)); return m
def tree1(): return tree('tree1', 8.5, 3.6, 1, ('leaf', 'leaf2', 'leafdark'))
def tree2(): return tree('tree2', 6.0, 2.1, 2, ('leaf2', 'leaf', 'leaf'), .95, 9, .13)
def tree3(): return tree('tree3', 11.5, 4.8, 3, ('leafdark', 'leaf', 'leafdark'), .75, 16, .34, .36)
def tree4(): return tree('tree4', 10, 2.6, 4, ('leafdark', 'leafdark', 'leafdark'), kind='pine', trunk=.2)
def tree5(): return tree('tree5', 9.5, 2.5, 5, ('leaf', 'leaf2', 'leaf'), 1.35, 12, .2, .30)
def tree6(): return tree('tree6', 13, 5.6, 6, ('leaf', 'leafdark', 'leafdark'), .68, 18, .42, .38)
def hedge(): m = Model('hedge'); r = random.Random(4); [m.blob(.55, (-1.5+i*.6, r.uniform(-.06, .06), .55), ('leafdark', 'leaf')[i % 2], (1, .85, 1.05), 2, .10, i, smooth=70) for i in range(6)]; m.col((0, 0, .5), (3.4, .8, 1.0)); leafcards(m, [(Vector((-1.5+i*.6, 0, .55)), .56) for i in range(6)], 1.05, ('leafdark', 'leaf', 'leafdark'), r, 80, .5); return m
def weeds():
    m = Model('weeds'); r = random.Random(9)
    for i in range(26): a, q, h = r.uniform(0, math.tau), r.uniform(0, .9), r.uniform(.25, .75); x, y = math.cos(a)*q, math.sin(a)*q; b = r.uniform(0, math.pi); dx, dy = math.cos(b)*.05, math.sin(b)*.05; m.hexa([(x-dx, y-dy, 0), (x+dx, y+dy, 0), (x+dx+.01, y+dy+.01, 0), (x-dx+.01, y-dy+.01, 0), (x+r.uniform(-.2, .2), y+r.uniform(-.2, .2), h), (x+.02, y+.02, h), (x+.03, y+.03, h), (x+.01, y+.03, h)], 'hay' if i % 3 == 0 else 'leaf2')
    return m
def flowers(): m = Model('flowers'); r = random.Random(2); m.box((2.6, .9, .16), (0, 0, .06), 'dirt', .05); [m.tube([(-1.35, -.5, .1), (1.35, -.5, .1), (1.35, .5, .1), (-1.35, .5, .1)], .09, 'stone', 6, closed=True)]; [(m.blob(.13, (x, y, .26), 'leaf', (1, 1, 1), 1, .1, i), m.blob(.075, (x, y, .42), ('red', 'neonyellow', 'neonpink', 'white', 'plum')[i % 5], (1, 1, .7), 1, .1, i)) for i, (x, y) in enumerate([(r.uniform(-1.15, 1.15), r.uniform(-.35, .35)) for _ in range(20)])]; return m

# ---- yards
def fencewood(): m = Model('fencewood'); r = random.Random(1); [m.box((.185, .03, 1.75+r.uniform(-.05, .06)), (-1.9+i*.2, 0, .9), 'fenceold' if r.random() < .3 else 'fencewood', rot=(0, r.uniform(-1.4, 1.4), 0)) for i in range(20)]; [m.box((4, .06, .09), (0, -.05, z), 'fenceold') for z in (.4, 1.4)]; m.box((.1, .1, 1.9), (-2, -.06, .95), 'fenceold'); m.col((0, 0, .9), (4, .12, 1.8)); return m
def fencepicket(): m = Model('fencepicket'); [m.prism([(-1.88+i*.25-.05, .05), (-1.88+i*.25+.05, .05), (-1.88+i*.25+.05, .85), (-1.88+i*.25, .97), (-1.88+i*.25-.05, .85)], .025, (0, 0, 0), 'trim', 'y') for i in range(16)]; [m.box((4, .04, .07), (0, -.03, z), 'trim') for z in (.28, .68)]; m.col((0, 0, .5), (4, .1, 1.0)); return m
def shed(): m = Model('shed'); block(m, 3, 2.6, 0, 2.1, 'siding'); gable(m, 3, 2.6, 2.1, .9, 'shingle', over=.2, wall='siding'); m.box((1.4, .06, 1.8), (0, 1.32, .95), 'trim', .02); m.box((.03, .08, 1.7), (0, 1.34, .95), 'black'); m.col((0, 0, 1.2), (3, 2.6, 2.4)); return m
def pool(): m = Model('pool'); m.cyl(2.7, 1.2, (0, 0, .6), 'whale', seg=26); m.cyl(2.78, .12, (0, 0, 1.2), 'trim', seg=26); m.cyl(2.55, .06, (0, 0, 1.22), 'neonblue', seg=26); [m.cyl(.05, 1.2, (math.cos(a)*2.75, math.sin(a)*2.75, .6), 'trim', seg=6) for a in [i*math.tau/10 for i in range(10)]]; m.tube([(.8+math.cos(a)*.42, .5+math.sin(a)*.42, 1.32) for a in [i*math.tau/12 for i in range(12)]], .15, 'neonpink', 8, closed=True); [m.tube([(s*.25, 2.6, 0), (s*.25, 2.75, 1.5)], .03, 'steel', 6) for s in (-1, 1)]; [m.box((.5, .08, .04), (0, 2.68, .3+i*.35), 'steel') for i in range(4)]; m.col((0, 0, .6), (4.8, 4.8, 1.2)); return m
def trampoline(): m = Model('trampoline'); m.cyl(1.9, .04, (0, 0, .85), 'black', seg=24); m.tube([(math.cos(a)*2, math.sin(a)*2, .85) for a in [i*math.tau/24 for i in range(24)]], .12, 'blue', 6, closed=True); [m.tube([(math.cos(a)*2, math.sin(a)*2, 0), (math.cos(a)*2.05, math.sin(a)*2.05, 2.6)], .035, 'steel', 6) for a in [i*math.tau/6 for i in range(6)]]; m.tube([(math.cos(a)*2.05, math.sin(a)*2.05, 2.6) for a in [i*math.tau/24 for i in range(24)]], .03, 'black', 5, closed=True); m.col((0, 0, .6), (3.4, 3.4, 1.0)); return m
def swingset(): m = Model('swingset'); [m.tube([(s*1.7, q*.9, 0), (s*1.6, 0, 2.2)], .05, 'red', 7) for s in (-1, 1) for q in (-1, 1)]; m.cyl(.05, 3.4, (0, 0, 2.2), 'red', 'x', 8); [(m.box((.45, .2, .04), (x, .1*x, .55), 'blue', .01), [m.tube([(x+q*.2, .1*x, .55), (x+q*.2, 0, 2.2)], .01, 'steel', 4) for q in (-1, 1)]) for x in (-.8, .6)]; m.col((0, 0, 1.1), (3.4, 1.4, 2.2)); return m
def grill(): m = Model('grill'); m.sphere(.32, (0, 0, .82), 'black', (1, 1, .85), 16, 10); m.cyl(.03, .22, (0, 0, 1.12), 'wood'); [m.tube([(0, 0, .7), (math.cos(a)*.34, math.sin(a)*.34, 0)], .018, 'steel', 5) for a in (0, 2.1, 4.2)]; return m
def bins(): m = Model('bins'); [(m.box((.55, .6, .95), (x, 0, .55), c, .04, taper=(1.12, 1.12)), m.box((.66, .72, .08), (x, -.02, 1.07), c, .03, rot=(5, 0, 0)), [m.cyl(.09, .06, (x+q*.24, -.28, .09), 'black', 'x', 10) for q in (-1, 1)]) for x, c in ((-.4, 'sage'), (.4, 'blue'))]; m.blob(.26, (.95, .1, .22), 'black', (1, 1, .9), 2, .12, 3); return m
def flamingo(): m = Model('flamingo'); [(m.sphere(.17, (x, y, .72), 'neonpink', (.75, 1.35, .8), 12, 8), m.tube([(x, y+.18, .76), (x, y+.30, .95), (x, y+.22, 1.13), (x, y+.33, 1.15)], .035, 'neonpink', 6), m.box((.03, .09, .03), (x, y+.40, 1.12), 'black'), [m.cyl(.01, .6, (x+s*.05, y, .3), 'steel', seg=4) for s in (-1, 1)]) for x, y in ((0, 0), (.6, .35), (-.4, .55))]; return m
def gnome(): m = Model('gnome'); m.sphere(.15, (0, 0, .15), 'blue', (1, 1, 1.1)); m.sphere(.09, (0, .02, .35), 'skin'); m.cyl(.11, .30, (0, 0, .52), 'red', r2=.0, seg=12); m.sphere(.09, (0, .07, .28), 'white', (1, .6, 1.3)); return m
def picnic(): m = Model('picnic'); [m.box((1.8, .16, .05), (0, -.34+i*.17, .75), 'wood', .01) for i in range(5)]; [m.box((1.8, .26, .05), (0, s*.75, .45), 'wood', .01) for s in (-1, 1)]; [m.box((.07, 1.7, .08), (x, 0, .42), 'wood') for x in (-.65, .65)]; [m.box((.07, .09, .95), (x, s*.42, .38), 'wood', rot=(s*28, 0, 0)) for x in (-.65, .65) for s in (-1, 1)]; m.col((0, 0, .4), (1.8, 1.6, .8)); return m
def hoop(): m = Model('hoop'); m.box((1.0, .8, .22), (0, -.3, .11), 'black', .05); m.box((.12, .12, 3.0), (0, -.3, 1.5), 'black'); m.box((1.3, .05, .85), (0, .2, 3.0), 'white', .02); m.box((.5, .06, .35), (0, .22, 2.92), 'red'); m.box((.42, .07, .27), (0, .22, 2.92), 'white'); m.box((.08, .5, .08), (0, -.05, 2.9), 'black'); m.tube([(math.cos(a)*.23, .5+math.sin(a)*.23, 2.72) for a in [i*math.tau/14 for i in range(14)]], .015, 'orange', 5, closed=True); m.col((0, -.3, 1.4), (.8, .7, 2.8)); return m
def woodpile(): m = Model('woodpile'); r = random.Random(1); [m.cyl(.11, .5, (-1+i*.23+(.11 if j % 2 else 0), 0, .11+j*.19), 'bark', 'y', 7) for j in range(4) for i in range(9-j % 2)]; m.col((0, 0, .4), (2.2, .5, .8)); return m
def proj(): # the project car every block has
    m = Model('projectcar'); m.box((1.7, 4.2, .5), (0, 0, .75), 'rust', .12, seg=2); m.box((1.5, 2.0, .5), (0, -.2, 1.2), 'primer', .16, seg=2, taper=(.85, .8)); m.box((1.52, 1.5, .3), (0, -.2, 1.22), 'black', .1); [m.box((.4, .4, .25), (x, y, .13), 'concrete') for x in (-.7, .7) for y in (-1.4, 1.4)]; [m.box((.4, .4, .25), (x, y, .38), 'concrete') for x in (-.7, .7) for y in (-1.4, 1.4)]; m.box((1.6, 1.2, .05), (.3, 2.1, 1.5), 'primer', .02, rot=(-55, 0, 4)); m.box((2.2, 1.7, .02), (0, -.7, 1.52), 'whale', .01, rot=(6, 4, 8)); m.col((0, 0, .8), (1.8, 4.4, 1.6)); return m

# ---- street
def decolamp(): m = Model('decolamp'); m.cyl(.24, .5, (0, 0, .25), 'black', seg=8, r2=.16); m.cyl(.08, 3.8, (0, 0, 2.2), 'black', seg=8, r2=.06); m.box((1.3, .08, .08), (0, 0, 4.0), 'black', .02); [(m.sphere(.22, (x, 0, 4.0 if x else 4.5), 'neonwhite', seg=14, rings=10), m.cyl(.10, .08, (x, 0, 3.80 if x else 4.28), 'black', seg=8)) for x in (-.65, 0, .65)]; m.col((0, 0, 1.5), (.3, .3, 3)); return m
def busstop():
    m = Model('busstop'); [m.box((.1, .1, 2.5), (x, y, 1.25), 'darksteel') for x in (-1.9, 1.9) for y in (-.6, .6)]; m.box((4.3, 1.8, .12), (0, .1, 2.55), 'teal', .04); m.box((3.7, .03, 1.6), (0, -.6, 1.4), 'aluflat'); m.box((3.3, .05, 1.3), (0, -.57, 1.4), 'neonwhite'); m.text('LAWYER?', .34, (0, -.53, 1.72), 'red', LIL, .01); m.text('I BARELY KNOW HER.  CALL BRAD.', .17, (0, -.53, 1.36), 'black', BAR, .01); m.text('555-BRAD', .30, (0, -.53, 1.04), 'blue', LIL, .01)
    [m.box((2.8, .10, .04), (0, -.35+i*.13, .48), 'wood', .01) for i in range(3)]; [m.box((.06, .35, .46), (x, -.2, .23), 'black') for x in (-1.2, 1.2)]; m.cyl(.04, 2.9, (2.7, .4, 1.45), 'steel', seg=8); m.box((.5, .04, .6), (2.7, .43, 2.6), 'blue', .02); m.text('BUS', .2, (2.7, .46, 2.68), 'white', BAR, .01); m.text('PROBABLY', .1, (2.7, .46, 2.45), 'white', BAR, .01); trash(m, -2.6, .1); m.col((0, -.6, 1.25), (4, .2, 2.5)); m.col((0, -.2, .3), (2.8, .5, .5)); return m
def trash(m, x, y): m.cyl(.28, .85, (x, y, .43), 'darksteel', seg=14); m.cyl(.30, .06, (x, y, .86), 'black', seg=14); m.sphere(.27, (x, y, .88), 'darksteel', (1, 1, .55), 14, 8)
def trashcan(): m = Model('trashcan'); trash(m, 0, 0); m.box((.18, .12, .05), (.35, .2, .03), 'white', rot=(0, 0, 30)); return m
def newsbox(): m = Model('newsbox'); [(m.box((.48, .42, .75), (x, 0, .72), c, .04), m.box((.38, .03, .36), (x, .21, .86), 'white'), m.box((.05, .3, .36), (x, 0, .18), 'steel'), m.text(t, .09, (x, .235, .96), 'black', BAR, .005)) for x, c, t in ((-.55, 'blue', 'WORLD-ISH'), (0, 'red', 'FREE LIES'), (.55, 'yellow', 'COUPONS'))]; return m
def meter(): m = Model('meter'); m.cyl(.03, 1.15, (0, 0, .57), 'steel', seg=7); m.box((.18, .12, .28), (0, 0, 1.25), 'darksteel', .05, seg=2); m.sphere(.09, (0, 0, 1.42), 'darksteel', (1, .65, 1)); m.box((.10, .02, .06), (0, .065, 1.32), 'red'); return m
def planter(): m = Model('planter'); m.box((1.5, 1.5, .6), (0, 0, .3), 'concrete', .06); m.box((1.25, 1.25, .05), (0, 0, .59), 'dirt'); bush(m, .2, .1, .5, 1); m.blob(.42, (-.25, -.2, .85), 'leaf', (1, 1, .9), 2, .14, 3, smooth=70); m.blob(.5, (.1, .1, 1.0), 'leafdark', (1, 1, .9), 2, .14, 5, smooth=70); [m.blob(.09, (math.cos(i*1.1)*.5, math.sin(i*1.1)*.5, .72), ('neonpink', 'neonyellow')[i % 2], (1, 1, .8), 1) for i in range(6)]; m.col((0, 0, .35), (1.5, 1.5, .7)); return m
def bikerack(): m = Model('bikerack'); [m.tube([(x, -.3, 0), (x, -.3, .8), (x, .3, .8), (x, .3, 0)], .03, 'steel', 6) for x in (-.8, 0, .8)]; x = .1; [m.tube([(x, y+math.cos(a)*.33, .34+math.sin(a)*.33) for a in [i*math.tau/16 for i in range(16)]], .02, 'black', 5, closed=True) for y in (-.52, .52)]; m.tube([(x, -.52, .34), (x, -.12, .36), (x, .30, .80), (x, -.25, .82), (x, -.12, .36)], .02, 'red', 5); m.tube([(x, .52, .34), (x, .32, .95), (x, .45, .98)], .02, 'red', 5); m.box((.1, .22, .05), (x, -.27, .90), 'black', .02); return m
def sigbox(): m = Model('sigbox'); m.box((.9, .6, 1.5), (0, 0, .85), 'aluflat', .04); m.box((1.0, .7, .1), (0, 0, .05), 'concrete'); m.box((.7, .02, 1.2), (0, .31, .85), 'steel', .01); m.text('DANGER: LIGHTNING (INDOOR)', .06, (0, .33, 1.2), 'red', BAR, .004); m.box((.5, .01, .3), (.1, .325, .7), 'neonpink', rot=(0, 0, 0)); m.col((0, 0, .8), (.9, .6, 1.6)); return m
def signpost(name, lines, bg, fg, w=.62, h=.78, z=2.2, sz=.2, f=BAR):
    m = Model(name); m.cyl(.03, z+h/2, (0, 0, (z+h/2)/2), 'steel', seg=7); m.box((w, .03, h), (0, .04, z), bg, .02); m.box((w-.05, .034, h-.05), (0, .042, z), bg); n = len(lines)
    for i, t in enumerate(lines): m.text(t, sz if not isinstance(t, tuple) else t[1], (0, .062, z+h*.5-h*(i+.5)/n), fg, f, .006) if not isinstance(t, tuple) else m.text(t[0], t[1], (0, .062, z+h*.5-h*(i+.5)/n), fg, f, .006)
    return m
def sg_speed(): return signpost('sg_speed', [('SPEED', .15), ('LIMIT', .15), ('35', .40), ('-ISH', .12)], 'white', 'black')
def sg_nopark(): return signpost('sg_nopark', [('NO', .2), ('PARKING', .14), ('JOE WILL', .11), ('COME', .11)], 'white', 'red', .5, .7)
def sg_deer(): return signpost('sg_deer', [('GEESE', .17), ('XING', .17), ('(THEY CHOOSE)', .08)], 'yellow', 'black', .7, .6)
def sg_66(): m = Model('sg_66'); m.cyl(.03, 2.7, (0, 0, 1.35), 'steel', seg=7); m.prism([(-.32, 2.75), (-.36, 2.5), (-.30, 2.2), (0, 1.98), (.30, 2.2), (.36, 2.5), (.32, 2.75), (.16, 2.70), (0, 2.76), (-.16, 2.70)], .03, (0, .04, 0), 'white', 'y'); m.text('OKLAHOMA', .08, (0, .062, 2.63), 'black', BAR, .006); m.text('66', .36, (0, .062, 2.36), 'black', BAR, .006); return m
def sg_hole(): return signpost('sg_hole', [('POTHOLE', .15), ('HISTORICAL', .11), ('LANDMARK', .11), ('EST. 1974', .10)], 'wood', 'white', .8, .7, 1.7)
def flagpole(): m = Model('flagpole'); m.cyl(.45, .3, (0, 0, .15), 'concrete', seg=16); m.cyl(.06, 11, (0, 0, 5.5), 'aluflat', seg=10, r2=.04); m.sphere(.12, (0, 0, 11.05), 'gold'); [m.box((2.6/13*1.0, .012, .125), (.1+2.6/13*(i+.5), 0, 10.7-j*.125), 'flagblue' if i < 5 and j < 7 else 'flagred' if j % 2 == 0 else 'flagwhite') for i in range(13) for j in range(13)]; [m.box((.17, .012, 1.3), (.1+.17*(i+.5), 0, 8.0), 'flagsky') for i in range(13)]; m.cyl(.34, .016, (1.2, 0, 8.0), 'flagwhite', 'y', 14); m.col((0, 0, 2), (.3, .3, 4)); return m
def tubeman(): m = Model('tubeman'); m.cyl(.45, .5, (0, 0, .25), 'black', seg=14); m.lathe([(.30, .45), (.32, 1.5), (.30, 2.5), (.33, 3.5), (.34, 4.6), (.28, 4.9), (.05, 4.95)], 'wacky', seg=12); [m.tube([(s*.28, 0, 3.5), (s*.9, 0, 3.9), (s*1.5, 0, 3.7), (s*2.0, 0, 4.1)], .16, 'wacky', 8, r1=.12) for s in (-1, 1)]; [m.sphere(.09, (s*.13, .28, 4.45), 'wackyface', (1, .5, 1.3)) for s in (-1, 1)]; m.box((.34, .08, .10), (0, .32, 4.12), 'wackyface', .02); [m.box((.05, .02, .5), (math.cos(i*.9)*.12, math.sin(i*.9)*.12, 5.15), 'wackyface') for i in range(7)]; m.box((.9, .02, .3), (0, .47, .3), 'yellow'); m.text('SALE?', .22, (0, .50, .3), 'black', LIL, .01); return m
def pennants():   # 12 m of car-lot flags
    m = Model('pennants'); [m.cyl(.05, 4.2, (x, 0, 2.1), 'steel', seg=6) for x in (-6, 6)]; f = lambda x: 4.1-1.0*(1-(x/6)**2); m.tube([(x, 0, f(x)) for x in [-6+i for i in range(13)]], .012, 'white', 4); [m.prism([(x-.14, f(x)), (x+.14, f(x)), (x, f(x)-.36)], .012, (0, 0, 0), ('red', 'yellow', 'blue', 'white', 'green')[i % 5], 'y') for i, x in enumerate([-5.8+i*.4 for i in range(30)])]; return m
def container(): m = Model('container'); m.box((2.44, 12, 2.6), (0, 0, 1.4), 'corr', .02); [m.box((.14, .14, 2.7), (x, y, 1.4), 'corr') for x in (-1.2, 1.2) for y in (-5.95, 5.95)]; [m.cyl(.025, 2.4, (x, 6.05, 1.4), 'steel', seg=6) for x in (-.8, -.35, .35, .8)]; m.text('DEFINITELY LEGAL FREIGHT', .5, (1.24, 0, 1.5), 'white', BAR, .01, rot=(90, 0, 90)); m.text('DEFINITELY LEGAL FREIGHT', .5, (-1.24, 0, 1.5), 'white', BAR, .01, rot=(90, 0, -90)); m.col((0, 0, 1.35), (2.44, 12, 2.7)); return m
def pipes(): m = Model('pipes'); [m.cyl(.30, 9, (-1.6+i*.64+j*.32, 0, .42+j*.54), 'rust' if (i+j) % 3 else 'steel', 'y', 12) for j in range(4) for i in range(6-j)]; [m.box((4.4, .2, .14), (0, y, .07), 'wood') for y in (-3, 3)]; m.col((0, 0, 1), (4, 9, 2)); return m
def tires(): m = Model('tires'); r = random.Random(4); [m.cyl(.33, .22, (x+r.uniform(-.05, .05), y, .12+i*.23), 'tread', seg=16, bevel=.05) for x, y, n in ((0, 0, 5), (.72, .1, 3), (.3, .7, 4)) for i in range(n)]; m.cyl(.33, .22, (-.6, .4, .33), 'tread', 'x', 16, .05, rot=(0, 14, 0)); m.col((.2, .2, .5), (1.4, 1.3, 1.0)); return m
def pallets(): m = Model('pallets'); r = random.Random(4); [[m.box((1.2, .12, .02), (0, -.5+i*.25, .14+k*.15), 'woodpale') for i in range(5)] and [m.box((.09, 1.1, .1), (x, 0, .08+k*.15), 'wood') for x in (-.5, 0, .5)] for k in range(6)]; m.col((0, 0, .45), (1.2, 1.1, .9)); return m
def manhole(): m = Model('manhole'); m.cyl(.42, .03, (0, 0, .012), 'concretedark', seg=22); m.cyl(.36, .03, (0, 0, .018), 'darksteel', seg=22); [m.box((.5-.1*abs(i), .03, .012), (0, i*.1, .036), 'steel') for i in range(-2, 3)]; return m
def vending(): m = Model('vending'); m.box((1.0, .85, 1.85), (0, 0, .93), 'red', .04); m.box((.7, .04, 1.5), (-.1, .42, 1.05), 'neonwhite'); [m.box((.09, .05, .16), (-.36+i*.13, .44, .5+j*.26), ('red', 'green', 'orange', 'blue')[(i+j) % 4]) for i in range(5) for j in range(5)]; m.text('POP', .2, (-.1, .45, 1.72), 'red', LIL, .01); m.box((.14, .04, .3), (.38, .43, 1.1), 'black'); m.col((0, 0, .9), (1, .85, 1.8)); return m
def mural(name, bg, big, small, c1, c2, art):
    m = Model(name); m.box((11, .06, 4.0), (0, 0, 2.3), bg); art(m); m.text(big, 1.55, (0, .05, 2.7), c1, LIL, .015); m.text(small, .48, (0, .05, 1.0), c2, BAR, .012); return m
def rays(m): [m.prism([(0, .4), (math.cos(a)*5.2, .4+math.sin(a)*3.8), (math.cos(a+.13)*5.2, .4+math.sin(a+.13)*3.8)], .02, (0, .03, 0), ('mustard', 'orange', 'red')[i % 3], 'y') for i, a in enumerate([.25+i*.3 for i in range(9)])]
def mu1(): return mural('mu1', 'teal', 'TULSA', 'CITY OF PRETTY GOOD ROADS (COMING SOON)', 'cream', 'white', rays)
def mu2(): return mural('mu2', 'cream', 'ROUTE 66', "YOU'RE GOING THE WRONG WAY", 'red', 'black', lambda m: [m.box((11, .01, .3), (0, .035, 3.9+i*-.0), 'black')] + [m.box((.9, .02, .12), (-4.5+i*1.8, .045, 3.9), 'yellow') for i in range(6)])
def mu3(): return mural('mu3', 'plum', 'BE NICE', 'OR BE TOWED', 'neonyellow', 'neonpink', lambda m: [m.cyl(.28+.12*(i % 3), .02, (-5+i*.92, .035, .75+(i*37 % 11)*.3), ('orange', 'teal', 'mustard')[i % 3], 'y', 14) for i in range(12)])

TREES = [tree1, tree2, tree3, tree4, tree5, tree6]
ALL = [lambda k=k: S[k]() for k in S] + [bz_pharmacy, bz_carwash, bz_grocery, bz_lube, bz_bank, bz_storage, bz_mattress, bz_urgent, bz_drivein, bz_cars, bz_firework, bz_school, bz_hotel, bz_fire] + [lambda k=k: pylon(k) for k in SIGNS] + [mid1, mid2, mid3, mid4, mid5, tower_bok] + TREES + [hedge, weeds, flowers, fencewood, fencepicket, shed, pool, trampoline, swingset, grill, bins, flamingo, gnome, picnic, hoop, woodpile, proj, decolamp, busstop, trashcan, newsbox, meter, planter, bikerack, sigbox, sg_speed, sg_nopark, sg_deer, sg_66, sg_hole, flagpole, tubeman, pennants, container, pipes, tires, pallets, manhole, vending, mu1, mu2, mu3]
NAMES = list(S) + [f.__name__ for f in (bz_pharmacy, bz_carwash, bz_grocery, bz_lube, bz_bank, bz_storage, bz_mattress, bz_urgent, bz_drivein, bz_cars, bz_firework, bz_school, bz_hotel, bz_fire)] + ['py_'+k for k in SIGNS] + ['mid1', 'mid2', 'mid3', 'mid4', 'mid5', 'tower_bok'] + [f.__name__ for f in ALL[-(len(ALL)-len(S)-len(SIGNS)-20):]]
if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--')+1:]; shot = '--shot' in args; args = [a for a in args if a != '--shot']
    CD = os.path.join(HERE, '..', 'game', 'Assets', 'Resources', 'Colliders'); part = next((a for a in args if '/' in a), None); jobs = list(zip(NAMES, ALL))
    if part: i, n = map(int, part.split('/')); jobs = jobs[i::n]
    elif args: jobs = [j for j in jobs if any(j[0].startswith(a) for a in args)]
    for k, f in jobs:
        reset(); PREVIEW[:] = [(.45, .60, .70), (.7, .15, .1)]
        m = f(); m.join(); m.export('World'); json.dump({'boxes': [{'c': b[:3], 's': b[3:]} for b in m.cols]}, open(f'{CD}/{m.name}.json', 'w'))
        if shot:
            D = [o for o in m.out.values() if o.type == 'MESH']; s = max(max(o.dimensions) for o in D); h = max(o.dimensions.z for o in D); studio(f'{os.environ["SHOTS"]}/w_{m.name}.png', (0, 0, h*.45), max(2, s*2.0), 32, 14, (400, 300), 45)
