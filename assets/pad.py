#!/usr/bin/env python3
"""Draws the controller icons into JoeSymbols.ttf (U+E001...) and the picture of a controller for the CONTROLLER page.
   python3 assets/pad.py      needs: fonttools, pillow"""
import math, os
from fontTools.ttLib import TTFont
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.reverseContourPen import ReverseContourPen
from fontTools.pens.transformPen import TransformPen
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
D = os.path.dirname(os.path.dirname(os.path.abspath(__file__))) + '/game/Assets/'
F = D + 'Fonts/JoeSymbols.ttf'
font = TTFont(F); lil = TTFont(D + 'Fonts/LilitaOne-Regular.ttf'); gs = lil.getGlyphSet(); cm = lil.getBestCmap()
CY = 350

def poly(p, pts, hole=False):
    a = sum(pts[i][0]*pts[(i+1) % len(pts)][1]-pts[(i+1) % len(pts)][0]*pts[i][1] for i in range(len(pts)))
    if (a > 0) != hole: pts = pts[::-1]           # solid shapes run clockwise in TrueType, holes the other way
    p.moveTo(tuple(map(round, pts[0])))
    for q in pts[1:]: p.lineTo(tuple(map(round, q)))
    p.closePath()
def disk(x, y, r, n=48): return [(x+r*math.cos(i*math.tau/n), y+r*math.sin(i*math.tau/n)) for i in range(n)]
def rrect(x0, y0, x1, y1, r, n=8):
    r = r if isinstance(r, tuple) else (r,)*4; o = []         # corner radii: right top, left top, left bottom, right bottom
    for (cx, cy, a), q in zip(((x1, y1, 0), (x0, y1, 90), (x0, y0, 180), (x1, y0, 270)), r):
        cx += -q if cx == x1 else q; cy += -q if cy == y1 else q
        o += [(cx+q*math.cos(math.radians(a+90*i/n)), cy+q*math.sin(math.radians(a+90*i/n))) for i in range(n+1)]
    return o
def cut(p, s, x, y, h, wide=1):
    """Letters as holes, centred on x, y."""
    k = h/700; adv = sum(gs[cm[ord(c)]].width for c in s)*k*wide; x -= adv/2
    for c in s:
        g = gs[cm[ord(c)]]; b = BoundsPen(gs); g.draw(b); mid = (b.bounds[1]+b.bounds[3])/2
        g.draw(TransformPen(ReverseContourPen(p), (k*wide, 0, 0, k, x, y-mid*k))); x += g.width*k*wide
def plus(cx, cy, r, w): return [(cx-w, cy-r), (cx+w, cy-r), (cx+w, cy-w), (cx+r, cy-w), (cx+r, cy+w), (cx+w, cy+w), (cx+w, cy+r), (cx-w, cy+r), (cx-w, cy+w), (cx-r, cy+w), (cx-r, cy-w), (cx-w, cy-w)]

def face(c):
    def f(p): poly(p, disk(500, CY, 470)); cut(p, c, 500, CY, 560)
    return f
def bumper(s):
    r = (120, 330, 120, 120) if s[0] == 'L' else (330, 120, 120, 120)
    def f(p): poly(p, rrect(20, CY-300, 1180, CY+300, r)); cut(p, s, 600, CY-10, 430)
    return f
def trigger(s):
    r = (150, 430, 130, 130) if s[0] == 'L' else (430, 150, 130, 130)
    def f(p): poly(p, rrect(40, CY-460, 1000, CY+480, r)); cut(p, s, 520, CY-60, 430)
    return f
def stick(s):
    def f(p): poly(p, disk(500, CY, 480)); poly(p, disk(500, CY, 400), True); poly(p, disk(500, CY, 330)); cut(p, s, 500, CY, 400)
    return f
def dpad(*on):
    def f(p):
        poly(p, plus(500, CY, 480, 190)); poly(p, plus(500, CY, 420, 130), True)
        for d in on:
            x, y = {'U': (0, 1), 'D': (0, -1), 'L': (-1, 0), 'R': (1, 0)}[d]; a, b = 420, 95; X, Y = 500, CY
            q = [(b, -b), (b, a), (-b, a), (-b, -b)] if not on[1:] else [(b, 60), (b, a), (-b, a), (-b, 60)]
            poly(p, [(X+u*y+v*x, Y+v*y-u*x) for u, v in q])
    return f
def view(p):
    poly(p, disk(500, CY, 470)); poly(p, rrect(250, CY-60, 590, CY+240, 40), True); poly(p, rrect(310, CY, 530, CY+180, 10)); poly(p, rrect(400, CY-240, 760, CY+70, 40), True); poly(p, rrect(440, CY-200, 720, CY+30, 14))
def menu(p):
    poly(p, disk(500, CY, 470))
    for y in (-190, -45, 100): poly(p, rrect(260, CY+y, 740, CY+y+90, 40), True)
G = [('A', face('A'), 1000), ('B', face('B'), 1000), ('X', face('X'), 1000), ('Y', face('Y'), 1000), ('LB', bumper('LB'), 1200), ('RB', bumper('RB'), 1200), ('LT', trigger('LT'), 1040), ('RT', trigger('RT'), 1040),
     ('LS', stick('L'), 1000), ('RS', stick('R'), 1000), ('UP', dpad('U'), 1000), ('DOWN', dpad('D'), 1000), ('LEFT', dpad('L'), 1000), ('RIGHT', dpad('R'), 1000), ('UD', dpad('U', 'D'), 1000), ('VIEW', view, 1000), ('MENU', menu, 1000)]
