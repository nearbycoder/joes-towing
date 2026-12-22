#!/usr/bin/env python3
"""Paints the loading screens from the layers blender/posters.py left in builds/posters: flat colour, light, ink.
Hard steps of light, cool shadows, a coloured edge, solid blacks and a pen line, with a brush dragged over all of it.   python3 assets/posters.py [names]"""
import numpy as np, os, sys
from PIL import Image, ImageFilter, ImageDraw
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); IN = f'{D}/builds/posters/'; ART = f'{D}/game/Assets/Resources/Art/'; WEB = f'{D}/game/Assets/WebGLTemplates/Joe/'
hexc = lambda s: np.array([int(s[i:i+2], 16)/255 for i in (1, 3, 5)]); lerp = lambda a, b, t: a+(b-a)*t; ss = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a), 0, 1)); lum = lambda c: c[..., 0]*.3+c[..., 1]*.59+c[..., 2]*.11
def load(n): return np.asarray(Image.open(IN+n+'.png').convert('RGBA')).astype(np.float32)/255
def blur(a, r):
    k = max(1, round(r)); n = 2*k+1
    for _ in range(2):
        for ax in (0, 1): p = np.pad(a, [(k+1, k) if i == ax else (0, 0) for i in range(2)], 'edge').cumsum(ax, dtype=np.float64); a = ((np.take(p, range(n, p.shape[ax]), ax)-np.take(p, range(p.shape[ax]-n), ax))/n).astype(np.float32)
    return a
def noise(h, w, cell, seed=1, oct=3, stretch=(1, 1)):
    r = np.random.default_rng(seed); o = np.zeros((h, w), np.float32); amp = 1; tot = 0
    for i in range(oct):
        c = max(2, cell/2**i); g = r.random((int(h/c/stretch[1])+3, int(w/c/stretch[0])+3)).astype(np.float32); o += amp*np.asarray(Image.fromarray(g).resize((int(g.shape[1]*c*stretch[0]), int(g.shape[0]*c*stretch[1])), Image.BICUBIC), np.float32)[:h, :w]; tot += amp; amp *= .5
    return o/tot
def brush(c, r):
    """Kuwahara filter: every spot takes the calmest of its four neighbourhoods, which is what a wide flat brush does."""
    def box(a): s = np.pad(a, ((1, 0), (1, 0))+((0, 0),)*(a.ndim-2)).cumsum(0, dtype=np.float64).cumsum(1); return ((s[r:, r:]-s[:-r, r:]-s[r:, :-r]+s[:-r, :-r])/(r*r)).astype(np.float32)
    p = np.pad(c, ((r-1, r-1), (r-1, r-1), (0, 0)), 'edge'); L = lum(p); m = box(p); v = box(L*L)-box(L)**2; h, w = c.shape[:2]; k = r-1; V = np.stack([v[y:y+h, x:x+w] for y in (0, k) for x in (0, k)]); M = np.stack([m[y:y+h, x:x+w] for y in (0, k) for x in (0, k)]); i = V.argmin(0); return np.take_along_axis(M, i[None, ..., None], 0)[0]
def paint(n, P, far=0):
    """far > 0 pushes the whole thing back into the air."""
    col, li, rim, ink = load(n+'_colour'), load(n+'_light'), load(n+'_rim'), load(n+'_ink'); a = col[..., 3]; h, w = a.shape; L = lum(li[..., :3])*a+(1-a)*.4; R = lum(rim[..., :3]); c = col[..., :3]
    k = h/1500; wob = (noise(h, w, 90*k, 3)-.5)*.16+(noise(h, w, 9*k, 4, 2, (3, 1))-.5)*.10; calm = blur(L, 3*k); L = blur(L, 1.2*k)+wob; g = lum(c)[..., None]; c = np.clip(g+(c-g)*P.get('sat', 1.18), 0, 1)
    s1, s2, s3 = ss(.17, .20, L)[..., None], ss(.44, .48, L)[..., None], ss(.74, .78, L)[..., None]; sh, mid, hot = hexc(P['shade']), hexc(P['mid']), hexc(P['hot'])
    dark = c*sh*.42+sh*.055; half = c*lerp(np.ones(3), mid, .5)*.72+sh*.05; lit = np.clip(c*hexc(P['lit'])*1.12, 0, 1); top = np.clip(lerp(lit, hot, .34)+.03, 0, 1); o = lerp(lerp(lerp(dark, half, s1), lit, s2), top, s3)
    o = lerp(o, np.clip(c*.35+hexc(P['rim'])*.95, 0, 1), (ss(.30, .36, blur(R, .8*k)+wob*.7)*.92)[..., None]); o = lerp(o, sh*.10, ((1-ss(.035, .06, calm))*.75)[..., None])
    o = brush(o.astype(np.float32), max(2, round(4*k))); o = np.clip(o*(1+(noise(h, w, 5*k, 8, 2, (6, 1))-.5)[..., None]*.10), 0, 1)
    if far: o = lerp(o, hexc(P['haze']), far)
    ia = lum(ink[..., :3])*ink[..., 3]; ia = np.clip(blur(ia, .5*k)*1.5, 0, 1); o = lerp(o, lerp(sh*.09, hexc(P['haze']), far*.8), (ia*(1-far*.5))[..., None]); return np.dstack([o, np.clip(np.maximum(a, ia), 0, 1)]).astype(np.float32)
