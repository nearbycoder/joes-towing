#!/usr/bin/env python3
"""Turns the scanned materials and skies from polyhaven.com (CC0, fetched by assets/fetch_pbr.py) into what the game reads.
Resources/Pbr/Color.jpg    4x4 layers of 1024: how the scan's colour differs from its own average, so any paint can go under it. .5 = no difference, stored as sqrt(x/4).
Resources/Pbr/Surface.jpg  the same layers: r,g = which way the surface leans, b = how much rougher (up) or glossier (down) than usual
Art/Noise.png              big soft patches: r stains, g mud and puddles, b leaves
Art/Sky.hdr                eight real skies above each other, sun taken out (the game has its own), sun always in the middle. Rows are elevation, more of them near the horizon.
Resources/Sky.bytes        per sky: how high the sun was, the colour of its horizon and its zenith, and the light it gives from everywhere as spherical harmonics"""
import numpy as np, os, sys
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..'); sys.path.insert(0, os.path.join(ROOT, 'assets')); import hdr
SRC = os.path.join(ROOT, 'builds', 'pbr'); A = os.path.join(ROOT, 'game', 'Assets'); S = 1024
lin = lambda c: np.where(c < .04045, c/12.92, ((c+.055)/1.055)**2.4)
def load(n, ch): p = f'{SRC}/{n}_{ch}.jpg'; a = np.asarray(Image.open(p).convert('RGB' if ch in 'cn' else 'L').resize((S*2, S*2), Image.LANCZOS)).astype(np.float32)/255; return lin(a) if ch == 'c' else a
def half(a): return a.reshape(S, 2, S, 2, -1).mean((1, 3))
def blur(a, s):
    f = np.fft.fftfreq(S)[:, None]**2+np.fft.rfftfreq(S)[None]**2; g = np.exp(-2*np.pi**2*s*s*f); return np.stack([np.fft.irfft2(np.fft.rfft2(a[..., i])*g, (S, S)) for i in range(a.shape[2])], -1)
# layer: scan, quarter turns, how much of its colour, contrast, how much of the big slow patches to take out (they are what gives tiling away), bumps, roughness
LAYER = {2: ('brick', 0, .45, .85, .8, 1, .7), 3: ('concrete', 0, .5, 1.1, .75, 1.5, .8), 4: ('asphalt', 0, .3, 1.25, .9, 2.2, .8), 5: ('grass', 0, .40, 1., .85, .9, .6), 6: ('siding', 1, .35, 1., .85, 1.2, .6), 7: ('shingle', 0, .4, .85, .8, 1, .7),
         8: ('iron', 0, .3, 1., .7, 1.2, 1.), 9: ('block', 0, .4, .9, .8, 1, .7), 12: ('rust', 0, .30, .42, .75, 1, .8), 13: ('dirt', 0, .6, 1., .85, 1, .6), 14: ('fabric', 0, .25, 1., .8, 1, .6), 15: ('bark', 0, .12, .70, .95, .9, .6)}