order = [g for g in font.getGlyphOrder() if not g.startswith('pad_')]; new = ['pad_'+n for n, _, _ in G]; font.setGlyphOrder(order+new)
for i, (n, f, w) in enumerate(G):
    p = TTGlyphPen(None); f(p); g = p.glyph(); font['glyf'][f'pad_{n}'] = g; g.recalcBounds(font['glyf']); font['hmtx'][f'pad_{n}'] = (w, g.xMin)
    for t in font['cmap'].tables: t.cmap[0xE001+i] = f'pad_{n}'
font.save(F)

# ---------------------------------------------------------------------------- the picture
S = 3; W, H = 900, 600; im = Image.new('RGBA', (W*S, H*S)); d = ImageDraw.Draw(im); sy = lambda *a: ImageFont.truetype(F, *a)
def bez(P, n=40): return [tuple(sum(b*q[k] for b, q in zip(((1-t)**3, 3*t*(1-t)**2, 3*t*t*(1-t), t**3), P))*S for k in (0, 1)) for t in [i/n for i in range(n+1)]]
def mirror(q): return [(W*S-x, y) for x, y in q[::-1]]
def shade(shape, top, bot, line=(12, 15, 20, 255), w=5):
    m = Image.new('L', im.size); ImageDraw.Draw(m).polygon(shape, fill=255); x0, y0, x1, y1 = m.getbbox(); g = Image.new('RGBA', (1, y1-y0)); g.putdata([tuple(int(a+(b-a)*i/(y1-y0)) for a, b in zip(top, bot))+(255,) for i in range(y1-y0)])
    im.paste(g.resize((x1-x0, y1-y0)), (x0, y0), m.crop((x0, y0, x1, y1))); d.line(shape+[shape[0]], fill=line, width=w*S, joint='curve')
trig = bez([(196, 112), (200, 30), (240, 14), (268, 18)])+bez([(268, 18), (316, 24), (326, 70), (328, 112)]); shade(trig, (92, 102, 120), (52, 60, 74)); shade(mirror(trig), (92, 102, 120), (52, 60, 74))
bump = bez([(166, 138), (190, 84), (290, 78), (392, 92)])+bez([(392, 92), (396, 110), (396, 120), (392, 134)]); shade(bump, (120, 132, 152), (70, 80, 98)); shade(mirror(bump), (120, 132, 152), (70, 80, 98))
half = bez([(450, 118), (330, 104), (210, 100), (168, 140)])+bez([(168, 140), (110, 200), (56, 390), (62, 480)])+bez([(62, 480), (68, 580), (150, 590), (200, 520)])+bez([(200, 520), (250, 440), (290, 410), (450, 410)])
shade(half+mirror(half), (58, 67, 84), (28, 34, 45), w=6)
def ci(x, y, r, c, o=None, w=0): d.ellipse([(x-r)*S, (y-r)*S, (x+r)*S, (y+r)*S], fill=c, outline=o, width=w*S)
def glyph(x, y, ch, size, c): d.text((x*S, y*S), ch, font=sy(size*S), fill=c, anchor='mm')
def st(x, y): ci(x, y, 62, (20, 25, 33)); ci(x, y, 50, (74, 84, 102), (12, 15, 20), 4); ci(x, y, 34, (96, 108, 128)); ci(x, y+3, 30, (66, 76, 94))
st(238, 222); st(566, 332)
def pl(x, y, r, w, c): d.polygon([(q[0]*S, q[1]*S) for q in plus(x, y, r, w)], fill=c)
ci(334, 332, 64, (20, 25, 33)); pl(334, 332, 54, 19, (12, 15, 20)); pl(334, 332, 50, 15, (112, 124, 146))
bf = ImageFont.truetype(D+'Fonts/LilitaOne-Regular.ttf', 34*S)
for x, y, c, l in ((662, 270, (108, 190, 69), 'A'), (712, 222, (232, 72, 55), 'B'), (612, 222, (62, 150, 240), 'X'), (662, 174, (255, 201, 51), 'Y')): ci(x, y, 28, (12, 15, 20)); ci(x, y, 24, c); d.text((x*S, y*S), l, font=bf, fill=(20, 24, 31), anchor='mm')
for x in (400, 500): ci(x, 222, 17, (12, 15, 20)); ci(x, 222, 14, (190, 200, 215))
for q in (216, 222, 228): d.line([(492*S, q*S), (508*S, q*S)], fill=(20, 24, 31), width=3*S)
d.rectangle([393*S, 215*S, 402*S, 223*S], outline=(20, 24, 31), width=2*S); d.rectangle([398*S, 220*S, 407*S, 228*S], fill=(190, 200, 215), outline=(20, 24, 31), width=2*S)
# a tow hook where the maker's badge would be
d.arc([432*S, 148*S, 468*S, 184*S], -60, 200, fill=(255, 201, 51), width=7*S); d.line([(450*S, 134*S), (450*S, 150*S), (459*S, 151*S)], fill=(255, 201, 51), width=7*S)
im.resize((W, H), Image.LANCZOS).save(D+'Resources/Art/pad.png'); print('ok', len(G))