def over(b, t): a = t[..., 3:]; b[..., :3] = b[..., :3]*(1-a)+t[..., :3]*a; return b
def sky(w, h, P):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32); y /= h; x /= w; st = [hexc(c) for c in P['sky']]; wob = (noise(h, w, 260, 5, 3, (3, 1))-.5)*.10; t = np.clip((y+wob)/P.get('horizon', .78), 0, .9999)*(len(st)-1); i = t.astype(int); f = (t-i)[..., None]; f = lerp(f, np.round(f*3)/3, .65); S = np.array(st); o = S[i]*(1-f)+S[i+1]*f
    sx, sy = P.get('sun', (.6, .6)); d = np.hypot((x-sx)*w/h, y-sy); ang = np.arctan2(y-sy, (x-sx)*w/h)
    if P.get('rays', 0): r = ss(-.05, .05, np.sin(ang*P.get('nrays', 15)+.4)+(noise(h, w, 50, 9)-.5)*.3); o = lerp(o, hexc(P['ray']), (r*P['rays']*ss(1.5, .1, d))[..., None])
    if P.get('disc', 0): o = lerp(o, hexc(P['disccol']), ss(P['disc']+.003, P['disc'], d+(noise(h, w, 40, 6)-.5)*.006)[..., None]); o = lerp(o, hexc(P['disccol']), (.35*ss(P['disc']*2.6, P['disc'], d))[..., None])
    if P.get('cloud'):
        for j, (seed, cut, sc) in enumerate(((11, .56, 210), (17, .585, 120))): n = noise(h, w, sc*h/1296, seed, 4, (3.4, 1))-abs(y-.38)*.22; up = np.pad(n, ((9, 0), (0, 0)), 'edge')[:h]; o = lerp(o, hexc(P['cloud'][0]), (ss(cut, cut+.02, n)*.9)[..., None]); o = lerp(o, hexc(P['cloud'][1]), (ss(cut+.0, cut+.03, n)*ss(.004, .02, n-up+.006)*.9)[..., None])
    if P.get('stars'): r = np.random.default_rng(2); im = Image.new('F', (w, h)); dr = ImageDraw.Draw(im); [dr.ellipse((a-z, b-z, a+z, b+z), fill=q) for a, b, z, q in zip(r.random(260)*w, r.random(260)**1.4*h*.7, r.random(260)*2+.6, r.random(260))]; o = np.clip(o+np.asarray(im)[..., None]*.9, 0, 1)
    o = brush(o.astype(np.float32), 7); return np.clip(o*(1+(noise(h, w, 7, 21, 2, (7, 1))-.5)[..., None]*.10), 0, 1).astype(np.float32)