def layer(i):
    if i not in LAYER:
        D = np.asarray(Image.open(f'{SRC}/detail.png')).astype(np.float32)/255; d = np.kron(D[i//4*512:i//4*512+512, i % 4*512:i % 4*512+512], np.ones((2, 2, 1), np.float32))
        return i, np.sqrt(np.clip(d[..., 2:3].repeat(3, 2)*2/4, 0, 1)), np.dstack([d[..., 0], d[..., 1], 1-d[..., 3]])
    n, turn, chroma, con, flat, bump, rough = LAYER[i]; c, nm, r = load(n, 'c'), load(n, 'n')*2-1, load(n, 'r')[..., None]; c, nm, r = half(c), half(nm), half(r)
    if turn: c, r, nm = np.rot90(c), np.rot90(r), np.rot90(nm); nm = np.stack([-nm[..., 1], nm[..., 0], nm[..., 2]], -1)
    m = c.mean((0, 1)); low = blur(c, S/9); c = c/(low*flat+m*(1-flat)); c /= c.mean((0, 1)); g = c.mean(2, keepdims=True); c = g+(c-g)*chroma; c = np.maximum(c, .02)**con; c /= c.mean((0, 1))
    r = r-(blur(r, S/9)*flat+r.mean()*(1-flat)); q = np.clip(nm[..., :2]*bump, -.98, .98)*.5+.5; print(n, 'contrast', g.std().round(3), 'rough', r.std().round(3), 'bump', np.abs(nm[..., :2]).mean().round(3), flush=True)
    return i, np.sqrt(np.clip(c/4, 0, 1)), np.dstack([q, np.clip(.5+r*rough, 0, 1)])
SKY = 'dawn morning noon late sunset dusk night gray'.split(); W, H = 2048, 256
def light(a, ev):
    # spherical harmonics of the upper half, once for what the horizon tint reaches and once for what the zenith tint reaches. x right, y up, z forward, sun at z.
    e = np.radians(ev)[:, None]; z = ((np.arange(W)+.5)/W-.5)[None]*2*np.pi; x, y, z = np.cos(e)*np.sin(z), np.sin(e)*np.ones_like(z), np.cos(e)*np.cos(z); d = np.gradient(np.radians(ev))[:, None]*2*np.pi/W*np.cos(e); d *= 2*np.pi/(d.sum()*W if d.shape[1] == 1 else d.sum()); B = basis(x, y, z)
    t = np.sqrt(y); return np.concatenate([np.einsum('yxc,yx,yx->c', a, b*d, k) for k in (1-t, t) for b in B])
def basis(x, y, z): return [.282095*np.ones_like(x), .488603*x, .488603*y, .488603*z, 1.092548*x*y, 1.092548*y*z, .315392*(3*y*y-1), 1.092548*x*z, .546274*(x*x-z*z)]
def sky(k):
    a = hdr.read(f'{SRC}/sky_{k}.hdr'); a = a.reshape(1024, 2, 2048, 2, 3).mean((1, 3)); l = a.mean(2); y, x = np.unravel_index(l[:512].argmax(), (512, 2048)); el = 90-(y+.5)/1024*180
    # the sun itself has to go: nothing near it may be brighter than its surroundings
    Y, X = np.mgrid[0:1024, 0:2048]; E = np.radians(90-(Y+.5)/1024*180); Z = np.radians((X-x)/2048*360); near = np.degrees(np.arccos(np.clip(np.sin(E)*np.sin(np.radians(el))+np.cos(E)*np.cos(np.radians(el))*np.cos(Z), -1, 1)))
    if k == 'night': med = np.median(np.roll(a, 1024-x, 1)[:, :600], axis=1, keepdims=True); a = np.repeat(med, 2048, 1)*(1+0*a)
    else:
        ring = l[(near > 7) & (near < 11) & (Y < 512)].mean() if k not in ('gray', 'dusk') else l.max(); cap = np.maximum(ring*1.6, np.percentile(l[:512], 97)*1.15); f = np.minimum(1, cap/np.maximum(l, 1e-6)); f = np.where(f < 1, f**.92, 1); a = a*f[..., None]
    a = np.roll(a, 1024-x, 1)[:512]
    v = (np.arange(H)+.5)/H; ev = 90*v**1.6; py = np.clip((90-ev)/180*1024-.5, 0, 510.99); i = py.astype(int); t = (py-i)[:, None, None]; a = a[i]*(1-t)+a[i+1]*t   # row 0 = horizon
    hor = a[(ev > 1.5) & (ev < 14)].mean((0, 1)); top = a[ev > 45].mean((0, 1)); k0 = .35/a[ev > 1].mean(); sh = light(a*k0, ev); print(k, 'el %.1f' % el, hor*k0, top*k0, 'max', a.max()*k0, flush=True)
    return a*k0, np.concatenate([[el], hor*k0, top*k0, sh]).astype('<f4')
if __name__ == '__main__':
    what = sys.argv[1] if len(sys.argv) > 1 else 'all'; os.makedirs(f'{A}/Resources/Pbr', exist_ok=True)
    with ProcessPoolExecutor(9) as p:
        if what in ('all', 'mats'):
            C = np.zeros((S*4, S*4, 3), np.float32); N = C.copy()
            for i, c, n in p.map(layer, range(16)): s = np.s_[i//4*S:i//4*S+S, i % 4*S:i % 4*S+S]; C[s] = c; N[s] = n
            for a, n in ((C, 'Color'), (N, 'Surface')): Image.fromarray((a*255+.5).astype('uint8')).save(f'{A}/Resources/Pbr/{n}.jpg', quality=93, subsampling=0)
            D = np.asarray(Image.open(f'{SRC}/detail.png')); g = lambda i: D[i//4*512:i//4*512+512, i % 4*512:i % 4*512+512, 2]; Image.fromarray(np.dstack([g(3), g(13), g(11)])).save(f'{A}/Art/Noise.png')
        if what in ('all', 'sky'):
            r = list(p.map(sky, SKY)); hdr.write(f'{A}/Art/Sky.hdr', np.vstack([x[0] for x in r])[::-1].astype(np.float32)); np.concatenate([x[1] for x in r]).tofile(f'{A}/Resources/Sky.bytes')
            v = np.vstack([np.hstack([x[0][::-1] for x in r[i:i+2]]) for i in range(0, 8, 2)]); v = v/(1+v)*1.3; Image.fromarray((np.clip(v, 0, 1)**(1/2.2)*255).astype('uint8')).save(f'{SRC}/sky_look.png')