def ground(b, P):
    """A road running away to the horizon."""
    if not P.get('ground'): return b
    h, w = b.shape[:2]; y, x = np.mgrid[0:h, 0:w].astype(np.float32); y /= h; x = (x/w-P.get('vp', .55))*w/h; H = P.get('hz', .88); d = np.maximum(y-H, 1e-4); near = ss(0, 1-H, d); g = lerp(hexc(P['ground'][0]), hexc(P['ground'][1]), near[..., None]); u = x/d; ln = P.get('lanes', (-9, -2.6, 3.4)); m = np.zeros_like(y)
    for i, l in enumerate(ln): m = np.maximum(m, (abs(u-l) < .13)*((np.sin(1.1/d*2.2) > -.1) if i == 1 else 1))
    m = blur(m.astype(np.float32), 1); g = lerp(g, hexc(P['ground'][2]), (m*.85)[..., None]); g = g*(1+(noise(h, w, 26*h/1296, 31, 3, (9, 1))-.5)[..., None]*.5); a = ss(H-.001, H+.001, y+(noise(h, w, 60, 33)-.5)*.004)[..., None]; return (b*(1-a)+g*a).astype(np.float32)
def finish(c, P):
    h, w = c.shape[:2]; y, x = np.mgrid[0:h, 0:w]; v = np.hypot((x/w-.5)*1.1, y/h-.5); c = c*(1-ss(.35, .85, v)*.45)[..., None]; return np.clip(c+(np.random.default_rng(5).random((h, w))-.5)[..., None]*.022, 0, 1)
BASE = dict(shade='#2b2a66', mid='#ffd9b0', lit='#fff0d6', hot='#fff3c4', rim='#ff8a3c', haze='#ff9a5c', sky=('#1d2b64', '#7b3f7d', '#ee6a4c', '#ffc45e'), sun=(.62, .62), rays=.35, ray='#ffd98a', disc=.13, disccol='#fff0b8', cloud=('#8a4578', '#ff9f6b'))
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'posters_look.py')).read())
def save(a, p, w, **k): im = Image.fromarray((a*255+.5).astype('uint8')); im = im.resize((w, round(im.height*w/im.width)), Image.LANCZOS); im.save(p, **k); return im
def make(n):
    P = {**BASE, **LOOK[n]}; layers = P.get('layers', ['bg']); b0 = load(f'{n}_{layers[-1]}_colour'); h, w = b0.shape[:2]; b = sky(w, h, P)
    for i, l in enumerate(layers):
        if i == len(layers)-1: b = ground(b, P)
        b = over(b, paint(f'{n}_{l}', P, P.get('far', (0,))[min(i, len(P.get('far', (0,)))-1)]))
    if 'extra' in P: b = P['extra'](b, P)
    f = paint(n, P); A = IN+'out/'; os.makedirs(A, exist_ok=True); save(finish(b, P), f'{A}{n}_bg.png', w); save(f, f'{A}{n}_fg.png', f.shape[1]); preview(n); ship(n)
def ship(n):
    """Once for the game and once, smaller, for the web page the browser version loads in."""
    L = f'{D}/game/Assets/Resources/Load/'; W = WEB+'load/'; os.makedirs(L, exist_ok=True); os.makedirs(W, exist_ok=True); b = Image.open(f'{IN}out/{n}_bg.png').convert('RGB'); f = Image.open(f'{IN}out/{n}_fg.png')
    b.resize((1920, 1080), Image.LANCZOS).save(f'{L}{n}_bg.jpg', quality=88); f.resize((1040, 1200), Image.LANCZOS).save(f'{L}{n}_fg.png', optimize=True); b.resize((1600, 900), Image.LANCZOS).save(f'{W}{n}_bg.webp', quality=74, method=6); f.resize((832, 960), Image.LANCZOS).save(f'{W}{n}_fg.webp', quality=80, method=6)
def preview(n):
    b = Image.open(f'{IN}out/{n}_bg.png').convert('RGBA'); f = Image.open(f'{IN}out/{n}_fg.png'); W, H = 1280, 720; b = b.resize((W, round(b.height*W/b.width)), Image.LANCZOS).crop((0, 0, W, H)); s = H*1.06/f.height; f = f.resize((round(f.width*s), round(f.height*s)), Image.LANCZOS); x = LOOK[n].get('x', .27); b.alpha_composite(f, (max(0, round(W*x-f.width/2)), H-f.height+round(H*.06)) if 0 else (max(0, round(W*x-f.width/2)), 0), (0, 0)) if f.height <= H else b.alpha_composite(f.crop((0, 0, f.width, H)), (max(0, round(W*x-f.width/2)), 0)); b.convert('RGB').save(f'{IN}out/{n}_pre.png')
if __name__ == '__main__':
    for n in LOOK:
        if len(sys.argv) < 2 or any(n.startswith(a) for a in sys.argv[1:]): make(n); print(n)
